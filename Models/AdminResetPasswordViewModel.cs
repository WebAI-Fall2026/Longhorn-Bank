using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Used when an employee or admin sets a NEW password for a customer.
    // Unlike the customer's own "change password" page, this does NOT ask for the old password
    // (the project says staff can change a customer's password without it).
    public class AdminResetPasswordViewModel
    {
        // Which customer's password is being reset (hidden field)
        [Required]
        public string CustomerID { get; set; } = string.Empty;

        // Shown on the page so staff can see whose password they are changing
        public string? CustomerName { get; set; }

        [Required(ErrorMessage = "Please enter a new password.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "The password must be at least 6 characters long.")]
        [Display(Name = "New Password")]
        public string? NewPassword { get; set; }

        // The new password is typed twice so a typo cannot lock the customer out
        [Required(ErrorMessage = "Please enter the new password a second time.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "The two passwords do not match.")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmPassword { get; set; }
    }
}
