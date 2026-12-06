using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.Xml;
using System.Xml.Linq;

namespace SambaAD.Transport;

// One connection to the Web Services of one domain controller: a channel per
// endpoint, opened on first use and reused, replaced after a failure or,
// before a write, after a few idle seconds; authenticated with Kerberos as the
// caller, or with the credential given.
public sealed class AdwsSession : IDisposable
{
    private static readonly MessageVersion Version = MessageVersion.Soap12WSAddressing10;
    private static readonly ConcurrentDictionary<string, AdwsSession> Pool = new(StringComparer.OrdinalIgnoreCase);

    // samba-adws ends a session that has had no request for a while, 5
    // minutes by default from 1.0.4 and 10 seconds before, and a client
    // learns it only when its next request fails: the channel reports itself
    // open until then. A write must not meet that end, since the client could not tell
    // whether the server applied it before closing (see Call). So a channel
    // idle for longer than this is replaced before a write, at the cost of one
    // reconnection. That holds while the server keeps an idle session for 10
    // seconds or more. The idle time is read on the wall clock, so time the
    // computer spent asleep counts.
    private static readonly TimeSpan WriteIdleLimit = TimeSpan.FromSeconds(5);

    private readonly IChannelFactory<IDuplexSessionChannel> factory;
    private readonly Dictionary<string, IDuplexSessionChannel> channels = new();
    private readonly Dictionary<string, DateTime> lastUsed = new();
    private readonly object gate = new();
    private bool disposed;

    public string Host { get; }
    public int Port { get; }
    public string Instance { get; }
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    private AdwsSession(string host, int port, string instance, NetworkCredential? credential)
    {
        Host = host;
        Port = port;
        Instance = instance;
        var binding = new NetTcpBinding(SecurityMode.Transport)
        {
            MaxReceivedMessageSize = 256L * 1024 * 1024,
            OpenTimeout = TimeSpan.FromSeconds(30),
            SendTimeout = TimeSpan.FromMinutes(2),
            ReceiveTimeout = TimeSpan.FromMinutes(10),
        };
        binding.ReaderQuotas.MaxStringContentLength = int.MaxValue;
        binding.ReaderQuotas.MaxArrayLength = int.MaxValue;
        binding.ReaderQuotas.MaxDepth = 256;
        binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;
        var credentials = new ClientCredentials();
        if (credential != null)
        {
            credentials.Windows.ClientCredential = credential;
        }
        var parameters = new BindingParameterCollection { credentials };
        factory = binding.BuildChannelFactory<IDuplexSessionChannel>(parameters);
        factory.Open();
    }

    // The session for a server and an instance, reused across cmdlet calls of
    // one process so that calls that follow each other closely share their
    // connections. A credential gives a session of its own.
    public static AdwsSession For(ServerName server, NetworkCredential? credential)
    {
        if (credential != null)
        {
            return new AdwsSession(server.Host, server.AdwsPort, server.Instance, credential);
        }
        string key = server.Host + "|" + server.AdwsPort + "|" + server.Instance;
        return Pool.GetOrAdd(key, _ => new AdwsSession(server.Host, server.AdwsPort, server.Instance, null));
    }

    // Forgets a pooled session whose channels failed, so the next call
    // connects again rather than reusing a broken one.
    public static void Discard(AdwsSession session)
    {
        foreach (var pair in Pool)
        {
            if (ReferenceEquals(pair.Value, session))
            {
                Pool.TryRemove(pair.Key, out _);
            }
        }
        session.Dispose();
    }

    private Uri EndpointUri(string endpoint) =>
        new($"net.tcp://{Host}:{Port}/ActiveDirectoryWebServices/Windows/{endpoint}");

    // The open channel to an endpoint, or a new one when there is none, when it
    // is no longer open, or, before a write, when it has been idle too long.
    // A read keeps its channel whatever its age: a search in progress has its
    // context in the server's session on that channel.
    private IDuplexSessionChannel Channel(string endpoint, bool read)
    {
        if (channels.TryGetValue(endpoint, out var open))
        {
            bool stale = !read && DateTime.UtcNow - lastUsed[endpoint] > WriteIdleLimit;
            if (open.State == CommunicationState.Opened && !stale)
            {
                return open;
            }
            Drop(endpoint);
        }
        var identity = new SpnEndpointIdentity("host/" + Host);
        var channel = factory.CreateChannel(new EndpointAddress(EndpointUri(endpoint), identity));
        try
        {
            channel.Open(Timeout);
        }
        catch (Exception)
        {
            channel.Abort();
            throw;
        }
        channels[endpoint] = channel;
        lastUsed[endpoint] = DateTime.UtcNow;
        return channel;
    }

    // Forgets an endpoint's channel and closes its connection without waiting
    // on a server that may already have closed its side.
    private void Drop(string endpoint)
    {
        if (channels.Remove(endpoint, out var channel))
        {
            channel.Abort();
        }
        lastUsed.Remove(endpoint);
    }

    // Sends one request and returns the body of the answer, or throws the
    // fault the server answered with as an AdwsFaultException. A request that
    // could not be sent, because the server had already closed the
    // connection, is sent once more on a new connection. So is a read whose
    // session closed, or whose connection was reset, without an answer. A
    // write met that way is not: the client cannot tell whether the server
    // applied it first, so sending it again could apply it twice.
    public XElement Call(string endpoint, string action, XElement? body,
                         string? reference = null, IEnumerable<XElement>? extraHeaders = null)
    {
        lock (gate)
        {
            if (disposed)
            {
                throw new CommunicationObjectAbortedException("The session to the server was closed after an earlier failure.");
            }
            bool read = action is Adws.Get or Adws.Enumerate or Adws.Pull or Adws.Release;
            try
            {
                return Exchange(endpoint, action, body, reference, extraHeaders, read);
            }
            catch (Undelivered)
            {
                Drop(endpoint);
                return Exchange(endpoint, action, body, reference, extraHeaders, read);
            }
        }
    }

    private XElement Exchange(string endpoint, string action, XElement? body, string? reference,
                              IEnumerable<XElement>? extraHeaders, bool read)
    {
        var channel = Channel(endpoint, read);
        Message request = body == null
            ? Message.CreateMessage(Version, action)
            : Message.CreateMessage(Version, action, body.CreateReader());
        request.Headers.Add(MessageHeader.CreateHeader("instance", Adws.Ad.NamespaceName, Instance));
        if (reference != null)
        {
            request.Headers.Add(MessageHeader.CreateHeader("objectReferenceProperty", Adws.Ad.NamespaceName, reference));
        }
        foreach (var header in extraHeaders ?? Array.Empty<XElement>())
        {
            request.Headers.Add(new XElementHeader(header));
        }
        request.Headers.To = EndpointUri(endpoint);
        request.Headers.MessageId = new UniqueId();
        request.Headers.ReplyTo = new EndpointAddress("http://www.w3.org/2005/08/addressing/anonymous");
        try
        {
            channel.Send(request, Timeout);
        }
        catch (CommunicationException exception)
        {
            throw new Undelivered(exception.Message, exception);
        }
        Message? reply;
        try
        {
            reply = channel.Receive(Timeout);
        }
        catch (CommunicationException exception) when (read)
        {
            Drop(endpoint);
            throw new Undelivered(exception.Message, exception);
        }
        catch (Exception)
        {
            Drop(endpoint);
            throw;
        }
        if (reply == null)
        {
            if (read)
            {
                throw new Undelivered("The server closed the session without answering.", null);
            }
            Drop(endpoint);
            throw new CommunicationException(
                "The server closed the session without answering; the change may have been applied.");
        }
        lastUsed[endpoint] = DateTime.UtcNow;
        return ReadReply(reply);
    }

    // A request that may be sent once more on a new connection: it could not
    // be sent, or it is a read whose connection ended without an answer.
    private sealed class Undelivered : CommunicationException
    {
        public Undelivered(string message, Exception? inner) : base(message, inner)
        {
        }
    }

    private static XElement ReadReply(Message reply)
    {
        bool fault = reply.IsFault;
        string action = reply.Headers.Action ?? string.Empty;
        XElement body;
        if (reply.IsEmpty)
        {
            body = new XElement("empty");
        }
        else
        {
            using var reader = reply.GetReaderAtBodyContents();
            body = reader.EOF ? new XElement("empty") : XElement.Load(reader.ReadSubtree());
        }
        if (fault)
        {
            throw AdwsFaultException.FromFault(body, action);
        }
        return body;
    }

    // Ends the session and its connections. A session is disposed of after a
    // failure, when its server may be gone, so the connections are aborted
    // rather than closed: a close would wait up to a minute per channel on a
    // server that does not answer.
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            foreach (var channel in channels.Values)
            {
                channel.Abort();
            }
            channels.Clear();
            lastUsed.Clear();
            factory.Abort();
        }
    }

    // A SOAP header made of an element built in LINQ to XML, for the
    // directory-access headers a Get or a Put carries.
    private sealed class XElementHeader : MessageHeader
    {
        private readonly XElement element;

        public XElementHeader(XElement element) => this.element = element;

        public override string Name => element.Name.LocalName;
        public override string Namespace => element.Name.NamespaceName;
        public override bool MustUnderstand => element.Attribute(XName.Get("mustUnderstand", "http://www.w3.org/2003/05/soap-envelope"))?.Value == "true";

        protected override void OnWriteHeaderContents(XmlDictionaryWriter writer, MessageVersion messageVersion)
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration || attribute.Name.LocalName == "mustUnderstand")
                {
                    continue;
                }
                writer.WriteAttributeString(attribute.Name.LocalName, attribute.Name.NamespaceName, attribute.Value);
            }
            foreach (var node in element.Nodes())
            {
                node.WriteTo(writer);
            }
        }
    }
}
