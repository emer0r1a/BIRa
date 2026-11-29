using System.ComponentModel.DataAnnotations;

namespace BIRa.Models;

/// Fields on the choose-a-new-password form. Same password rules as sign up.
public class ResetPasswordModel
{
    [Required(ErrorMessage = "Create a password.")]
    [MinLength(8, ErrorMessage = "Use at least 8 characters.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Include at least one letter and one number.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Re-enter your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
    public string ConfirmPassword { get; set; } = "";
}
