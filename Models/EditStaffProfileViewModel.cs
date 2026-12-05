using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // What an employee may change about THEIR OWN profile.
    // The project says employees can modify only their address and phone number (plus their
    // password, which has its own page). Name, email, and birthday are not on this form.
    public class EditStaffProfileViewModel
    {
        [Required(ErrorMessage = "Please enter a street address.")]
        public string? Street { get; set; }

        [Required(ErrorMessage = "Please enter a city.")]
        public string? City { get; set; }

        [Required(ErrorMessage = "Please enter a state.")]
        public string? State { get; set; }

        [Required(ErrorMessage = "Please enter a zip code.")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "The zip code must be 5 digits.")]
        [Display(Name = "Zip Code")]
        public string? ZipCode { get; set; }

        [Required(ErrorMessage = "Please enter a phone number.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }
    }
}
