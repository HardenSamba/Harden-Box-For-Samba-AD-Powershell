using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Management.Automation;
using System.Net;
using System.ServiceModel;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// What every cmdlet of the module shares: -Server, which every cmdlet takes
// because a Samba controller is not found through the locator; -Credential
// and -AuthType; the session to the controller; and the translation of a
// transport failure into the error a script expects.
public abstract partial class ADCmdlet : PSCmdlet
{
    public const string ServerVariable = "SAMBA_AD_SERVER";

    // -Server, -Credential and -AuthType as each cmdlet declares them: the
    // generated classes carry the Windows module's own attributes for them,
    // and add -Server where the Windows cmdlet has none.
    protected abstract string? ServerParameter { get; }

    protected virtual PSCredential? CredentialParameter => null;

    protected virtual ADAuthType AuthTypeParameter => ADAuthType.Negotiate;

    private DirectoryClient? client;
    private ServerName? server;

    // The controller asked: -Server, given on the command or through
    // $PSDefaultParameterValues, else the SAMBA_AD_SERVER variable. With
    // neither the cmdlet contacts nothing and stops.
    protected ServerName ControllerName
    {
        get
        {
            if (server != null)
            {
                return server;
            }
            string? value = string.IsNullOrWhiteSpace(ServerParameter)
                ? Environment.GetEnvironmentVariable(ServerVariable)
                : ServerParameter;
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
            if (AuthTypeParameter == ADAuthType.Basic)
            {
                ThrowTerminatingError(new ErrorRecord(
                    new ADNotSupportedException("-AuthType Basic is not offered by the Web Services of a Samba domain controller; use Negotiate."),
                    "ActiveDirectoryCmdlet:SambaAD.Management.ADNotSupportedException", ErrorCategory.NotImplemented, AuthTypeParameter));
            }
            NetworkCredential? network = CredentialParameter?.GetNetworkCredential();
            try
            {
                client = new DirectoryClient(AdwsSession.For(ControllerName, network));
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

    // Runs one directory exchange with the Web Services of another domain
    // controller than -Server names, on the same LDAP port and with the same
    // credential; the controller -Server names when the host is its own.
    protected T DirectoryOn<T>(string host, Func<DirectoryClient, T> exchange)
    {
        if (host.TrimEnd('.').Equals(ControllerName.Host, StringComparison.OrdinalIgnoreCase))
        {
            return Directory(exchange);
        }
        var other = ServerName.Parse(host + ":" + ControllerName.LdapPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AdwsSession? session = null;
        NetworkCredential? credential = CredentialParameter?.GetNetworkCredential();
        try
        {
            session = AdwsSession.For(other, credential);
            return exchange(new DirectoryClient(session));
        }
        catch (AdwsFaultException fault)
        {
            throw Translate(fault);
        }
        catch (Exception exception) when (exception is CommunicationException or TimeoutException)
        {
            if (session != null)
            {
                AdwsSession.Discard(session);
            }
            throw new ADServerDownException(
                $"Unable to contact the server. This may be because this server does not exist, it is currently down, " +
                $"or it does not have the Active Directory Web Services running: '{other.Host}'. ({Innermost(exception).Message})",
                other.Host, exception);
        }
        finally
        {
            // A session opened with a credential is this call's own, not pooled.
            if (credential != null)
            {
                session?.Dispose();
            }
        }
    }

    private ADServerDownException ServerDown(Exception exception) =>
        new($"Unable to contact the server. This may be because this server does not exist, it is currently down, " +
            $"or it does not have the Active Directory Web Services running: '{ControllerName.Host}'. ({Innermost(exception).Message})",
            ControllerName.Host, exception);

    private static Exception Innermost(Exception exception)
    {
        while (exception.InnerException != null)
        {
            exception = exception.InnerException;
        }
        return exception;
    }

    // A fault, as the exception the Windows module raises for the same
    // directory answer. A Samba-backed server gives the LDAP result code in
    // its text, "(68, 'Entry ... already exists')", and Samba some Win32
    // codes inside it, "0000052D: Constraint violation - ...": the message is
    // the Windows text for that code, the server's own text is kept in
    // ServerErrorMessage.
    protected static Exception Translate(AdwsFaultException fault)
    {
        string text = (fault.Message + " " + fault.Subcode + " " + fault.Detail).ToLowerInvariant();
        string server = ServerText(fault.Message);
        int? code = fault.LdapResultCode ?? LdapCodeInText(fault.Message);
        int? win32 = Win32CodeInText(fault.Message);
        bool write = fault.ShortError is "CreateFailed" or "ModifyFailed" or "DeleteFailed" ||
                     fault.Subcode.EndsWith("PasswordFault", StringComparison.Ordinal);
        if (win32 == 0x52D)
        {
            return new ADPasswordComplexityException(
                "The password does not meet the length, complexity, or history requirement of the domain.", server, fault)
            { IsServerError = true };
        }
        if (win32 == 0x56)
        {
            return new ADInvalidPasswordException("The specified network password is not correct.", server, fault) { IsServerError = true };
        }
        if (code == 32 || text.Contains("no such object") || text.Contains("nosuchobject") || text.Contains("no such base dn") ||
            text.Contains("does not exist!") ||
            fault.Subcode.Equals("EncodingLimit", StringComparison.Ordinal) && text.Contains("not found"))
        {
            return write ? new ADIdentityNotFoundException("Directory object not found", server, fault)
                         : new ADIdentityNotFoundException(fault.Message);
        }
        if (code == 50 || text.Contains("access denied") || text.Contains("insufficient access") ||
            fault.Subcode.Equals("AccessDenied", StringComparison.Ordinal))
        {
            return write ? new ADAccessDeniedException("Access is denied", fault, server)
                         : new ADAccessDeniedException(fault.Message, fault);
        }
        if (code == 68)
        {
            return server.Contains("already in use", StringComparison.OrdinalIgnoreCase)
                ? new ADIdentityAlreadyExistsException("The specified account already exists", 1316, server, fault) { IsServerError = true }
                : new ADIdentityAlreadyExistsException(
                    "An attempt was made to add an object to the directory with a name that is already in use.", 8305, server, fault)
                { IsServerError = true };
        }
        if (write && code is int known && Win32Texts.TryGetValue(known, out var windows))
        {
            return new ADException(windows.Text, windows.Code, server, fault) { IsServerError = true };
        }
        return new ADException(fault.Message, code ?? 0, fault.ExtendedError ?? fault.ShortError, fault);
    }

    // The Win32 error and its text that Windows reports for an LDAP result
    // code, after MS-ADDM 2.6 and the system error code list.
    private static readonly Dictionary<int, (int Code, string Text)> Win32Texts = new()
    {
        [16] = (8202, "The specified directory service attribute or value does not exist."),
        [17] = (8204, "The attribute type specified to the directory service is not defined."),
        [19] = (8239, "A constraint violation occurred."),
        [20] = (8205, "The specified directory service attribute or value already exists."),
        [21] = (8203, "The attribute syntax specified to the directory service is invalid."),
        [34] = (8242, "An invalid dn syntax has been specified."),
        [53] = (8245, "The server is unwilling to process the request."),
        [64] = (8243, "A naming violation occurred."),
        [65] = (8212, "The requested operation did not satisfy one or more constraints associated with the class of the object."),
        [66] = (8213, "The directory service can perform the requested operation only on a leaf object."),
        [67] = (8211, "The requested operation is not allowed on the object's RDN."),
        [69] = (8215, "The requested operation is not allowed on the object's class."),
    };

    // The LDAP result code a fault spells in its text, as "(32, 'No such Base
    // DN: ...')" or, when the message holds an apostrophe, "(19, "...")".
    private static int? LdapCodeInText(string message)
    {
        var match = Regex.Match(message, @"\((\d{1,3}),\s*['""]");
        return match.Success && int.TryParse(match.Groups[1].Value, out int value) ? value : null;
    }

    // The Win32 code Samba writes before some messages, "0000052D: ...".
    private static int? Win32CodeInText(string message)
    {
        var match = Regex.Match(message, @"\b([0-9A-F]{8}):");
        return match.Success ? Convert.ToInt32(match.Groups[1].Value, 16) : null;
    }

    // The server's own message without the "(code, '...')" wrapping.
    private static string ServerText(string message)
    {
        var match = Regex.Match(message, @"^\(\d{1,3},\s*(['""])(.*)\1\)$", RegexOptions.Singleline);
        return match.Success ? match.Groups[2].Value : message;
    }

    // The error record for an exception of the module, with the identifier
    // shape of the Windows module: ActiveDirectoryServer:<Windows error> for
    // an operation the directory refused, ActiveDirectoryCmdlet:<exception
    // type> otherwise.
    protected ErrorRecord RecordFor(Exception exception, object? target)
    {
        var category = exception switch
        {
            ADIdentityNotFoundException => ErrorCategory.ObjectNotFound,
            ADMultipleMatchingIdentitiesException => ErrorCategory.InvalidResult,
            ADServerDownException => ErrorCategory.ResourceUnavailable,
            ADAccessDeniedException => ErrorCategory.PermissionDenied,
            ADIdentityAlreadyExistsException => ErrorCategory.ResourceExists,
            ADPasswordComplexityException => ErrorCategory.InvalidData,
            ADInvalidPasswordException => ErrorCategory.InvalidData,
            ADNotSupportedException => ErrorCategory.NotImplemented,
            ArgumentException => ErrorCategory.InvalidArgument,
            _ => ErrorCategory.NotSpecified,
        };
        string id = exception is ADException { IsServerError: true } refused
            ? "ActiveDirectoryServer:" + refused.ErrorCode.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "ActiveDirectoryCmdlet:" + exception.GetType().FullName;
        return new ErrorRecord(exception, id, category, target);
    }

    // Stops a cmdlet of the Windows module that this module does not carry out
    // yet, naming it, so a script fails clearly instead of doing nothing.
    protected void NotYetImplemented(string message) =>
        ThrowTerminatingError(new ErrorRecord(new NotImplementedException(message),
            "ActiveDirectoryCmdlet:System.NotImplementedException", ErrorCategory.NotImplemented, null));

    // Stops a cmdlet of the Windows module that no Samba domain controller can
    // back, saying why.
    protected void NotSupported(string message) =>
        ThrowTerminatingError(RecordFor(new ADNotSupportedException(message), null));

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
