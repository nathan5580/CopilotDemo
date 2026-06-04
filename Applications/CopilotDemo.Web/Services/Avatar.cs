using System.Globalization;

namespace CopilotDemo.Web.Services;

/// <summary>
/// Derives a stable avatar appearance (initials plus a deterministic color) from a person's name.
/// The color is emitted as an inline <c>background</c> value so Tailwind's class scanner is never
/// asked to generate a dynamically-named utility (which it cannot do).
/// </summary>
public static class Avatar
{
    /// <summary>Up to two uppercase initials taken from the display name; "?" when empty.</summary>
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            return parts[0][..1].ToUpper(CultureInfo.InvariantCulture);
        }
        var first = parts[0][..1];
        var last = parts[^1][..1];
        return (first + last).ToUpper(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A CSS gradient background for the avatar, deterministic from the name. Hue comes from a stable
    /// hash so the same person always gets the same color; saturation/lightness are tuned to read well
    /// against white text in both themes.
    /// </summary>
    public static string Background(string? name)
    {
        var hue = Hue(name);
        var hue2 = (hue + 24) % 360;
        return $"background-image:linear-gradient(135deg,hsl({hue} 62% 48%),hsl({hue2} 64% 38%));";
    }

    private static int Hue(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return 220;
        }
        // FNV-1a 32-bit: stable across runs and platforms (unlike string.GetHashCode in some configs).
        uint hash = 2166136261;
        foreach (var c in name)
        {
            hash ^= c;
            hash *= 16777619;
        }
        return (int)(hash % 360);
    }
}
