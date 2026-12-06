using System.Globalization;

namespace LonghornBank.Utilities
{
    // Remembers "the price the customer was SHOWN" for a stock. The project says the displayed price is
    // the price used, so the server keeps it (in TempData, an encrypted cookie the customer cannot edit)
    // instead of trusting a price typed into a hidden form field.
    public static class PriceToken
    {
        // Packs the stock, the price, and the time into one piece of text, e.g. "5|345.87|638000000"
        public static string Make(int stockID, decimal price)
        {
            return stockID + "|" + price.ToString("F2", CultureInfo.InvariantCulture) + "|" + DateTime.UtcNow.Ticks;
        }

        // Reads the text back. Returns false if it is missing, damaged, for a different stock,
        // or more than 30 minutes old.
        public static bool TryRead(string? token, int stockID, out decimal price)
        {
            price = 0;

            if (String.IsNullOrEmpty(token))
            {
                return false;
            }

            string[] parts = token.Split('|');

            if (parts.Length != 3)
            {
                return false;
            }

            if (int.TryParse(parts[0], out int tokenStockID) == false || tokenStockID != stockID)
            {
                return false;
            }

            if (decimal.TryParse(parts[1], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal tokenPrice) == false)
            {
                return false;
            }

            if (long.TryParse(parts[2], out long ticks) == false)
            {
                return false;
            }

            if (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) > TimeSpan.FromMinutes(30))
            {
                return false;
            }

            price = tokenPrice;
            return true;
        }
    }
}
