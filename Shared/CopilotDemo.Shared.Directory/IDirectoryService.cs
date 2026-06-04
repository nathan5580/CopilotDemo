using CopilotDemo.Shared.Contracts;

namespace CopilotDemo.Shared.Directory;

public interface IDirectoryService
{
    Task<PagedResult<DirectoryUser>> SearchUsers(UserQuery query, CancellationToken ct);
    Task<DirectoryUser?> GetUser(string id, CancellationToken ct);
    Task<IReadOnlyList<string>> GetDepartments(CancellationToken ct);
}
