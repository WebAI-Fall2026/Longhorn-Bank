using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The form an admin fills in to hire (create) a new employee.
    // Employees and admins are stored in the same table as customers (AppUser); the UserType
    // column and the Identity role tell them apart.
    public class CreateEmployeeViewModel
    {
        // The email is also the username the employee logs in with, and it cannot be changed later
        [Required(ErrorMessage = "Please enter an email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email (used to log in)")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Please enter a first name.")]
        [Display(Name = "First Name")]
        public string? FirstName { get; set; }

        [StringLength(1, ErrorMessage = "The middle initial is one letter.")]
        [Display(Name = "Middle Initial (optional)")]
        public string? MiddleInitial { get; set; }

        [Required(ErrorMessage = "Please enter a last name.")]
        [Display(Name = "Last Name")]
        public string? LastName { get; set; }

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

        // Optional: the supplied employee data has no birthdays
        [DataType(DataType.Date)]
        [Display(Name = "Birthday (optional)")]
        public DateTime? Birthday { get; set; }

        // Employee or Admin. The controller refuses "Customer".
        [Display(Name = "Role")]
        public UserType UserType { get; set; } = UserType.Employee;

        [Required(ErrorMessage = "Please enter a password.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "The password must be at least 6 characters long.")]
        public string? Password { get; set; }

        // Typed twice so a typo cannot lock the new employee out
        [Required(ErrorMessage = "Please enter the password a second time.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The two passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string? ConfirmPassword { get; set; }
    }
}
