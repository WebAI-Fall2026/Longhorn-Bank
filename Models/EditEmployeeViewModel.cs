using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The form an admin uses to edit an employee (or another admin).
    // The project says admins can change EVERYTHING except the email, so this inherits all of the
    // profile fields from ProfileViewModel (names, address, phone) and adds the birthday.
    public class EditEmployeeViewModel : ProfileViewModel
    {
        // Hidden field that remembers which employee is being edited
        [Required]
        public string EmployeeID { get; set; } = string.Empty;

        // Shown as read-only text (the email can never be changed)
        public string? Email { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Birthday (optional)")]
        public DateTime? Birthday { get; set; }
    }
}
