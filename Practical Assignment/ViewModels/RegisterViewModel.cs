using System.ComponentModel.DataAnnotations;

namespace Practical_Assignment.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [StringLength(100, ErrorMessage = "Full Name cannot exceed 100 characters.")]
        [Display(Name = "Full Name")]
  public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Credit Card No is required.")]
        [RegularExpression(@"^\d{13,19}$", ErrorMessage = "Credit Card No must be 13-19 digits.")]
    [Display(Name = "Credit Card No")]
        public string CreditCardNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Gender is required.")]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile No is required.")]
        [RegularExpression(@"^[689]\d{7}$", ErrorMessage = "Mobile No must be a valid Singapore number (8 digits starting with 6, 8 or 9).")]
     [Display(Name = "Mobile No")]
        public string MobileNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Delivery Address is required.")]
    [StringLength(500, ErrorMessage = "Delivery Address cannot exceed 500 characters.")]
        [Display(Name = "Delivery Address")]
        public string DeliveryAddress { get; set; } = string.Empty;

     [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(256)]
        [Display(Name = "Email Address")]
  public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(128, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{12,}$",
            ErrorMessage = "Password must contain at least one lowercase, one uppercase, one digit, and one special character.")]
        [DataType(DataType.Password)]
      [Display(Name = "Password")]
   public string Password { get; set; } = string.Empty;

  [Required(ErrorMessage = "Confirm Password is required.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Photo is required.")]
        [Display(Name = "Photo (.JPG only)")]
   public IFormFile? Photo { get; set; }

        [StringLength(2000, ErrorMessage = "About Me cannot exceed 2000 characters.")]
        [Display(Name = "About Me")]
 public string? AboutMe { get; set; }

        public string? RecaptchaToken { get; set; }
    }
}
