namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Configuration for the directory abstraction, bound from the <c>Directory</c> config section.
/// <c>Provider</c> selects which <see cref="IDirectoryService"/> implementation is registered;
/// the <see cref="Ldap"/> subsection is only consulted when <c>Provider</c> is <c>Ldap</c>.
/// </summary>
public sealed class DirectoryOptions
{
    /// <summary>Configuration section name: <c>Directory</c>.</summary>
    public const string SectionName = "Directory";

    /// <summary>
    /// Which provider to register. <c>InMemory</c> (default) serves deterministic seed data with no
    /// external dependency; <c>Ldap</c> connects to a real directory server using <see cref="Ldap"/>.
    /// </summary>
    public DirectoryProvider Provider { get; set; } = DirectoryProvider.InMemory;

    /// <summary>LDAP connection settings, used only when <see cref="Provider"/> is <see cref="DirectoryProvider.Ldap"/>.</summary>
    public LdapOptions Ldap { get; set; } = new();
}

/// <summary>The available directory providers.</summary>
public enum DirectoryProvider
{
    /// <summary>Deterministic in-memory seed data. The zero-config default.</summary>
    InMemory = 0,

    /// <summary>A real LDAP / Active Directory server.</summary>
    Ldap = 1
}

/// <summary>
/// LDAP connection and search settings, bound from the <c>Directory:Ldap</c> config subsection.
/// </summary>
public sealed class LdapOptions
{
    /// <summary>Hostname or IP of the LDAP server. Example: <c>dc01.contoso.com</c>.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>TCP port. Defaults to 389 (plain) or, when <see cref="UseSsl"/> is set, typically 636.</summary>
    public int Port { get; set; } = 389;

    /// <summary>When true, the connection negotiates LDAPS (SSL/TLS) before binding.</summary>
    public bool UseSsl { get; set; }

    /// <summary>Search base DN. Example: <c>DC=contoso,DC=com</c>.</summary>
    public string BaseDn { get; set; } = string.Empty;

    /// <summary>Bind (service account) DN used to authenticate. Example: <c>CN=svc-directory,OU=Service Accounts,DC=contoso,DC=com</c>.</summary>
    public string BindDn { get; set; } = string.Empty;

    /// <summary>Password for <see cref="BindDn"/>.</summary>
    public string BindPassword { get; set; } = string.Empty;

    /// <summary>
    /// LDAP filter selecting user objects. Defaults to all enabled-and-disabled user accounts.
    /// Example: <c>(&amp;(objectCategory=person)(objectClass=user))</c>.
    /// </summary>
    public string UserFilter { get; set; } = "(&(objectCategory=person)(objectClass=user))";
}
