using System.Text.Json;
using Microsoft.JSInterop;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace BIRa.Services;

/// Keeps the Supabase login session in the browser, so refreshing the page doesn't log people out.
/// "Keep me logged in" uses localStorage. Otherwise the session lives in sessionStorage and ends with the tab.
public class LocalStorageSessionHandler : IGotrueSessionPersistence<Session>
{
    private const string Key = "bira.session";
    private readonly IJSInProcessRuntime js;

    public LocalStorageSessionHandler(IJSRuntime runtime) => js = (IJSInProcessRuntime)runtime;

    /// Set before logging in. true = localStorage, false = sessionStorage.
    public bool Remember { get; set; } = true;

    public void SaveSession(Session session)
    {
        var json = JsonSerializer.Serialize(session);
        var store = Remember ? "localStorage" : "sessionStorage";
        var other = Remember ? "sessionStorage" : "localStorage";
        js.InvokeVoid($"{store}.setItem", Key, json);
        js.InvokeVoid($"{other}.removeItem", Key);
    }

    public void DestroySession()
    {
        js.InvokeVoid("localStorage.removeItem", Key);
        js.InvokeVoid("sessionStorage.removeItem", Key);
    }

    public Session? LoadSession()
    {
        var json = js.Invoke<string?>("localStorage.getItem", Key) ?? js.Invoke<string?>("sessionStorage.getItem", Key);
        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<Session>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
