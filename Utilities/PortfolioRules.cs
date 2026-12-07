using LonghornBank.Models;

namespace LonghornBank.Utilities
{
    public static class PortfolioRules
    {
        public static bool IsBalanced(IEnumerable<Stock> stocks)
        {
            // Multiple purchases of the same stock count as one holding.
            List<Stock> holdings = stocks
                .DistinctBy(stock => stock.StockID)
                .ToList();

            // A balanced portfolio needs two different ordinary stocks,
            // at least one index fund, and at least one mutual fund.
            return holdings.Count(stock => stock.StockType.TypeName == "Ordinary") >= 2
                && holdings.Any(stock => stock.StockType.TypeName == "Index Fund")
                && holdings.Any(stock => stock.StockType.TypeName == "Mutual Fund");
        }
    }
}