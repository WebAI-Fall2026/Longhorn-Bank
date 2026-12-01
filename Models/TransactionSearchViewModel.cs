
using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // Stores the customer's transaction search criteria
    public class TransactionSearchViewModel
    {
        // Optional account filter
        public int? AccountID { get; set; }

        // Search by transaction description
        [Display(Name = "Description")]
        public string? Description { get; set; }

        // Search by transaction type
        [Display(Name = "Transaction Type")]
        public TransactionType? TransactionType { get; set; }

        // Search by transaction number
        [Display(Name = "Transaction Number")]
        public string? TransactionNumber { get; set; }

        // Minimum transaction amount
        [Display(Name = "Minimum Amount")]
        public decimal? MinAmount { get; set; }

        // Maximum transaction amount
        [Display(Name = "Maximum Amount")]
        public decimal? MaxAmount { get; set; }

        // Beginning of the date range
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        // End of the date range
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        // Determines how the results are sorted
        [Display(Name = "Sort By")]
        public string SortBy { get; set; } = "DateDesc";

        // Stores the matching transactions
        public List<Transaction> Transactions { get; set; }
            = new List<Transaction>();

        // Total number of transactions before filtering
        public int TotalCount { get; set; }

        // Number of transactions after filtering
        public int ResultCount { get; set; }
    }
}
