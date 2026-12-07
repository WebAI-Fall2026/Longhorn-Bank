using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedStockPurchases
    {
        // Seeds the 8 stock purchases. Run Accounts, Stocks, and Transactions first.
        public static void SeedAllStockPurchases(AppDbContext context)
        {
            // each call below is ONE row of the StockTrans sheet: the investment account that holds
            // the shares, ticker, the sheet ID of the transaction that paid for it, purchase date,
            // price per share, quantity.
            // The funding transaction (and now its fee) are named directly (not guessed from dates or amounts), so two
            // identical purchases can never be mixed up.
            // AAPL bought by cbaker@freezing.co.uk, funded by sheet transaction 13 (paid from account 2290000021)
            AddPurchase(context, 2290000024, "AAPL", 13, 14, new DateTime(2026, 4, 1), 145.03m, 10);
            // GME bought by cbaker@freezing.co.uk, funded by sheet transaction 15 (paid from account 2290000024)
            AddPurchase(context, 2290000024, "GME", 15, 16, new DateTime(2026, 4, 3), 321.36m, 5);
            // FELC (was FLCEX) bought by cbaker@freezing.co.uk, funded by sheet transaction 17 (paid from account 2290000024)
            AddPurchase(context, 2290000024, "FELC", 17, 18, new DateTime(2026, 4, 28), 18.1m, 2);
            // AAPL bought by mb@aool.com, funded by sheet transaction 19 (paid from account 2290000009)
            AddPurchase(context, 2290000009, "AAPL", 19, 20, new DateTime(2026, 3, 5), 100m, 2);
            // GOOG bought by mb@aool.com, funded by sheet transaction 21 (paid from account 2290000009)
            AddPurchase(context, 2290000009, "GOOG", 21, 22, new DateTime(2026, 3, 6), 80m, 2);
            // SPY bought by mb@aool.com, funded by sheet transaction 23 (paid from account 2290000009)
            AddPurchase(context, 2290000009, "SPY", 23, 24, new DateTime(2026, 3, 7), 300m, 1);
            // FELC (was FLCEX) bought by mb@aool.com, funded by sheet transaction 25 (paid from account 2290000009)
            AddPurchase(context, 2290000009, "FELC", 25, 26, new DateTime(2026, 3, 8), 15m, 1);
            // AAPL bought by mb@aool.com, funded by sheet transaction 27 (paid from account 2290000009)
            AddPurchase(context, 2290000009, "AAPL", 27, 28, new DateTime(2026, 3, 8), 150m, 1);

            context.SaveChanges();
        }

        private static void AddPurchase(AppDbContext context, long investmentAccountNumber, string ticker,
            int fundingSheetID, int feeSheetID, DateTime date, decimal price, int quantity)
        {
            // the investment account that holds the shares
            Account? account = context.Accounts.FirstOrDefault(a => a.AccountNumber == investmentAccountNumber);
            if (account == null)
            {
                throw new Exception("Account " + investmentAccountNumber + " was not found. Seed Accounts first.");
            }

            // the stock that was bought
            Stock? stock = context.Stocks.FirstOrDefault(s => s.TickerSymbol == ticker);
            if (stock == null)
            {
                throw new Exception("The stock " + ticker + " was not found. Seed Stocks first.");
            }

            // the exact cash transaction that paid for this purchase
            Transaction funding = SeedTransactions.FindBySheetID(context, fundingSheetID);

            // the separate Fee transaction for this purchase. In the supplied data each purchase's
            // withdrawal is immediately followed by its "Fee: [ticker]" row (the next sheet ID).
            Transaction fee = SeedTransactions.FindBySheetID(context, feeSheetID);

            // skip this purchase if that transaction already funded one (prevents duplicates)
            if (context.StockPurchases.Any(p => p.FundingTransactionID == funding.TransactionID))
            {
                return;
            }

            context.StockPurchases.Add(new StockPurchase()
            {
                AccountID = account.AccountID,
                StockID = stock.StockID,
                FundingTransactionID = funding.TransactionID,
                FeeTransactionID = fee.TransactionID,
                PurchaseDate = date,
                PurchasePrice = price,
                Quantity = quantity
            });
        }
    }
}
