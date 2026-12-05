using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The form an admin fills in to add a new stock or fund.
    // The project requires exactly three things: a ticker symbol, a type, and a name.
    // (The fees are set by the system, and the price comes from a live service later.)
    public class CreateStockViewModel
    {
        // Letters, numbers, periods, and hyphens only (real tickers look like AAPL or BRK.B)
        [Required(ErrorMessage = "Please enter a ticker symbol.")]
        [StringLength(10, ErrorMessage = "A ticker symbol can be at most 10 characters.")]
        [RegularExpression(@"^[A-Za-z0-9.\-]+$",
            ErrorMessage = "A ticker symbol can only contain letters, numbers, periods, and hyphens.")]
        [Display(Name = "Ticker Symbol")]
        public string? TickerSymbol { get; set; }

        [Required(ErrorMessage = "Please enter the name of the stock.")]
        [StringLength(100, ErrorMessage = "The stock name can be at most 100 characters.")]
        [Display(Name = "Stock Name")]
        public string? StockName { get; set; }

        // int? (nullable) so that "nothing chosen yet" is caught by [Required]
        [Required(ErrorMessage = "Please choose a stock type.")]
        [Display(Name = "Stock Type")]
        public int? StockTypeID { get; set; }
    }
}
