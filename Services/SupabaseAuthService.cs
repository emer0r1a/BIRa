using BIRa.Models;
using Microsoft.AspNetCore.Components;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;

namespace BIRa.Services;

/// Log in, sign up and password reset through Supabase Auth.
public class SupabaseAuthService : IAuthService
{
    private readonly Supabase.Client db;
    private readonly AuthState state;
    private readonly NavigationManager nav;
    private readonly LocalStorageSessionHandler sessionHandler;

    public SupabaseAuthService(Supabase.Client db, AuthState state, NavigationManager nav, LocalStorageSessionHandler sessionHandler)
    {
        this.db = db;
        this.state = state;
        this.nav = nav;
        this.sessionHandler = sessionHandler;
    }

    public async Task<AuthResult> LoginAsync(LoginModel model)
    {
        try
        {
            sessionHandler.Remember = model.RememberMe;

            var session = await db.Auth.SignIn(model.Email.Trim(), model.Password);
            if (session?.User is null) return new AuthResult(false, "We couldn’t log you in. Check your details and try again.");

            await state.RefreshAsync();
            return new AuthResult(true, SignedIn: true);
        }
        catch (GotrueException ex)
        {
            return new AuthResult(false, Explain(ex));
        }
        catch (Exception)
        {
            return new AuthResult(false, "We couldn’t reach the server. Check your connection and try again.");
        }
    }

    public async Task<AuthResult> RegisterAsync(RegisterModel model)
    {
        try
        {
            var options = new SignUpOptions
            {
                // The database trigger copies these into the profile.
                Data = new Dictionary<string, object>
                {
                    ["full_name"] = model.FullName.Trim(),
                    ["account_type"] = model.AccountType,
                },
                RedirectTo = nav.BaseUri,
            };

            var session = await db.Auth.SignUp(model.Email.Trim(), model.Password, options);

            // With email confirmation on, there is no session yet. With it off, they're already logged in.
            if (session?.User is not null && db.Auth.CurrentUser is not null)
            {
                await state.RefreshAsync();
                return new AuthResult(true, SignedIn: true);
            }

            return new AuthResult(true);
        }
        catch (GotrueException ex)
        {
            return new AuthResult(false, Explain(ex));
        }
        catch (Exception)
        {
            return new AuthResult(false, "We couldn’t reach the server. Check your connection and try again.");
        }
    }

    public async Task<AuthResult> SendPasswordResetAsync(ForgotPasswordModel model)
    {
        try
        {
            var options = new ResetPasswordForEmailOptions(model.Email.Trim())
            {
                RedirectTo = nav.BaseUri + "reset-password",
            };
            await db.Auth.ResetPasswordForEmail(options);

            // Same answer whether or not the email has an account.
            return new AuthResult(true);
        }
        catch (GotrueException ex) when (ex.Reason == FailureHint.Reason.UserTooManyRequests)
        {
            return new AuthResult(false, "Too many requests. Please wait a minute and try again.");
        }
        catch (Exception)
        {
            return new AuthResult(false, "We couldn’t send the link. Please try again.");
        }
    }

    public async Task<AuthResult> UpdatePasswordAsync(string newPassword)
    {
        try
        {
            await db.Auth.Update(new UserAttributes { Password = newPassword });
            state.ClearCallback();
            return new AuthResult(true, SignedIn: true);
        }
        catch (GotrueException ex)
        {
            return new AuthResult(false, Explain(ex));
        }
        catch (Exception)
        {
            return new AuthResult(false, "We couldn’t update your password. Please try again.");
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            await db.Auth.SignOut(Constants.SignOutScope.Local);
        }
        catch
        {
            // Even if the server can't be reached, the session is cleared on this device.
        }

        state.Clear();
    }

    public async Task<AuthResult> UpdateProfileAsync(string fullName, string accountType)
    {
        var userId = db.Auth.CurrentUser?.Id;
        if (userId is null) return new AuthResult(false, "You're not signed in.");

        try
        {
            await db.From<ProfileRow>()
                .Where(p => p.Id == userId)
                .Set(p => p.FullName, fullName.Trim())
                .Set(p => p.AccountType, accountType)
                .Update();

            await state.RefreshAsync();
            return new AuthResult(true);
        }
        catch
        {
            return new AuthResult(false, "We couldn't save your profile. Please try again.");
        }
    }

    public async Task<AuthResult> DeleteAccountAsync()
    {
        // Account deletion requires the service-role key (never safe in WASM).
        // We call an Edge Function that runs server-side with the service-role key.
        // The function verifies the JWT before deleting.
        try
        {
            var response = await db.Functions.Invoke("delete-account");
            await SignOutAsync();
            return new AuthResult(true);
        }
        catch
        {
            return new AuthResult(false, "We couldn't delete your account. Please contact support.");
        }
    }

    private static string Explain(GotrueException ex) => ex.Reason switch
    {
        FailureHint.Reason.UserBadLogin => "That email and password don’t match. Check them and try again.",
        FailureHint.Reason.UserBadPassword => "That password isn’t strong enough. Use at least 8 characters with a letter and a number.",
        FailureHint.Reason.UserEmailNotConfirmed => "Please confirm your email first. Check your inbox for the link.",
        FailureHint.Reason.UserAlreadyRegistered => "An account with that email already exists. Try logging in instead.",
        FailureHint.Reason.UserBadEmailAddress => "That doesn’t look like a valid email address.",
        FailureHint.Reason.UserTooManyRequests => "Too many attempts. Please wait a minute and try again.",
        FailureHint.Reason.Offline or FailureHint.Reason.NetworkError => "We couldn’t reach the server. Check your connection and try again.",
        _ => "Something went wrong. Please try again.",
    };
}
