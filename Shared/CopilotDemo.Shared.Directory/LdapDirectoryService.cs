using Microsoft.Extensions.Options;
using Novell.Directory.Ldap;

namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Directory provider that queries a real LDAP / Active Directory server using
/// <c>Novell.Directory.Ldap.NETStandard</c>. Connection and search settings come from
/// <see cref="LdapOptions"/> (config section <c>Directory:Ldap</c>). Any failure to connect, bind, or
/// search is wrapped in a <see cref="DirectoryException"/> so the API layer can map it to a 502.
/// </summary>
/// <remarks>
/// Required Active Directory attributes (each user entry is mapped from these):
/// <list type="bullet">
///   <item><description><c>objectGUID</c> -&gt; <see cref="DirectoryUser.Id"/> (falls back to the entry DN).</description></item>
///   <item><description><c>sAMAccountName</c> -&gt; <see cref="DirectoryUser.UserName"/>.</description></item>
///   <item><description><c>displayName</c> -&gt; <see cref="DirectoryUser.DisplayName"/> (falls back to <c>cn</c>).</description></item>
///   <item><description><c>mail</c> -&gt; <see cref="DirectoryUser.Email"/>.</description></item>
///   <item><description><c>title</c> -&gt; <see cref="DirectoryUser.JobTitle"/>.</description></item>
///   <item><description><c>department</c> -&gt; <see cref="DirectoryUser.Department"/>.</description></item>
///   <item><description><c>telephoneNumber</c> -&gt; <see cref="DirectoryUser.PhoneNumber"/>.</description></item>
///   <item><description><c>physicalDeliveryOfficeName</c> -&gt; <see cref="DirectoryUser.OfficeLocation"/>.</description></item>
///   <item><description><c>userAccountControl</c> -&gt; <see cref="DirectoryUser.Enabled"/> (the <c>ACCOUNTDISABLE</c> bit, 0x2, cleared means enabled).</description></item>
///   <item><description><c>memberOf</c> -&gt; <see cref="DirectoryUser.Groups"/> (the CN of each group DN).</description></item>
/// </list>
/// </remarks>
public sealed class LdapDirectoryService(IOptions<DirectoryOptions> options) : IDirectoryService
{
    /// <summary>The <c>ACCOUNTDISABLE</c> flag in the <c>userAccountControl</c> bitmask.</summary>
    private const int AccountDisable = 0x0002;

    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private static readonly string[] UserAttributes =
    [
        "objectGUID",
        "sAMAccountName",
        "displayName",
        "cn",
        "mail",
        "title",
        "department",
        "telephoneNumber",
        "physicalDeliveryOfficeName",
        "userAccountControl",
        "memberOf"
    ];

    private readonly LdapOptions _ldap = options.Value.Ldap;

    public async Task<PagedResult<DirectoryUser>> SearchUsers(UserQuery query, CancellationToken ct)
    {
        var all = await Task.Run(() => QueryUsers(BuildFilter(query.Search, query.Department), ct), ct);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, MinPageSize, MaxPageSize);
        var totalCount = all.Count;

        var items = all
            .OrderBy(u => u.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<DirectoryUser>(items, page, pageSize, totalCount);
    }

    public async Task<DirectoryUser?> GetUser(string id, CancellationToken ct)
    {
        var matches = await Task.Run(
            () => QueryUsers($"(&{_ldap.UserFilter}(objectGUID={EscapeGuid(id)}))", ct),
            ct);

        // objectGUID equality is the precise lookup; fall back to a client-side id match for providers
        // that surface the GUID in string form rather than as a binary attribute.
        return matches.FirstOrDefault()
            ?? (await Task.Run(() => QueryUsers(_ldap.UserFilter, ct), ct))
                .FirstOrDefault(u => u.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<string>> GetDepartments(CancellationToken ct)
    {
        var all = await Task.Run(() => QueryUsers(_ldap.UserFilter, ct), ct);

        IReadOnlyList<string> departments = all
            .Select(u => u.Department)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return departments;
    }

    private List<DirectoryUser> QueryUsers(string filter, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            var connectionOptions = new LdapConnectionOptions();
            if (_ldap.UseSsl)
            {
                connectionOptions.UseSsl();
            }

            using var connection = new LdapConnection(connectionOptions);
            connection.Connect(_ldap.Host, _ldap.Port);
            connection.Bind(LdapConnection.LdapV3, _ldap.BindDn, _ldap.BindPassword);

            var results = connection.Search(
                _ldap.BaseDn,
                LdapConnection.ScopeSub,
                filter,
                UserAttributes,
                typesOnly: false);

            var users = new List<DirectoryUser>();
            while (results.HasMore())
            {
                ct.ThrowIfCancellationRequested();
                users.Add(MapEntry(results.Next()));
            }

            return users;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (LdapException ex)
        {
            throw new DirectoryException(
                $"LDAP query against '{_ldap.Host}:{_ldap.Port}' failed: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            throw new DirectoryException(
                $"Unable to reach the LDAP directory at '{_ldap.Host}:{_ldap.Port}'.", ex);
        }
    }

    private static DirectoryUser MapEntry(LdapEntry entry)
    {
        var displayName = Attr(entry, "displayName") ?? Attr(entry, "cn") ?? entry.Dn;
        var uac = ParseInt(Attr(entry, "userAccountControl"));
        var enabled = (uac & AccountDisable) == 0;

        return new DirectoryUser(
            Id: Attr(entry, "objectGUID") ?? entry.Dn,
            UserName: Attr(entry, "sAMAccountName") ?? string.Empty,
            DisplayName: displayName,
            Email: Attr(entry, "mail") ?? string.Empty,
            JobTitle: Attr(entry, "title") ?? string.Empty,
            Department: Attr(entry, "department") ?? string.Empty,
            PhoneNumber: Attr(entry, "telephoneNumber"),
            OfficeLocation: Attr(entry, "physicalDeliveryOfficeName"),
            Enabled: enabled,
            Groups: GroupNames(entry));
    }

    private static string? Attr(LdapEntry entry, string name)
    {
        var attribute = entry.GetAttribute(name);
        var value = attribute?.StringValue;
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static IReadOnlyList<string> GroupNames(LdapEntry entry)
    {
        var memberOf = entry.GetAttribute("memberOf");
        if (memberOf?.StringValueArray is not { Length: > 0 } dns)
        {
            return [];
        }

        return dns
            .Select(ExtractCn)
            .Where(cn => !string.IsNullOrWhiteSpace(cn))
            .Select(cn => cn!)
            .ToList();
    }

    /// <summary>Extracts the CN component from a group distinguished name (e.g. <c>CN=Engineering,OU=Groups,DC=contoso,DC=com</c> -&gt; <c>Engineering</c>).</summary>
    private static string? ExtractCn(string distinguishedName)
    {
        foreach (var rdn in distinguishedName.Split(','))
        {
            var trimmed = rdn.Trim();
            if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[3..];
            }
        }

        return null;
    }

    private string BuildFilter(string? search, string? department)
    {
        var clauses = new List<string> { _ldap.UserFilter };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = EscapeFilter(search.Trim());
            clauses.Add(
                $"(|(displayName=*{term}*)(mail=*{term}*)(sAMAccountName=*{term}*))");
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            clauses.Add($"(department={EscapeFilter(department.Trim())})");
        }

        return clauses.Count == 1 ? clauses[0] : $"(&{string.Concat(clauses)})";
    }

    private static int ParseInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : 0;

    /// <summary>Escapes special characters in an LDAP search filter assertion value (RFC 4515).</summary>
    private static string EscapeFilter(string value) => value
        .Replace("\\", "\\5c")
        .Replace("*", "\\2a")
        .Replace("(", "\\28")
        .Replace(")", "\\29")
        .Replace("\0", "\\00");

    /// <summary>Escapes a GUID string value for use in an objectGUID filter assertion.</summary>
    private static string EscapeGuid(string value) => EscapeFilter(value);
}
