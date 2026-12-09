# Parameters common to the cmdlets

The description of each parameter below stands in the help of every cmdlet
that takes it, unless the cmdlet's own page describes it. These texts are
written for SambaAD; they replace Microsoft's, which describe the Windows
domain controller locator, AD LDS instances and the `AD:` drive.

### -AuthType

Specifies the authentication method to use. The acceptable values for this
parameter are:

- `Negotiate` or `0`
- `Basic` or `1`

The default authentication method is `Negotiate`, which authenticates with the
caller's Kerberos ticket: obtain one with `kinit` before starting `pwsh`.

`Basic` stops the cmdlet with the terminating error
`SambaAD.Management.ADNotSupportedException`, because the server offers
Negotiate and Kerberos only.

### -Credential

Specifies the user account credentials to use to perform this task. By
default the cmdlet authenticates with the caller's Kerberos ticket, which
`kinit` obtains before `pwsh` starts.

To specify this parameter, you can type a user name, such as `User1` or
`Domain01\User01`, or you can specify a **PSCredential** object. If you specify
a user name for this parameter, the cmdlet prompts for a password. You can
also create a **PSCredential** object by using a script or by using the
**Get-Credential** cmdlet.

If the acting credentials do not have directory-level permission to perform
the task, the cmdlet returns a terminating error.

SambaAD hands the credential to WCF as a Windows credential, on a session of
its own. That has not been tested yet, on Linux or elsewhere: prefer a ticket
obtained with `kinit`.

### -Partition

Specifies the distinguished name of an Active Directory partition, one of the
naming contexts of the directory server. The cmdlet searches this partition to
find the object defined by the *Identity* parameter.

When *Identity* is a distinguished name, the object is read at that name.
Otherwise the cmdlet searches the partition given here, by default the domain
partition: the `defaultNamingContext` of the controller that *Server* names.
SambaAD has no `AD:` drive, so the current location never sets the partition.

### -Server

Specifies the domain controller to connect to, by its DNS host name,
optionally followed by a port that selects the directory instance: none or
`389` is the domain, `3268` the global catalog. For example
`dc1.fabrikam.com` or `dc1.fabrikam.com:3268`.

SambaAD never looks for a domain controller by itself: a stock Samba
controller does not advertise Active Directory Web Services through the domain
controller locator that the Windows cmdlets rely on. The cmdlet takes the
controller from, in order:

1. this parameter, given on the command or through
   `$PSDefaultParameterValues['*-AD*:Server']`;
2. the environment variable `SAMBA_AD_SERVER`.

With none of them it stops with the terminating error
`ActiveDirectoryCmdlet:SambaAD.ServerRequired` and contacts nothing. A
pipeline does not carry the name from one command to the next: give it to each
command, or once for the session with
`$PSDefaultParameterValues['*-AD*:Server'] = 'dc1.fabrikam.com'`.

The cmdlet talks to the Active Directory Web Services of that controller,
which samba-adws serves on TCP port 9389, or on the port the environment
variable `SAMBAAD_ADWS_PORT` names. Kerberos asks for the service principal
`host/` followed by the name given, so give the controller's DNS host name: an
IP address or an alias usually has no such principal. A value that is not a
host name or `host:port` stops with `System.ArgumentException` before anything
is sent.
