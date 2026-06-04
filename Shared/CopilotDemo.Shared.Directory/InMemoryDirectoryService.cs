namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Directory provider backed by deterministic <see cref="SeedData"/>. This is the zero-config default:
/// it requires no external server and returns the same data on every run. It implements
/// case-insensitive substring search over display name, email, and user name, an exact-ish department
/// filter, clamped paging, lookup by id, and a distinct sorted department list.
/// </summary>
public sealed class InMemoryDirectoryService : IDirectoryService
{
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private readonly IReadOnlyList<DirectoryUser> _users = SeedData.Users;

    public Task<PagedResult<DirectoryUser>> SearchUsers(UserQuery query, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IEnumerable<DirectoryUser> filtered = _users;

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            filtered = filtered.Where(u =>
                u.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Department))
        {
            var department = query.Department.Trim();
            filtered = filtered.Where(u =>
                u.Department.Equals(department, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered
            .OrderBy(u => u.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, MinPageSize, MaxPageSize);
        var totalCount = ordered.Count;

        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var result = new PagedResult<DirectoryUser>(items, page, pageSize, totalCount);
        return Task.FromResult(result);
    }

    public Task<DirectoryUser?> GetUser(string id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var user = _users.FirstOrDefault(u =>
            u.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(user);
    }

    public Task<IReadOnlyList<string>> GetDepartments(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<string> departments = _users
            .Select(u => u.Department)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Task.FromResult(departments);
    }
}
