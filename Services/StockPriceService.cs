using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace LonghornBank.Services
{
    // Gets live stock prices from Yahoo Finance's public "chart" web address.
    // It needs no API key. The project says prices must come from a live (or close to live)
    // web service, and that if the price cannot be retrieved we must NOT make one up.
    public class StockPriceService : IStockPriceService
    {
        // Asking for /chart/AAPL returns JSON that includes the latest price
        private const string BaseUrl = "https://query1.finance.yahoo.com/v8/finance/chart/";

        // A price is reused for 60 seconds so the stock list page (which needs 21 prices) does not
        // ask Yahoo 21 times on every refresh. 60 seconds is still "close to live".
        private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(60);

        // Give up on Yahoo after 8 seconds so a slow service cannot freeze our page
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;

        // ASP.NET gives us these two objects automatically (dependency injection)
        public StockPriceService(HttpClient http, IMemoryCache cache)
        {
            _http = http;
            _cache = cache;
        }

        public async Task<decimal?> GetPriceAsync(string tickerSymbol)
        {
            if (String.IsNullOrWhiteSpace(tickerSymbol))
            {
                return null;
            }

            string ticker = tickerSymbol.Trim().ToUpper();
            string cacheKey = "stockprice:" + ticker;

            // Use a price we fetched in the last 60 seconds if we have one
            if (_cache.TryGetValue(cacheKey, out decimal cachedPrice))
            {
                return cachedPrice;
            }

            try
            {
                using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);

                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, BaseUrl + Uri.EscapeDataString(ticker));

                // Yahoo rejects requests that do not look like they came from a browser
                request.Headers.UserAgent.ParseAdd("Mozilla/5.0");

                using HttpResponseMessage response = await _http.SendAsync(request, timeout.Token);

                if (response.IsSuccessStatusCode == false)
                {
                    return null;
                }

                string json = await response.Content.ReadAsStringAsync(timeout.Token);

                // Dig the price out of the JSON: chart -> result[0] -> meta -> regularMarketPrice.
                // For an unknown ticker "result" is null, so one of these steps throws and we return null.
                using JsonDocument document = JsonDocument.Parse(json);

                JsonElement meta = document.RootElement
                    .GetProperty("chart")
                    .GetProperty("result")[0]
                    .GetProperty("meta");

                // Round to cents so the price we SHOW is exactly the price we use in calculations
                decimal price = Math.Round(meta.GetProperty("regularMarketPrice").GetDecimal(), 2);

                if (price <= 0)
                {
                    return null;
                }

                _cache.Set(cacheKey, price, CacheTime);
                return price;
            }
            catch (Exception)
            {
                // No internet, Yahoo is down, the ticker does not exist, the reply was not what we
                // expected... all of these mean "no price". The caller shows a friendly message.
                return null;
            }
        }

        public async Task<Dictionary<string, decimal?>> GetPricesAsync(IEnumerable<string> tickerSymbols)
        {
            List<string> tickers = tickerSymbols
                .Where(t => String.IsNullOrWhiteSpace(t) == false)
                .Select(t => t.Trim().ToUpper())
                .Distinct()
                .ToList();

            // Start every lookup at the same time, then wait for all of them (much faster than one by one)
            Task<decimal?>[] lookups = tickers.Select(t => GetPriceAsync(t)).ToArray();
            decimal?[] results = await Task.WhenAll(lookups);

            Dictionary<string, decimal?> prices = new Dictionary<string, decimal?>();

            for (int i = 0; i < tickers.Count; i++)
            {
                prices[tickers[i]] = results[i];
            }

            return prices;
        }
    }
}
