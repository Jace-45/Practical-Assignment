using System.ComponentModel.DataAnnotations;

namespace Practical_Assignment.ViewModels
{
    public class ForgotPasswordViewModel
    {
      [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
  [Display(Name = "Email Address")]
public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
  [Required]
  public string Token { get; set; } = string.Empty;

  [Required]
   public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "New password is required.")]
   [StringLength(128, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{12,}$",
      ErrorMessage = "Password must contain at least one lowercase, one uppercase, one digit, and one special character.")]
        [DataType(DataType.Password)]
   [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

  [Required(ErrorMessage = "Confirm new password is required.")]
   [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm New Password")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    public class Verify2FAViewModel
 {
[Required(ErrorMessage = "Verification code is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Code must be 6 digits.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Code must be 6 digits.")]
      [Display(Name = "Verification Code")]
        public string Code { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
    }
}
