using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace BIRa.Services;

[Table("profiles")]
public class ProfileRow : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; } = "";

    [Column("full_name")]
    public string FullName { get; set; } = "";

    [Column("account_type")]
    public string? AccountType { get; set; }
}

/// Who is signed in. Components read this, and AuthState raises Changed when it changes.
public class AuthState
{
    private readonly Supabase.Client db;

    public AuthState(Supabase.Client db)
    {
        this.db = db;
    }

    public bool IsReady { get; private set; }

    public bool IsSignedIn => db.Auth.CurrentUser is not null;

    public string? UserId => db.Auth.CurrentUser?.Id;

    public string? Email => db.Auth.CurrentUser?.Email;

    /// The name from the profile, falling back to the part of the email before the "@".
    public string FullName { get; private set; } = "";

    /// The user's selected account type (e.g. "Freelancer", "admin").
    public string AccountType { get; private set; } = "";

    /// "admin" account type grants the admin dashboard and verified-answer controls.
    public bool IsAdmin { get; private set; }

    /// "recovery" when the page was opened from a password reset link, otherwise "signup" or similar. Null for a normal visit.
    public string? CallbackType { get; private set; }

    /// Set when a link from an email failed, e.g. it expired.
    public string? CallbackError { get; private set; }

    public event Action? Changed;

    /// Starts the Supabase client, restores a saved session, and handles links from emails.
    public async Task InitializeAsync(string currentUri)
    {
        if (IsReady) return;

        try
        {
            await db.InitializeAsync();
        }
        catch
        {
            // Offline or a bad key. The app still loads, and sign-in will explain the problem.
        }

        var uri = new Uri(currentUri);
        var fragment = uri.Fragment.TrimStart('#');
        if (fragment.Contains("access_token=") || fragment.Contains("error="))
        {
            CallbackType = Read(fragment, "type") ?? (fragment.Contains("access_token=") ? "signup" : null);
            try
            {
                await db.Auth.GetSessionFromUrl(uri);
            }
            catch (Exception ex)
            {
                CallbackType = null;
                CallbackError = ex.Message;
            }
        }

        await LoadProfileAsync();
        IsReady = true;
        Changed?.Invoke();
    }

    /// Call after logging in or signing up.
    public async Task RefreshAsync()
    {
        await LoadProfileAsync();
        Changed?.Invoke();
    }

    public void Clear()
    {
        FullName = "";
        AccountType = "";
        IsAdmin = false;
        CallbackType = null;
        CallbackError = null;
        Changed?.Invoke();
    }

    public void ClearCallback()
    {
        CallbackType = null;
        CallbackError = null;
    }

    private async Task LoadProfileAsync()
    {
        FullName = "";
        AccountType = "";
        IsAdmin = false;
        var id = UserId;
        if (id is null) return;

        try
        {
            var profile = await db.From<ProfileRow>().Where(p => p.Id == id).Single();
            FullName = profile?.FullName ?? "";
            AccountType = profile?.AccountType ?? "";
            IsAdmin = AccountType == "admin";
        }
        catch
        {
            // Fall back to the email below.
        }

        if (string.IsNullOrWhiteSpace(FullName))
        {
            var email = Email ?? "";
            FullName = email.Contains('@') ? email[..email.IndexOf('@')] : "You";
        }
    }

    private static string? Read(string fragment, string name)
    {
        foreach (var pair in fragment.Split('&'))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[0] == name) return Uri.UnescapeDataString(parts[1]);
        }
        return null;
    }
}
