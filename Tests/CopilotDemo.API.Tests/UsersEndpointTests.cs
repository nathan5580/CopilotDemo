using CopilotDemo.Shared.Directory;

namespace CopilotDemo.API.Tests;

/// <summary>
/// Integration tests over the <c>/api/users</c> surface, exercised through the co-hosted host with the
/// deterministic in-memory provider. These verify the controller wiring, query binding, and JSON shape
/// end to end rather than the service logic in isolation (that is covered by the unit tests).
/// </summary>
[Collection(DirectoryApiCollection.Name)]
public sealed class UsersEndpointTests(DirectoryApiFactory factory)
{
    private readonly DirectoryApiFactory _factory = factory;

    private static readonly DirectoryUser SampleUser = SeedData.Users[0];

    [Fact]
    public async Task GetUsers_ReturnsOkWithSeededItems()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<PagedResult<DirectoryUser>>();
        Assert.NotNull(result);
        Assert.NotEmpty(result.Items);
        Assert.Equal(SeedData.Users.Count, result.TotalCount);
    }

    [Fact]
    public async Task GetUsers_WithSearch_NarrowsResults()
    {
        var client = _factory.CreateClient();

        var all = await client.GetFromJsonAsync<PagedResult<DirectoryUser>>("/api/users?pageSize=100");
        var narrowed = await client.GetFromJsonAsync<PagedResult<DirectoryUser>>("/api/users?search=olivia&pageSize=100");

        Assert.NotNull(all);
        Assert.NotNull(narrowed);
        Assert.True(narrowed.TotalCount < all.TotalCount);
        Assert.NotEmpty(narrowed.Items);
        Assert.All(narrowed.Items, u => Assert.Contains("olivia", u.DisplayName, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetUsers_WithPaging_ReturnsRequestedPage()
    {
        var client = _factory.CreateClient();

        var page1 = await client.GetFromJsonAsync<PagedResult<DirectoryUser>>("/api/users?page=1&pageSize=5");
        var page2 = await client.GetFromJsonAsync<PagedResult<DirectoryUser>>("/api/users?page=2&pageSize=5");

        Assert.NotNull(page1);
        Assert.NotNull(page2);

        Assert.Equal(1, page1.Page);
        Assert.Equal(5, page1.PageSize);
        Assert.Equal(5, page1.Items.Count);

        Assert.Equal(2, page2.Page);
        Assert.Equal(5, page2.Items.Count);

        var page1Ids = page1.Items.Select(u => u.Id).ToHashSet();
        Assert.DoesNotContain(page2.Items, u => page1Ids.Contains(u.Id));
    }

    [Fact]
    public async Task GetUserById_ExistingId_ReturnsOk()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/users/{SampleUser.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<DirectoryUser>();
        Assert.NotNull(user);
        Assert.Equal(SampleUser.Id, user.Id);
        Assert.Equal(SampleUser.DisplayName, user.DisplayName);
    }

    [Fact]
    public async Task GetUserById_UnknownId_ReturnsNotFound()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDepartments_ReturnsDistinctSortedList()
    {
        var client = _factory.CreateClient();

        var departments = await client.GetFromJsonAsync<IReadOnlyList<string>>("/api/users/departments");

        Assert.NotNull(departments);
        Assert.NotEmpty(departments);

        var expected = SeedData.Users
            .Select(u => u.Department)
            .Distinct()
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.Equal(expected, departments);
    }
}
