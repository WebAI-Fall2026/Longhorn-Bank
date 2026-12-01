using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Stores information entered on the transfer form
    public class TransferViewModel
    {
        // Account that money is transferred from
        [Required]
        [Display(Name = "From Account")]
        public int? FromAccountID { get; set; }

        // Account that receives the money
        [Required]
        [Display(Name = "To Account")]
        public int? ToAccountID { get; set; }

        // Amount the customer wants to transfer
        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ErrorMessage = "Amount must be greater than zero.")]
        public decimal? Amount { get; set; }

        // Transaction date defaults to today's date
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Transaction Date")]
        public DateTime TransactionDate { get; set; }
            = DateTime.Today;

        // Allows the customer to automatically reduce
        // an IRA contribution to the remaining limit
        [Display(Name = "Automatically adjust IRA contribution")]
        public bool AdjustIRAContribution { get; set; }

        // Allows the customer to include the $30 IRA
        // withdrawal fee in the entered transfer amount
        [Display(Name = "Include IRA fee in entered amount")]
        public bool IncludeFee { get; set; }
    }
}