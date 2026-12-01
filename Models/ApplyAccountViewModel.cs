using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Stores information entered on the account application form
    public class ApplyAccountViewModel
    {
        // Customer selects the type of bank account
        [Required]
        [Display(Name = "Account Type")]
        public AccountType? AccountType { get; set; }

        // Customer enters the starting deposit amount
        [Required]
        [Range(typeof(decimal), "0", "9999999999999999.99",
            ErrorMessage = "Please enter a valid deposit amount.")]
        [Display(Name = "Initial Deposit")]
        public decimal? InitialDeposit { get; set; }
    }
}