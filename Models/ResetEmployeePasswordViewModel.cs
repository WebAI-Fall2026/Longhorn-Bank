using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The form an admin uses to set a NEW password for an employee.
    // The old password is not needed (the project lets admins change employee passwords without it).
    public class ResetEmployeePasswordViewModel
    {
        [Required]
        public string EmployeeID { get; set; } = string.Empty;

        // Shown so the admin can see whose password they are changing
        public string? EmployeeName { get; set; }

        [Required(ErrorMessage = "Please enter a new password.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "The password must be at least 6 characters long.")]
        [Display(Name = "New Password")]
        public string? NewPassword { get; set; }

        [Required(ErrorMessage = "Please enter the new password a second time.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "The two passwords do not match.")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmPassword { get; set; }
    }
}
