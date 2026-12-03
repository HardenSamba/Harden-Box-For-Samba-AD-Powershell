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
// endpoint, opened on first use and kept for the session, authenticated with
// Kerberos as the caller, or with the credential given.
public sealed class AdwsSession : IDisposable
{
    private static readonly MessageVersion Version = MessageVersion.Soap12WSAddressing10;
    private static readonly ConcurrentDictionary<string, AdwsSession> Pool = new(StringComparer.OrdinalIgnoreCase);

    private readonly IChannelFactory<IDuplexSessionChannel> factory;
    private readonly Dictionary<string, IDuplexSessionChannel> channels = new();
    private readonly object gate = new();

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
    // one process so that only the first call pays for the connection. A
    // credential gives a session of its own.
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

    private IDuplexSessionChannel Channel(string endpoint)
    {
        if (channels.TryGetValue(endpoint, out var open) && open.State == CommunicationState.Opened)
        {
            return open;
        }
        var identity = new SpnEndpointIdentity("host/" + Host);
        var channel = factory.CreateChannel(new EndpointAddress(EndpointUri(endpoint), identity));
        channel.Open(Timeout);
        channels[endpoint] = channel;
        return channel;
    }

    // Sends one request and returns the body of the answer, or throws the
    // fault the server answered with as an AdwsFaultException.
    public XElement Call(string endpoint, string action, XElement? body,
                         string? reference = null, IEnumerable<XElement>? extraHeaders = null)
    {
        lock (gate)
        {
            try
            {
                return Exchange(endpoint, action, body, reference, extraHeaders);
            }
            catch (CommunicationException) when (!channels.ContainsKey(endpoint) || channels[endpoint].State != CommunicationState.Opened)
            {
                channels.Remove(endpoint);
                return Exchange(endpoint, action, body, reference, extraHeaders);
            }
        }
    }

    private XElement Exchange(string endpoint, string action, XElement? body, string? reference,
                              IEnumerable<XElement>? extraHeaders)
    {
        var channel = Channel(endpoint);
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
        channel.Send(request, Timeout);
        Message reply = channel.Receive(Timeout);
        return ReadReply(reply);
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

    public void Dispose()
    {
        lock (gate)
        {
            foreach (var channel in channels.Values)
            {
                try { channel.Close(); } catch (Exception) { channel.Abort(); }
            }
            channels.Clear();
            try { factory.Close(); } catch (Exception) { factory.Abort(); }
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
