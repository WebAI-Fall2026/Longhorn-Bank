using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Collects deposit and withdrawal information
    public class TransactionViewModel
    {
        // Selected bank account
        [Required]
        [Display(Name = "Bank Account")]
        public int? AccountID { get; set; }

        // Deposit or withdrawal amount
        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ErrorMessage = "Amount must be greater than zero.")]
        public decimal? Amount { get; set; }

        // Customer-entered transaction date
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Transaction Date")]
        public DateTime TransactionDate { get; set; }
            = DateTime.Today;

        // Optional transaction description
        public string? Description { get; set; }

        // Automatically adjust IRA contributions
        [Display(Name = "Automatically adjust IRA contribution")]
        public bool AdjustIRAContribution { get; set; }

        // Include the IRA withdrawal fee in the entered amount
        [Display(Name = "Include IRA fee in entered amount")]
        public bool IncludeFee { get; set; }
    }
}