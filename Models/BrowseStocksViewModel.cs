namespace LonghornBank.Models
{
    // One row of the "Buy Stocks" list: a stock and its live price
    public class StockPriceRow
    {
        public int StockID { get; set; }
        public string TickerSymbol { get; set; } = string.Empty;
        public string StockName { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;

        // null means the live price could not be retrieved
        public decimal? Price { get; set; }

        public decimal PurchaseFee { get; set; }
    }

    // Everything the "Buy Stocks" list page needs
    public class BrowseStocksViewModel
    {
        public List<StockPriceRow> Rows { get; set; } = new List<StockPriceRow>();

        // If not null, the customer cannot buy right now (no investment account, not approved yet, ...)
        // and this is the explanation shown at the top of the page
        public string? BlockReason { get; set; }

        // True when no price at all could be retrieved (the price service is down)
        public bool AllPricesUnavailable { get; set; }
    }
}
