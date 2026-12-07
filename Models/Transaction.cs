using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // "Withdraw" matches the spelling used in the supplied seed data
    public enum TransactionType
    {
        Deposit,
        Withdraw,
        Transfer,
        Fee,
        Bonus
    }

    // Tracks whether a transaction has been approved. A large deposit ($5,000 or more) starts as
    // Pending until an admin approves it. Everything in the supplied seed data is already Approved.
    public enum TransactionStatus
    {
        Pending,
        Approved,
        Rejected,

        // The transaction was undone, but its original record is kept.
        Reversed
    }

    public class Transaction
    {
        // Also serves as the transaction number shown to users
        public int TransactionID { get; set; }

        public TransactionType TransactionType { get; set; }

        // Every transaction must have a date
        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:d}")]
        [Display(Name = "Date")]
        public DateTime TransactionDate { get; set; }

        // Stored exactly as supplied. The supplied data mixes signs (for example withdrawal #6 is +352
        // but withdrawal #13 is -1450.30), so when we calculate balances later we decide by TYPE:
        // a Withdraw or Fee ALWAYS reduces the balance by the amount's size (use Math.Abs), a Deposit
        // or Bonus adds it, and a Transfer uses its sign (negative = money out, positive = money in).
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal Amount { get; set; }

        [Display(Name = "Status")]
        public TransactionStatus Status { get; set; }

        public string? Description { get; set; }

        public string? Comments { get; set; }

        // The two transactions that make up one transfer share the same TransferID.
        // It is just a matching number (not a table); it is empty for non-transfers.
        [Display(Name = "Transfer ID")]
        public int? TransferID { get; set; }

        // ---- Foreign keys and navigation properties ----

        // The account this transaction belongs to
        public int AccountID { get; set; }
        public Account Account { get; set; } = null!;

        // Disputes filed against this transaction (a transaction can be disputed more than once)
        public ICollection<Dispute> Disputes { get; set; } = new List<Dispute>();

        // If this transaction paid for a stock purchase, this points to that purchase (one-to-one, optional)
        public StockPurchase? StockPurchase { get; set; }

        // If this transaction is the cash deposit from a stock sale, these show which purchases it came from
        public ICollection<SaleAllocation> SaleAllocations { get; set; } = new List<SaleAllocation>();
    }
}
