using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // Records how many shares from ONE purchase were sold in ONE sale.
    // This preserves sale history without a separate Sale table: the sale itself is the
    // cash-deposit Transaction, and each row here says which purchase the shares came from.
    // The supplied data has no sales, so this table starts empty.
    public class SaleAllocation
    {
        public int SaleAllocationID { get; set; }

        [Required]
        [Display(Name = "Shares Sold")]
        public int SharesSold { get; set; }

        // Price per share when sold
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Sale Price")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal SalePrice { get; set; }

        // ---- Foreign keys and navigation properties ----

        // The purchase the shares came from
        public int StockPurchaseID { get; set; }
        public StockPurchase StockPurchase { get; set; } = null!;

        // The cash transaction that recorded the sale proceeds
        [Display(Name = "Sale Transaction")]
        public int SaleTransactionID { get; set; }
        public Transaction SaleTransaction { get; set; } = null!;
    }
}
