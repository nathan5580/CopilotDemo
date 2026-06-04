namespace CopilotDemo.Shared.Directory.Tests;

/// <summary>
/// Unit tests for <see cref="InMemoryDirectoryService"/>: case-insensitive search across
/// name/email/username, department filtering, paging math with clamping, get-by-id hit and miss,
/// distinct sorted departments, and that disabled accounts are returned. Assertions derive their
/// expectations from <see cref="SeedData"/> so they stay correct if the seed set changes.
/// </summary>
public sealed class InMemoryDirectoryServiceTests
{
    private static readonly int TotalUsers = SeedData.Users.Count;

    private static InMemoryDirectoryService NewService() => new();

    private static async Task<PagedResult<DirectoryUser>> Search(UserQuery query)
    {
        // Callers pass pageSize 100 (the clamp ceiling) when they need every match returned for counting.
        var service = NewService();
        return await service.SearchUsers(query, CancellationToken.None);
    }

    [Theory]
    [InlineData("olivia bennett")] // display name, lowercase
    [InlineData("OLIVIA BENNETT")] // display name, uppercase
    [InlineData("Olivia.Bennett")] // mixed case substring spanning user name + email
    public async Task Search_ByDisplayName_IsCaseInsensitive(string term)
    {
        var result = await Search(new UserQuery { Search = term, PageSize = 100 });

        Assert.Contains(result.Items, u => u.DisplayName == "Olivia Bennett");
    }

    [Fact]
    public async Task Search_MatchesEmail_CaseInsensitively()
    {
        var result = await Search(new UserQuery { Search = "JAMES.SULLIVAN@CONTOSO.COM", PageSize = 100 });

        Assert.Single(result.Items);
        Assert.Equal("james.sullivan@contoso.com", result.Items[0].Email);
    }

    [Fact]
    public async Task Search_MatchesUserName_CaseInsensitively()
    {
        var result = await Search(new UserQuery { Search = "SOPHIA.NGUYEN", PageSize = 100 });

        Assert.Single(result.Items);
        Assert.Equal("sophia.nguyen", result.Items[0].UserName);
    }

    [Fact]
    public async Task Search_NoMatch_ReturnsEmpty()
    {
        var result = await Search(new UserQuery { Search = "zzz-no-such-person", PageSize = 100 });

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }

    [Fact]
    public async Task Search_BlankSearch_ReturnsAllUsers()
    {
        var result = await Search(new UserQuery { Search = "   ", PageSize = 100 });

        Assert.Equal(TotalUsers, result.TotalCount);
    }

    [Fact]
    public async Task Search_DepartmentFilter_ReturnsOnlyThatDepartment()
    {
        var result = await Search(new UserQuery { Department = "Engineering", PageSize = 100 });

        var expected = SeedData.Users.Count(u => u.Department == "Engineering");
        Assert.Equal(expected, result.TotalCount);
        Assert.All(result.Items, u => Assert.Equal("Engineering", u.Department));
    }

    [Fact]
    public async Task Search_DepartmentFilter_IsCaseInsensitive()
    {
        var result = await Search(new UserQuery { Department = "engineering", PageSize = 100 });

        var expected = SeedData.Users.Count(u => u.Department == "Engineering");
        Assert.Equal(expected, result.TotalCount);
    }

    [Fact]
    public async Task Search_SearchAndDepartment_CombineAsAnd()
    {
        // "Hughes" is shared by David Hughes (HR) and Isabella Hughes (Engineering). Searching for the
        // surname AND filtering to Engineering must narrow to exactly the Engineering Hughes: an OR would
        // return both, and a search that ignored the department filter would return all of Engineering.
        var result = await Search(new UserQuery { Search = "hughes", Department = "Engineering", PageSize = 100 });

        Assert.Single(result.Items);
        Assert.Equal("Isabella Hughes", result.Items[0].DisplayName);
        Assert.Equal("Engineering", result.Items[0].Department);
    }

    [Fact]
    public async Task Search_DisabledUsers_AreIncludedInResults()
    {
        var result = await Search(new UserQuery { PageSize = 100 });

        Assert.Contains(result.Items, u => !u.Enabled);
    }

    [Fact]
    public async Task Search_Paging_ReturnsCorrectMetadataAndSlice()
    {
        const int pageSize = 5;
        var result = await Search(new UserQuery { Page = 2, PageSize = pageSize });

        Assert.Equal(2, result.Page);
        Assert.Equal(pageSize, result.PageSize);
        Assert.Equal(TotalUsers, result.TotalCount);
        Assert.Equal(pageSize, result.Items.Count);
    }

    [Fact]
    public async Task Search_TotalPages_RoundsUp()
    {
        const int pageSize = 7;
        var result = await Search(new UserQuery { Page = 1, PageSize = pageSize });

        var expectedPages = (int)Math.Ceiling(TotalUsers / (double)pageSize);
        Assert.Equal(expectedPages, result.TotalPages);
    }

    [Fact]
    public async Task Search_PagesAreDisjointAndCoverAllUsers()
    {
        const int pageSize = 10;
        var service = NewService();

        var seen = new List<string>();
        var totalPages = (int)Math.Ceiling(TotalUsers / (double)pageSize);

        for (var page = 1; page <= totalPages; page++)
        {
            var result = await service.SearchUsers(new UserQuery { Page = page, PageSize = pageSize }, CancellationToken.None);
            seen.AddRange(result.Items.Select(u => u.Id));
        }

        Assert.Equal(TotalUsers, seen.Count);
        Assert.Equal(TotalUsers, seen.Distinct().Count());
    }

    [Theory]
    [InlineData(0, 1)]      // page below 1 clamps to 1
    [InlineData(-5, 1)]     // negative page clamps to 1
    [InlineData(1, 1)]
    public async Task Search_PageBelowOne_ClampsToOne(int requestedPage, int expectedPage)
    {
        var result = await Search(new UserQuery { Page = requestedPage, PageSize = 5 });

        Assert.Equal(expectedPage, result.Page);
    }

    [Theory]
    [InlineData(0, 1)]      // below minimum clamps to 1
    [InlineData(-10, 1)]    // negative clamps to 1
    [InlineData(1000, 100)] // above maximum clamps to 100
    [InlineData(20, 20)]    // in-range unchanged
    public async Task Search_PageSize_IsClamped(int requestedPageSize, int expectedPageSize)
    {
        var result = await Search(new UserQuery { PageSize = requestedPageSize });

        Assert.Equal(expectedPageSize, result.PageSize);
    }

    [Fact]
    public async Task GetUser_ExistingId_ReturnsUser()
    {
        var service = NewService();
        var target = SeedData.Users[0];

        var user = await service.GetUser(target.Id, CancellationToken.None);

        Assert.NotNull(user);
        Assert.Equal(target.Id, user.Id);
        Assert.Equal(target.DisplayName, user.DisplayName);
    }

    [Fact]
    public async Task GetUser_UnknownId_ReturnsNull()
    {
        var service = NewService();

        var user = await service.GetUser(Guid.NewGuid().ToString(), CancellationToken.None);

        Assert.Null(user);
    }

    [Fact]
    public async Task GetDepartments_AreDistinctAndSorted()
    {
        var service = NewService();

        var departments = await service.GetDepartments(CancellationToken.None);

        var expected = SeedData.Users
            .Select(u => u.Department)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.Equal(expected, departments);
        Assert.Equal(departments.Distinct().Count(), departments.Count);
    }
}
