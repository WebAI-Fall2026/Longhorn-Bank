using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // Makes the database refuse two stocks with the same ticker symbol
    [Index(nameof(TickerSymbol), IsUnique = true)]
    public class Stock
    {
        public int StockID { get; set; }

        [Required]
        [Display(Name = "Ticker Symbol")]
        public string TickerSymbol { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Stock Name")]
        public string StockName { get; set; } = string.Empty;

        // Optional (?): the supplied data has no prices. A price will come from a web
        // service later; until then it stays empty (we do not invent prices).
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Current Price")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal? CurrentPrice { get; set; }

        // The flat fee charged when a customer buys or sells this stock
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Purchase Fee")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal PurchaseFee { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Sale Fee")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal SaleFee { get; set; }

        // ---- Foreign keys and navigation properties ----

        // Each stock has exactly one type (required)
        public int StockTypeID { get; set; }
        public StockType StockType { get; set; } = null!;

        // Every purchase of this stock
        public ICollection<StockPurchase> StockPurchases { get; set; } = new List<StockPurchase>();
    }
}
