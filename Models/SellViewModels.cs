using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // One row of the "Sell Stocks" table: ONE stock, with all the shares of it the customer still owns
    public class SellRowViewModel
    {
        public int StockID { get; set; }
        public string StockName { get; set; } = string.Empty;
        public string TickerSymbol { get; set; } = string.Empty;

        // The average price paid per share, for the shares still owned (weighted by shares)
        public decimal AveragePurchasePrice { get; set; }

        // null = the live price could not be retrieved
        public decimal? CurrentPrice { get; set; }

        public decimal SaleFee { get; set; }
        public int SharesHeld { get; set; }
    }

    public class SellListViewModel
    {
        public List<SellRowViewModel> Rows { get; set; } = new List<SellRowViewModel>();

        // If not null, the customer cannot sell right now and this explains why
        public string? BlockReason { get; set; }

        public bool PricesUnavailable { get; set; }
    }

    // One purchase (lot) of a stock, shown on the details page
    public class SellLotRow
    {
        public DateTime PurchaseDate { get; set; }
        public decimal PurchasePrice { get; set; }
        public int SharesHeld { get; set; }
        public decimal? CurrentPrice { get; set; }

        // How much the price moved since this purchase (null if there is no live price)
        public decimal? ChangePerShare { get; set; }
        public decimal? TotalChange { get; set; }
    }

    public class SellDetailsViewModel
    {
        public string StockName { get; set; } = string.Empty;
        public string TickerSymbol { get; set; } = string.Empty;
        public int StockID { get; set; }
        public decimal? CurrentPrice { get; set; }
        public List<SellLotRow> Lots { get; set; } = new List<SellLotRow>();
    }

    // Used for BOTH the sell form and the summary (confirmation) screen
    public class SellStockViewModel
    {
        public int StockID { get; set; }

        // ----- The two things the customer enters -----
        [Required(ErrorMessage = "Please enter the number of shares to sell.")]
        [Range(1, 1000000, ErrorMessage = "Enter a whole number of shares of at least 1.")]
        [Display(Name = "Number of Shares to Sell")]
        public int? Shares { get; set; }

        [Required(ErrorMessage = "Please enter a sale date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Sale Date")]
        public DateTime? SaleDate { get; set; }

        // ----- Display-only: filled in by the controller every time -----
        public string? StockName { get; set; }
        public string? TickerSymbol { get; set; }
        public decimal Price { get; set; }
        public int SharesHeld { get; set; }
        public decimal SaleFee { get; set; }

        // ----- Summary screen numbers (worked out by the controller) -----
        public decimal Proceeds { get; set; }
        public decimal NetCash { get; set; }
        public int SharesRemaining { get; set; }
        public decimal GainLoss { get; set; }
        public decimal NetProfit { get; set; }

        // The cost of the shares being sold, taken from the OLDEST purchases first (FIFO)
        public decimal FifoCost { get; set; }

        // Which purchases the shares come from (shown on the summary screen)
        public List<SellAllocationRow> Allocations { get; set; } = new List<SellAllocationRow>();
    }

    // One purchase that part of a sale is taken from
    public class SellAllocationRow
    {
        public DateTime PurchaseDate { get; set; }
        public decimal PurchasePrice { get; set; }
        public int Shares { get; set; }
    }
}
