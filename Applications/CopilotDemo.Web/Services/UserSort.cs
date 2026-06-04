namespace CopilotDemo.Web.Services;

/// <summary>The columns the user table can be sorted by (page-local, client-side).</summary>
public enum UserSortColumn
{
    Name,
    Department
}

/// <summary>An immutable sort selection: which column, and ascending or descending.</summary>
public readonly record struct UserSort(UserSortColumn Column, bool Ascending)
{
    /// <summary>Sorts the supplied users by the current selection, keeping the comparison stable.</summary>
    public static IReadOnlyList<DirectoryUser> Apply(IReadOnlyList<DirectoryUser> users, UserSort sort)
    {
        Func<DirectoryUser, string> key = sort.Column switch
        {
            UserSortColumn.Department => u => u.Department,
            _ => u => u.DisplayName
        };
        var ordered = sort.Ascending
            ? users.OrderBy(key, StringComparer.OrdinalIgnoreCase)
            : users.OrderByDescending(key, StringComparer.OrdinalIgnoreCase);
        // Tie-break on display name so equal departments keep a deterministic order.
        return ordered.ThenBy(u => u.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
