using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Used when an employee or admin edits a customer's profile.
    // It INHERITS everything from ProfileViewModel (first name, middle initial, last name, street,
    // city, state, zip, phone, with the same validation rules the customer sees on their own
    // profile page) and only adds two things: which customer this is, and their email.
    // Birthday and email are NOT editable here, just like on the customer side.
    public class EditCustomerViewModel : ProfileViewModel
    {
        // Hidden field that remembers which customer is being edited.
        // The controller re-loads the customer and re-checks they really are a customer.
        [Required]
        public string CustomerID { get; set; } = string.Empty;

        // Shown on the page as read-only text. Nullable so a missing value is not a validation error.
        public string? Email { get; set; }
    }
}
