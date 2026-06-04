using System.Net;
using System.Net.Http.Json;

namespace CopilotDemo.Web.Services;

/// <summary>
/// Typed <see cref="HttpClient"/> wrapper over the directory API (<c>/api/users</c>). Components and
/// pages call this client; they never touch <see cref="HttpClient"/> directly. The base address is the
/// co-hosting origin, configured where the client is registered in <c>Program.cs</c>.
/// </summary>
public sealed class DirectoryApiClient(HttpClient http)
{
    /// <summary>Searches and pages users. Returns an empty page rather than throwing on an empty body.</summary>
    public async Task<PagedResult<DirectoryUser>> SearchUsers(UserQuery query, CancellationToken ct)
    {
        var result = await http.GetFromJsonAsync<PagedResult<DirectoryUser>>(BuildUsersUrl(query), ct);
        return result ?? new PagedResult<DirectoryUser>([], query.Page, query.PageSize, 0);
    }

    /// <summary>Fetches a single user by id, or null when the API returns 404.</summary>
    public async Task<DirectoryUser?> GetUser(string id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/users/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DirectoryUser>(ct);
    }

    /// <summary>Returns the distinct, sorted departments for the filter dropdown.</summary>
    public async Task<IReadOnlyList<string>> GetDepartments(CancellationToken ct)
    {
        var departments = await http.GetFromJsonAsync<IReadOnlyList<string>>("api/users/departments", ct);
        return departments ?? [];
    }

    private static string BuildUsersUrl(UserQuery query)
    {
        var parts = new List<string>
        {
            $"page={query.Page}",
            $"pageSize={query.PageSize}"
        };
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            parts.Add($"search={Uri.EscapeDataString(query.Search)}");
        }
        if (!string.IsNullOrWhiteSpace(query.Department))
        {
            parts.Add($"department={Uri.EscapeDataString(query.Department)}");
        }
        return $"api/users?{string.Join('&', parts)}";
    }
}
