using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The kinds of people who use the bank. Customers, employees, and admins all live in
    // ONE table (AppUser), so this column tells them apart. (Identity roles are used
    // for login permissions; this column is the business data on the ERD.)
    public enum UserType
    {
        Customer,
        Employee,
        Admin
    }

    // AppUser IS our single "User" entity from the ERD.
    // IdentityUser already gives us: Id (primary key), Email, UserName, PhoneNumber, and the
    // password hash. So we do NOT re-create those here and we do NOT add a DbSet<AppUser>.
    public class AppUser : IdentityUser
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        // The question mark means this is optional (some people in the seed data have no middle initial)
        [StringLength(1)]
        [Display(Name = "Middle Initial")]
        public string? MiddleInitial { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public string Street { get; set; } = string.Empty;

        [Required]
        public string City { get; set; } = string.Empty;

        [Required]
        public string State { get; set; } = string.Empty;

        // Stored as text (not a number) so leading zeros are never lost
        [Required]
        [Display(Name = "Zip Code")]
        public string ZipCode { get; set; } = string.Empty;

        // Optional: the supplied employee data has no birthdays, only customers do
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:d}")]
        public DateTime? Birthday { get; set; }

        public UserType UserType { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // ---- Navigation properties: these are lists of related rows, NOT columns ----

        // Accounts this user OWNS (one user -> many accounts)
        public ICollection<Account> Accounts { get; set; } = new List<Account>();

        // Accounts this user (an employee/admin) APPROVED. Separate from Accounts because the
        // same two classes (AppUser and Account) are linked in two different ways.
        public ICollection<Account> ApprovedAccounts { get; set; } = new List<Account>();

        // Disputes this user filed, and disputes this user (an admin) resolved
        public ICollection<Dispute> SubmittedDisputes { get; set; } = new List<Dispute>();
        public ICollection<Dispute> ResolvedDisputes { get; set; } = new List<Dispute>();
    }
}
