namespace LonghornBank.Services
{
    // The "contract" for getting live stock prices. Controllers depend on THIS interface, not on
    // Yahoo directly, so the price source could be swapped without touching any controller.
    // (This is the same pattern as IGeminiService from the AI homework.)
    public interface IStockPriceService
    {
        // The current price of one stock, or null if the price could not be retrieved.
        // We return null (never 0 and never an old price) so callers cannot accidentally use a made-up price.
        Task<decimal?> GetPriceAsync(string tickerSymbol);

        // The current prices of several stocks at once. A ticker whose price could not be
        // retrieved has a null value in the result.
        Task<Dictionary<string, decimal?>> GetPricesAsync(IEnumerable<string> tickerSymbols);
    }
}
