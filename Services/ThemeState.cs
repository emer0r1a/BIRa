using Microsoft.JSInterop;

namespace BIRa.Services;

/// <summary>
/// Persists and broadcasts the user's preferred colour scheme (light / dark).
/// A singleton so every component shares the same state.
/// </summary>
public class ThemeState
{
    private readonly IJSRuntime js;
    private bool _dark;

    public ThemeState(IJSRuntime js) => this.js = js;

    public bool IsDark => _dark;

    public event Action? Changed;

    /// <summary>Reads the saved preference from localStorage and applies it.</summary>
    public async Task InitAsync()
    {
        try
        {
            var saved = await js.InvokeAsync<string?>("localStorage.getItem", "bira-theme");
            _dark = saved == "dark";
            await ApplyAsync();
        }
        catch { /* JS not ready yet */ }
    }

    public async Task ToggleAsync()
    {
        _dark = !_dark;
        await ApplyAsync();
        Changed?.Invoke();
    }

    private async Task ApplyAsync()
    {
        try
        {
            await js.InvokeVoidAsync("biraSetTheme", _dark);
        }
        catch { }
    }
}
