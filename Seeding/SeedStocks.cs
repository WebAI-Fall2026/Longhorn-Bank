using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedStocks
    {
        // The flat fees from the project description. The supplied data does not list fees,
        // so every stock uses these same two amounts.
        private const decimal PURCHASE_FEE = 10m;
        private const decimal SALE_FEE = 15m;

        // Seeds the 21 stocks. Run "Seed Stock Types" first: each stock needs its type to exist.
        public static void SeedAllStocks(AppDbContext context)
        {
            // each line is ONE row of the Stocks sheet: ticker symbol, name, stock type
            AddStock(context, "GOOG", "Alphabet Inc.", "Ordinary");
            AddStock(context, "AAPL", "Apple Inc.", "Ordinary");
            AddStock(context, "AMZN", "Amazon.com Inc.", "Ordinary");
            AddStock(context, "LUV", "Southwest Airlines", "Ordinary");
            AddStock(context, "TXN", "Texas Instruments", "Ordinary");
            AddStock(context, "HSY", "The Hershey Company", "Ordinary");
            AddStock(context, "V", "Visa Inc.", "Ordinary");
            AddStock(context, "NKE", "Nike", "Ordinary");
            AddStock(context, "VWO", "Vanguard Emerging Markets ETF", "ETF");
            AddStock(context, "CORN", "Corn", "Futures");
            AddStock(context, "FXAIX", "Fidelity 500 Index Fund", "Mutual Fund");
            AddStock(context, "F", "Ford Motor Company", "Ordinary");
            AddStock(context, "BAC", "Bank of America Corporation", "Ordinary");
            AddStock(context, "VNQ", "Vanguard REIT ETF", "ETF");
            AddStock(context, "NSDQ", "Nasdaq Index Fund", "Index Fund");
            AddStock(context, "KMX", "CarMax, Inc.", "Ordinary");
            AddStock(context, "DIA", "Dow Jones Industrial Average Index Fund", "Index Fund");
            AddStock(context, "SPY", "S&P 500 Index Fund", "Index Fund");
            AddStock(context, "BEN", "Franklin Resources, Inc.", "Ordinary");
            // FELC replaces FLCEX (the supplied ticker no longer returns a price). The instructor asked for the ticker
            // only to change; the name and the Mutual Fund type stay as supplied.
            AddStock(context, "FELC", "Fidelity Large Cap Core Enhanced Index Fund", "Mutual Fund");
            AddStock(context, "GME", "Gamestop Corp.", "Ordinary");

            context.SaveChanges();
        }

        private static void AddStock(AppDbContext context, string ticker, string name, string typeName)
        {
            // skip this stock if its ticker symbol is already in the database (prevents duplicates)
            if (context.Stocks.Any(s => s.TickerSymbol == ticker))
            {
                return;
            }

            // look up the stock type by name to get its ID
            StockType? stockType = context.StockTypes.FirstOrDefault(t => t.TypeName == typeName);
            if (stockType == null)
            {
                throw new Exception("The stock type '" + typeName + "' was not found. Seed Stock Types first.");
            }

            context.Stocks.Add(new Stock()
            {
                TickerSymbol = ticker,
                StockName = name,
                StockTypeID = stockType.StockTypeID,
                PurchaseFee = PURCHASE_FEE,
                SaleFee = SALE_FEE
                // CurrentPrice is left empty: the supplied data has no prices
            });
        }
    }
}
