namespace CopilotDemo.API.Tests;

/// <summary>
/// Smoke tests for the co-host wiring: unknown (client-side) routes must fall back to the WASM
/// <c>index.html</c> so deep links and refreshes survive, and the health endpoint must report healthy.
/// </summary>
[Collection(DirectoryApiCollection.Name)]
public sealed class CoHostFallbackTests(DirectoryApiFactory factory)
{
    private readonly DirectoryApiFactory _factory = factory;

    [Fact]
    public async Task GetRoot_ReturnsWasmIndexHtml()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/");

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"app\">", body);
        Assert.Contains("blazor.webassembly.js", body);
    }

    [Fact]
    public async Task GetUnknownClientRoute_FallsBackToIndexHtml()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/users");

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"app\">", body);
    }

    [Fact]
    public async Task GetHealth_ReturnsHealthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(payload);
        Assert.Equal("healthy", payload.Status);
    }

    private sealed record HealthResponse(string Status);
}
