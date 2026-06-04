namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Deterministic seed data backing <see cref="InMemoryDirectoryService"/>. The lists are fixed at
/// compile time so the app behaves identically on every run with no external dependency. Roughly 40
/// users spread across six departments and eight groups, with a few intentionally disabled accounts
/// and varied group memberships to exercise the UI states.
/// </summary>
public static class SeedData
{
    /// <summary>The eight directory groups available in the seed set.</summary>
    public static IReadOnlyList<DirectoryGroup> Groups { get; } =
    [
        new("g-all-staff", "All Staff", "Every active employee at Contoso."),
        new("g-domain-users", "Domain Users", "Default primary group for all domain accounts."),
        new("g-leadership", "Leadership", "Executives and department heads."),
        new("g-engineering", "Engineering", "Engineering organization distribution list."),
        new("g-sales", "Sales", "Sales organization distribution list."),
        new("g-marketing", "Marketing", "Marketing organization distribution list."),
        new("g-vpn-users", "VPN Users", "Members allowed to connect over the corporate VPN."),
        new("g-finance-approvers", "Finance Approvers", "Users who can approve expense reports.")
    ];

    /// <summary>The seeded users. Emails follow <c>first.last@contoso.com</c>.</summary>
    public static IReadOnlyList<DirectoryUser> Users { get; } = BuildUsers();

    private static IReadOnlyList<DirectoryUser> BuildUsers()
    {
        // Common group bundles to keep memberships readable.
        string[] baseGroups = ["Domain Users", "All Staff"];

        return
        [
            // ---- Engineering ----
            User("Olivia Bennett", "Engineering", "VP of Engineering",
                "+1-206-555-0101", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "Engineering", "VPN Users"),
            User("Liam Carter", "Engineering", "Engineering Manager",
                "+1-206-555-0102", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering", "VPN Users"),
            User("Sophia Nguyen", "Engineering", "Principal Software Engineer",
                "+1-206-555-0103", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering", "VPN Users"),
            User("Noah Patel", "Engineering", "Senior Software Engineer",
                "+1-206-555-0104", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering"),
            User("Emma Rodriguez", "Engineering", "Software Engineer",
                "+1-206-555-0105", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering"),
            User("Mason Walsh", "Engineering", "Software Engineer",
                "+1-206-555-0106", "Remote", enabled: true,
                "Domain Users", "All Staff", "Engineering", "VPN Users"),
            User("Ava Thompson", "Engineering", "Site Reliability Engineer",
                "+1-206-555-0107", "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering", "VPN Users"),
            User("Ethan Brooks", "Engineering", "QA Engineer",
                "+1-206-555-0108", "Seattle HQ - 4F", enabled: false,
                "Domain Users", "All Staff", "Engineering"),
            User("Isabella Hughes", "Engineering", "Software Engineer Intern",
                null, "Seattle HQ - 4F", enabled: true,
                "Domain Users", "All Staff", "Engineering"),

            // ---- Sales ----
            User("James Sullivan", "Sales", "VP of Sales",
                "+1-415-555-0201", "San Francisco - 12F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "Sales", "VPN Users"),
            User("Charlotte Diaz", "Sales", "Regional Sales Manager",
                "+1-415-555-0202", "San Francisco - 12F", enabled: true,
                "Domain Users", "All Staff", "Sales", "VPN Users"),
            User("Benjamin Foster", "Sales", "Account Executive",
                "+1-415-555-0203", "San Francisco - 12F", enabled: true,
                "Domain Users", "All Staff", "Sales"),
            User("Amelia Reed", "Sales", "Account Executive",
                "+1-415-555-0204", "Remote", enabled: true,
                "Domain Users", "All Staff", "Sales", "VPN Users"),
            User("Lucas Morgan", "Sales", "Sales Development Rep",
                "+1-415-555-0205", "San Francisco - 12F", enabled: true,
                "Domain Users", "All Staff", "Sales"),
            User("Mia Coleman", "Sales", "Sales Development Rep",
                "+1-415-555-0206", "San Francisco - 12F", enabled: false,
                "Domain Users", "All Staff", "Sales"),
            User("Henry Bishop", "Sales", "Solutions Engineer",
                "+1-415-555-0207", "San Francisco - 12F", enabled: true,
                "Domain Users", "All Staff", "Sales", "Engineering", "VPN Users"),

            // ---- Marketing ----
            User("Evelyn Price", "Marketing", "VP of Marketing",
                "+1-512-555-0301", "Austin - 3F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "Marketing", "VPN Users"),
            User("Alexander Hayes", "Marketing", "Content Marketing Manager",
                "+1-512-555-0302", "Austin - 3F", enabled: true,
                "Domain Users", "All Staff", "Marketing"),
            User("Harper Long", "Marketing", "Product Marketing Manager",
                "+1-512-555-0303", "Austin - 3F", enabled: true,
                "Domain Users", "All Staff", "Marketing", "VPN Users"),
            User("Daniel Ward", "Marketing", "Marketing Analyst",
                "+1-512-555-0304", "Austin - 3F", enabled: true,
                "Domain Users", "All Staff", "Marketing"),
            User("Abigail Cooper", "Marketing", "Social Media Specialist",
                "+1-512-555-0305", "Remote", enabled: true,
                "Domain Users", "All Staff", "Marketing"),
            User("Sebastian Gray", "Marketing", "Graphic Designer",
                null, "Austin - 3F", enabled: false,
                "Domain Users", "All Staff", "Marketing"),

            // ---- HR ----
            User("Elizabeth Ross", "HR", "Chief People Officer",
                "+1-312-555-0401", "Chicago - 8F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "VPN Users"),
            User("Matthew Perry", "HR", "HR Business Partner",
                "+1-312-555-0402", "Chicago - 8F", enabled: true,
                "Domain Users", "All Staff"),
            User("Sofia Russell", "HR", "Recruiter",
                "+1-312-555-0403", "Chicago - 8F", enabled: true,
                "Domain Users", "All Staff"),
            User("David Hughes", "HR", "People Operations Coordinator",
                "+1-312-555-0404", "Chicago - 8F", enabled: true,
                "Domain Users", "All Staff"),
            User("Grace Bell", "HR", "HR Generalist",
                "+1-312-555-0405", "Remote", enabled: false,
                "Domain Users", "All Staff"),

            // ---- Finance ----
            User("William Hart", "Finance", "Chief Financial Officer",
                "+1-212-555-0501", "New York - 20F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "Finance Approvers", "VPN Users"),
            User("Chloe Watson", "Finance", "Controller",
                "+1-212-555-0502", "New York - 20F", enabled: true,
                "Domain Users", "All Staff", "Finance Approvers", "VPN Users"),
            User("Jack Murphy", "Finance", "Senior Accountant",
                "+1-212-555-0503", "New York - 20F", enabled: true,
                "Domain Users", "All Staff", "Finance Approvers"),
            User("Lily Edwards", "Finance", "Accountant",
                "+1-212-555-0504", "New York - 20F", enabled: true,
                "Domain Users", "All Staff"),
            User("Owen Fisher", "Finance", "Financial Analyst",
                "+1-212-555-0505", "Remote", enabled: true,
                "Domain Users", "All Staff", "VPN Users"),
            User("Zoe Powell", "Finance", "Payroll Specialist",
                "+1-212-555-0506", "New York - 20F", enabled: false,
                "Domain Users", "All Staff"),

            // ---- Operations ----
            User("Samuel Gibson", "Operations", "VP of Operations",
                "+1-720-555-0601", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff", "Leadership", "VPN Users"),
            User("Victoria Hayes", "Operations", "Operations Manager",
                "+1-720-555-0602", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff", "VPN Users"),
            User("Joseph Barnes", "Operations", "IT Administrator",
                "+1-720-555-0603", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff", "Engineering", "VPN Users"),
            User("Hannah Mills", "Operations", "Facilities Coordinator",
                "+1-720-555-0604", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff"),
            User("Andrew Cox", "Operations", "Procurement Specialist",
                "+1-720-555-0605", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff"),
            User("Natalie Ward", "Operations", "Office Manager",
                null, "Denver - 2F", enabled: true,
                "Domain Users", "All Staff"),
            User("Christopher Hale", "Operations", "Logistics Coordinator",
                "+1-720-555-0606", "Remote", enabled: false,
                "Domain Users", "All Staff"),
            User("Aria Stevens", "Operations", "Operations Analyst",
                "+1-720-555-0607", "Denver - 2F", enabled: true,
                "Domain Users", "All Staff", "VPN Users")
        ];
    }

    private static DirectoryUser User(
        string displayName,
        string department,
        string jobTitle,
        string? phoneNumber,
        string? officeLocation,
        bool enabled,
        params string[] groups)
    {
        var parts = displayName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var first = parts[0].ToLowerInvariant();
        var last = (parts.Length > 1 ? parts[1] : parts[0]).ToLowerInvariant();
        var userName = $"{first}.{last}";
        var email = $"{userName}@contoso.com";

        // Deterministic, stable id derived from the userName so seed data never shifts between runs.
        var id = DeterministicGuid(userName).ToString();

        return new DirectoryUser(
            Id: id,
            UserName: userName,
            DisplayName: displayName,
            Email: email,
            JobTitle: jobTitle,
            Department: department,
            PhoneNumber: phoneNumber,
            OfficeLocation: officeLocation,
            Enabled: enabled,
            Groups: groups);
    }

    private static Guid DeterministicGuid(string value)
    {
        var bytes = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return new Guid(bytes);
    }
}
