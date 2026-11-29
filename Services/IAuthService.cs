using BIRa.Models;

namespace BIRa.Services;

/// SignedIn is true when the call also left the person logged in
/// (for example sign-up with email confirmation switched off).
public record AuthResult(bool Succeeded, string? Error = null, bool SignedIn = false);

/// What the auth pages need from a backend.
public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginModel model);
    Task<AuthResult> RegisterAsync(RegisterModel model);
    Task<AuthResult> SendPasswordResetAsync(ForgotPasswordModel model);

    /// Sets a new password for the person who opened a reset link.
    Task<AuthResult> UpdatePasswordAsync(string newPassword);

    /// Updates the user's display name and account type in the profiles table.
    Task<AuthResult> UpdateProfileAsync(string fullName, string accountType);

    /// Deletes the signed-in account permanently.
    Task<AuthResult> DeleteAccountAsync();

    Task SignOutAsync();
}
