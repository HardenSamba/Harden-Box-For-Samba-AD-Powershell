using System;
using System.Management.Automation;
using System.Net;
using System.ServiceModel;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The authentication -AuthType selects, as on Windows.
public enum ADAuthType
{
    Negotiate = 0,
    Basic = 1,
}

// What every cmdlet of the module shares: -Server, which every cmdlet takes
// because a Samba controller is not found through the locator; -Credential
// and -AuthType; the session to the controller; and the translation of a
// transport failure into the error a script expects.
public abstract class ADCmdlet : PSCmdlet
{
    public const string ServerVariable = "SAMBA_AD_SERVER";

    [Parameter]
    [ValidateNotNullOrEmpty]
    public string? Server { get; set; }

    [Parameter]
    [Credential]
    public PSCredential? Credential { get; set; }

    [Parameter]
    public ADAuthType AuthType { get; set; } = ADAuthType.Negotiate;

    private DirectoryClient? client;
    private ServerName? server;

    // The controller asked: -Server, given on the command or through
    // $PSDefaultParameterValues, else the SAMBA_AD_SERVER variable. With
    // neither the cmdlet contacts nothing and stops.
    protected ServerName TargetServer
    {
        get
        {
            if (server != null)
            {
                return server;
            }
            string? value = string.IsNullOrWhiteSpace(Server)
                ? Environment.GetEnvironmentVariable(ServerVariable)
                : Server;
            if (string.IsNullOrWhiteSpace(value))
            {
                ThrowTerminatingError(new ErrorRecord(
                    new ArgumentException("No domain controller was supplied. Use -Server, " +
                        "$PSDefaultParameterValues['*-AD*:Server'] or the SAMBA_AD_SERVER variable: a Samba " +
                        "domain controller is not found through the locator."),
                    "ActiveDirectoryCmdlet:SambaAD.ServerRequired", ErrorCategory.InvalidArgument, null));
            }
            try
            {
                server = ServerName.Parse(value!);
            }
            catch (ArgumentException exception)
            {
                ThrowTerminatingError(new ErrorRecord(exception, "ActiveDirectoryCmdlet:System.ArgumentException",
                    ErrorCategory.InvalidArgument, value));
            }
            return server!;
        }
    }

    // The client over the session to the controller, opened on first use.
    protected DirectoryClient Client
    {
        get
        {
            if (client != null)
            {
                return client;
            }
            if (AuthType == ADAuthType.Basic)
            {
                ThrowTerminatingError(new ErrorRecord(
                    new ADNotSupportedException("-AuthType Basic is not offered by the Web Services of a Samba domain controller; use Negotiate."),
                    "ActiveDirectoryCmdlet:SambaAD.Management.ADNotSupportedException", ErrorCategory.NotImplemented, AuthType));
            }
            NetworkCredential? network = Credential?.GetNetworkCredential();
            try
            {
                client = new DirectoryClient(AdwsSession.For(TargetServer, network));
            }
            catch (Exception exception) when (exception is CommunicationException or TimeoutException)
            {
                throw ServerDown(exception);
            }
            return client;
        }
    }

    // Runs one directory exchange, turning what the transport throws into the
    // errors of the module.
    protected T Directory<T>(Func<DirectoryClient, T> exchange)
    {
        try
        {
            return exchange(Client);
        }
        catch (AdwsFaultException fault)
        {
            throw Translate(fault);
        }
        catch (Exception exception) when (exception is CommunicationException or TimeoutException)
        {
            if (client != null)
            {
                AdwsSession.Discard(client.Session);
                client = null;
            }
            throw ServerDown(exception);
        }
    }

    private ADServerDownException ServerDown(Exception exception) =>
        new($"Unable to contact the server. This may be because this server does not exist, it is currently down, " +
            $"or it does not have the Active Directory Web Services running: '{TargetServer.Host}'. ({Innermost(exception).Message})",
            TargetServer.Host, exception);

    private static Exception Innermost(Exception exception)
    {
        while (exception.InnerException != null)
        {
            exception = exception.InnerException;
        }
        return exception;
    }

    // A fault, as the exception the Windows module raises for the same
    // directory answer: a missing object, a refusal of rights, or a directory
    // error carrying the LDAP result code.
    protected static Exception Translate(AdwsFaultException fault)
    {
        string text = (fault.Message + " " + fault.Subcode + " " + fault.Detail).ToLowerInvariant();
        if (fault.LdapResultCode == 32 || text.Contains("no such object") || text.Contains("nosuchobject") ||
            fault.Subcode.Equals("EncodingLimit", StringComparison.Ordinal) && text.Contains("not found"))
        {
            return new ADIdentityNotFoundException(fault.Message);
        }
        if (fault.LdapResultCode == 50 || text.Contains("access denied") || text.Contains("insufficient access") ||
            fault.Subcode.Equals("AccessDenied", StringComparison.Ordinal))
        {
            return new ADAccessDeniedException(fault.Message, fault);
        }
        return new ADException(fault.Message, fault.LdapResultCode ?? 0, fault.ExtendedError ?? fault.ShortError, fault);
    }

    // The error record for an exception of the module, with the identifier
    // shape of the Windows module: ActiveDirectoryCmdlet:<exception type>.
    protected ErrorRecord RecordFor(Exception exception, object? target)
    {
        var category = exception switch
        {
            ADIdentityNotFoundException => ErrorCategory.ObjectNotFound,
            ADMultipleMatchingIdentitiesException => ErrorCategory.InvalidResult,
            ADServerDownException => ErrorCategory.ResourceUnavailable,
            ADAccessDeniedException => ErrorCategory.PermissionDenied,
            ADNotSupportedException => ErrorCategory.NotImplemented,
            ArgumentException => ErrorCategory.InvalidArgument,
            _ => ErrorCategory.NotSpecified,
        };
        return new ErrorRecord(exception, "ActiveDirectoryCmdlet:" + exception.GetType().FullName, category, target);
    }

    // Runs the body of a record, so that every failure of the module reaches
    // the caller as one terminating error record, as the Windows cmdlets stop.
    protected void Guarded(object? target, Action body)
    {
        try
        {
            body();
        }
        catch (PipelineStoppedException)
        {
            throw;
        }
        catch (Exception exception) when (exception is ADException or ADAccessDeniedException or
                                          ADNotSupportedException or ArgumentException or InvalidOperationException)
        {
            ThrowTerminatingError(RecordFor(exception, target));
        }
    }
}
