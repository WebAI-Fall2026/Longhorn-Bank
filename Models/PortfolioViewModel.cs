namespace LonghornBank.Models
{
    // One row in the stock portion of the portfolio: ONE purchase (lot) of a stock.
    // The project says repeat purchases of the same stock are listed separately.
    public class HoldingRow
    {
        public int StockPurchaseID { get; set; }
        public string StockName { get; set; } = string.Empty;
        public string TickerSymbol { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public decimal PurchasePrice { get; set; }

        // Shares from this purchase that are still owned (bought minus any sold)
        public int SharesHeld { get; set; }

        // null = the live price could not be retrieved; the value and gain then show as unavailable
        public decimal? CurrentPrice { get; set; }
        public decimal? CurrentValue { get; set; }
        public decimal? GainLoss { get; set; }
    }

    // Everything the portfolio detail page needs.
    // None of these totals are stored in the database; they are worked out each time the page loads.
    public class PortfolioViewModel
    {
        // If not null, there is no usable portfolio to show and this explains why
        public string? Message { get; set; }

        public Account? Account { get; set; }

        // ----- Stock portion -----
        public List<HoldingRow> Holdings { get; set; } = new List<HoldingRow>();

        // null when any needed live price is unavailable
        public decimal? StockValue { get; set; }

        // ----- Cash-value portion (gains, fees, bonuses, and available cash) -----
        public decimal CashValue { get; set; }
        public List<Transaction> RecentCashTransactions { get; set; } = new List<Transaction>();

        // ----- Totals -----
        // Stock value + cash value; null when the stock value is unavailable
        public decimal? TotalValue { get; set; }

        // Fees paid: the purchase fee for each purchase plus sale fees from the cash-value
        public decimal TotalFees { get; set; }

        // Balanced = at least 2 different ordinary stocks, 1 index fund, and 1 mutual fund currently held
        public bool IsBalanced { get; set; }

        // True when at least one live price could not be retrieved
        public bool PricesUnavailable { get; set; }
    }
}
