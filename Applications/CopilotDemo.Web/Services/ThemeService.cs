using Microsoft.JSInterop;

namespace CopilotDemo.Web.Services;

/// <summary>
/// Tracks the active color theme ("light" or "dark") and persists it to localStorage via the
/// <c>copilotTheme</c> JS interop helper. Components subscribe to <see cref="Changed"/> to re-render
/// when the theme flips.
/// </summary>
public sealed class ThemeService(IJSRuntime js)
{
    /// <summary>The current theme. Defaults to light until <see cref="Initialize"/> resolves the stored value.</summary>
    public string Current { get; private set; } = "light";

    /// <summary>True when the dark theme is active.</summary>
    public bool IsDark => Current == "dark";

    /// <summary>Raised after the theme changes so subscribers can re-render.</summary>
    public event Action? Changed;

    /// <summary>Reads the persisted (or OS-preferred) theme and applies it. Call once after first render.</summary>
    public async Task Initialize()
    {
        Current = await js.InvokeAsync<string>("copilotTheme.get");
        await js.InvokeVoidAsync("copilotTheme.set", Current);
        Changed?.Invoke();
    }

    /// <summary>Flips between light and dark, persists the choice, and notifies subscribers.</summary>
    public async Task Toggle()
    {
        Current = IsDark ? "light" : "dark";
        await js.InvokeVoidAsync("copilotTheme.set", Current);
        Changed?.Invoke();
    }
}
