using Microsoft.AspNetCore.Mvc;

namespace CopilotDemo.API.Controllers;

/// <summary>
/// Read-only access to the directory: search and page users, fetch a single user, and list the
/// distinct departments used by the filter dropdown. Backed by <see cref="IDirectoryService"/>, whose
/// concrete provider (in-memory seed data or live LDAP) is selected by configuration.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/users")]
public class UsersController(IDirectoryService directory) : ControllerBase
{
    /// <summary>Searches and pages directory users.</summary>
    /// <param name="query">
    /// Optional case-insensitive <c>search</c> (display name / email / user name), optional
    /// <c>department</c> filter, and 1-based <c>page</c> / <c>pageSize</c> (clamped to 1..100).
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A page of matching users plus paging metadata.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DirectoryUser>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<PagedResult<DirectoryUser>>> SearchUsers(
        [FromQuery] UserQuery query,
        CancellationToken ct)
    {
        var result = await directory.SearchUsers(query, ct);
        return Ok(result);
    }

    /// <summary>Returns the distinct list of departments, sorted, for the filter dropdown.</summary>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("departments")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetDepartments(CancellationToken ct)
    {
        var departments = await directory.GetDepartments(ct);
        return Ok(departments);
    }

    /// <summary>Fetches a single user by id.</summary>
    /// <param name="id">The user's directory id (seeded GUID or AD objectGUID).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or 404 if no user has that id.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(DirectoryUser), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<DirectoryUser>> GetUser(string id, CancellationToken ct)
    {
        var user = await directory.GetUser(id, ct);
        return user is null ? NotFound() : Ok(user);
    }
}
