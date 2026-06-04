namespace CopilotDemo.API.Tests;

/// <summary>
/// Shares a single <see cref="DirectoryApiFactory"/> across every API integration test class.
/// <c>WebApplicationFactory&lt;Program&gt;</c> resolves the host through a process-wide
/// <c>HostFactoryResolver</c> listener, so spinning up more than one factory in the same process is
/// unreliable. Funnelling all classes through one collection means the host is built exactly once.
/// </summary>
[CollectionDefinition(Name)]
public sealed class DirectoryApiCollection : ICollectionFixture<DirectoryApiFactory>
{
    public const string Name = "DirectoryApi";
}
