using System;

namespace SambaAD.Management;

// The exceptions the cmdlets raise, one per kind of failure the Windows
// module's public documentation names, so a script can tell them apart by
// type name or by FullyQualifiedErrorId.
public class ADException : Exception
{
    public int ErrorCode { get; }
    public string? ServerErrorMessage { get; }

    // Whether the directory refused the operation with the Windows error in
    // ErrorCode, which the error id then names, "ActiveDirectoryServer:<code>".
    internal bool IsServerError { get; init; }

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

    public ADIdentityNotFoundException(string message, string? serverMessage, Exception? inner)
        : base(message, 8333, serverMessage, inner) { }
}

// The object to create, or the name to give, is already taken.
public sealed class ADIdentityAlreadyExistsException : ADException
{
    public ADIdentityAlreadyExistsException(string message, int errorCode, string? serverMessage, Exception? inner)
        : base(message, errorCode, serverMessage, inner) { }
}

// The new password does not meet the domain's password policy.
public sealed class ADPasswordComplexityException : ADException
{
    public ADPasswordComplexityException(string message, string? serverMessage, Exception? inner)
        : base(message, 1325, serverMessage, inner) { }
}

// The current password given to change a password is not the account's.
public sealed class ADInvalidPasswordException : ADException
{
    public ADInvalidPasswordException(string message, string? serverMessage, Exception? inner)
        : base(message, 86, serverMessage, inner) { }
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
    public string? ServerErrorMessage { get; }

    public ADAccessDeniedException(string message, Exception? inner = null, string? serverMessage = null)
        : base(message, inner)
    {
        ServerErrorMessage = serverMessage;
    }
}

// The operation is part of the Windows module but cannot be carried out
// against a Samba domain controller.
public sealed class ADNotSupportedException : NotSupportedException
{
    public ADNotSupportedException(string message) : base(message) { }
}
