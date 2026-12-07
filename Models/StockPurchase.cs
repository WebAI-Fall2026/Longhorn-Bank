using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // One row = one purchase of shares. It sits between Account and Stock because it
    // carries its own data (date, price, quantity). Quantity is the ORIGINAL number
    // bought; we do not store "shares remaining" because that would be a calculated value.
    public class StockPurchase
    {
        public int StockPurchaseID { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:d}")]
        [Display(Name = "Purchase Date")]
        public DateTime PurchaseDate { get; set; }

        // Price per share on the day of the purchase
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Purchase Price")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal PurchasePrice { get; set; }

        [Required]
        public int Quantity { get; set; }

        // ---- Foreign keys and navigation properties ----

        // The INVESTMENT account that holds the shares
        public int AccountID { get; set; }
        public Account Account { get; set; } = null!;

        // Which stock was bought
        public int StockID { get; set; }
        public Stock Stock { get; set; } = null!;

        // The exact cash transaction that paid for this purchase. This can be a different
        // account from the investment account (for example, a checking account).
        // Linking by ID means two identical purchases can never be mixed up.
        [Display(Name = "Funding Transaction")]
        public int FundingTransactionID { get; set; }
        public Transaction FundingTransaction { get; set; } = null!;

        // The separate FEE transaction charged for this purchase. This exact link means a fee can be
        // found (and shown as reversed if it is reversed) without guessing from amounts or dates.
        // It is empty only for purchases created before this link existed.
        [Display(Name = "Fee Transaction")]
        public int? FeeTransactionID { get; set; }
        public Transaction? FeeTransaction { get; set; }

        // Sales that took shares from this purchase (empty for now: no sales in the seed data)
        public ICollection<SaleAllocation> SaleAllocations { get; set; } = new List<SaleAllocation>();
    }
}
