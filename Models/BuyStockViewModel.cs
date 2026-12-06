using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The "Buy Stock" form. It shows the stock and its current price, and collects three things:
    // which account pays, how many shares, and the date.
    public class BuyStockViewModel
    {
        // Which stock is being bought (hidden field)
        public int StockID { get; set; }

        // ---------- Display-only details. The controller fills these in; the customer cannot change them. ----------
        public string? TickerSymbol { get; set; }
        public string? StockName { get; set; }
        public string? TypeName { get; set; }

        // The current price that was retrieved and SHOWN to the customer. This is the price the purchase uses.
        public decimal Price { get; set; }

        // The flat fee for buying this stock ($10), charged once per purchase (not per share)
        public decimal PurchaseFee { get; set; }

        // ---------- What the customer fills in ----------

        [Required(ErrorMessage = "Please choose the account to pay with.")]
        [Display(Name = "Pay With")]
        public int? FundingAccountID { get; set; }

        // Whole shares only (int has no decimals), and at least 1
        [Required(ErrorMessage = "Please enter the number of shares.")]
        [Range(1, 100000, ErrorMessage = "Enter a whole number of shares between 1 and 100,000.")]
        [Display(Name = "Number of Shares")]
        public int? Shares { get; set; }

        // Any date is allowed (the instructor confirmed on Slack). It is only recorded; it does not
        // change the price used or schedule anything.
        [Required(ErrorMessage = "Please enter a date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime? TransactionDate { get; set; }
    }
}
