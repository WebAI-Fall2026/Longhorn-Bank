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

        // A stock purchase is "reversed" when the transaction that paid for it was reversed by an accepted
        // dispute (Transaction.Status = Reversed). The purchase row itself is kept as history, but those
        // shares are no longer owned. Use this on every query that works out what a customer holds.
        // It follows the exact link StockPurchase.FundingTransactionID, never ticker/price/date matching.
        public static IQueryable<StockPurchase> WhereFundingNotReversed(this IQueryable<StockPurchase> purchases)
        {
            return purchases.Where(p => p.FundingTransaction.Status != TransactionStatus.Reversed);
        }
    }
}