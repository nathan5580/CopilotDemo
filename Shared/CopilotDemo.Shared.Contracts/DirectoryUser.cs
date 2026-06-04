namespace CopilotDemo.Shared.Contracts;

public record DirectoryUser(
    string Id,                 // objectGUID or seeded guid
    string UserName,           // sAMAccountName
    string DisplayName,
    string Email,
    string JobTitle,
    string Department,
    string? PhoneNumber,
    string? OfficeLocation,
    bool Enabled,
    IReadOnlyList<string> Groups);
