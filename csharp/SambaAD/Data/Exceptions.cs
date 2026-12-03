using System;

namespace SambaAD.Management;

// The exceptions the cmdlets raise, one per kind of failure the Windows
// module's public documentation names, so a script can tell them apart by
// type name or by FullyQualifiedErrorId.
public class ADException : Exception
{
    public int ErrorCode { get; }
    public string? ServerErrorMessage { get; }

    public ADException(string message, int errorCode = 0, string? serverMessage = null, Exception? inner = null)
        : base(message, inner)
    {
        ErrorCode = errorCode;
        ServerErrorMessage = serverMessage;
    }
}

// No object answers to the identity given.
public sealed class ADIdentityNotFoundException : ADException
{
    public ADIdentityNotFoundException(string message) : base(message, 8333) { }
}

// More than one object answers to the identity given.
public sealed class ADMultipleMatchingIdentitiesException : ADException
{
    public ADMultipleMatchingIdentitiesException(string message) : base(message) { }
}

// The server cannot be reached, or its Web Services do not answer.
public sealed class ADServerDownException : ADException
{
    public string Server { get; }

    public ADServerDownException(string message, string server, Exception? inner = null)
        : base(message, 0, null, inner)
    {
        Server = server;
    }
}

// The directory refused the operation for lack of rights.
public sealed class ADAccessDeniedException : UnauthorizedAccessException
{
    public ADAccessDeniedException(string message, Exception? inner = null) : base(message, inner) { }
}

// The operation is part of the Windows module but cannot be carried out
// against a Samba domain controller.
public sealed class ADNotSupportedException : NotSupportedException
{
    public ADNotSupportedException(string message) : base(message) { }
}
