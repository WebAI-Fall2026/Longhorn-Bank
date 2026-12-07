using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;
using LonghornBank.Utilities;

namespace LonghornBank.Controllers
{
    // The admin's end-of-period button "Process Investment Accounts".
    // It checks EVERY investment account and gives each BALANCED portfolio a bonus of 10% of its total
    // value (current value of the securities + cash, before the new bonus is added).
    // [Authorize(Roles = "Admin")] means only admins can use it.
    [Authorize(Roles = "Admin")]
    public class InvestmentProcessingController : Controller
    {
        // The bonus rate from the project: 10%
        private const decimal BONUS_RATE = 0.10m;

        private readonly AppDbContext _context;
        private readonly IStockPriceService _prices;

        public InvestmentProcessingController(AppDbContext context, IStockPriceService prices)
        {
            _context = context;
            _prices = prices;
        }

        // POST: InvestmentProcessing/Process
        // (A POST, not a link, because it changes data. The dashboard button asks "Are you sure?" first.)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process()
        {
            // Every approved investment account. Inactive ones are included: the Q&A says an inactive
            // account still gets the bonus if it is balanced.
            List<Account> accounts = _context.Accounts
                .Where(a => a.AccountType == AccountType.Investment && a.ApprovalStatus == ApprovalStatus.Approved)
                .ToList();

            // Load every purchase for these accounts in one go, with the stock, its type, and any sales
            List<int> accountIDs = accounts.Select(a => a.AccountID).ToList();

            List<StockPurchase> allLots = _context.StockPurchases
                .AsNoTracking()
                .Include(p => p.Stock)
                    .ThenInclude(s => s.StockType)
                .Include(p => p.SaleAllocations)
                .Where(p => accountIDs.Contains(p.AccountID))
                .WhereFundingNotReversed()   // shares from reversed purchases are not owned any more
                .ToList();

            // Get the live price of every stock that is still owned, all at once
            List<string> tickers = allLots
                .Where(p => p.Quantity - p.SaleAllocations.Sum(a => a.SharesSold) > 0)
                .Select(p => p.Stock.TickerSymbol)
                .Distinct()
                .ToList();

            Dictionary<string, decimal?> prices = await _prices.GetPricesAsync(tickers);

            int notBalanced = 0;
            int skippedNoPrice = 0;
            int bonusesGiven = 0;
            decimal totalBonus = 0;

            // All bonuses are saved together or not at all
            using var dbTransaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);

            try
            {
                foreach (Account account in accounts)
                {
                    // The purchases in this account that still have shares left
                    var held = allLots
                        .Where(p => p.AccountID == account.AccountID)
                        .Select(p => new { Lot = p, Remaining = p.Quantity - p.SaleAllocations.Sum(a => a.SharesSold) })
                        .Where(h => h.Remaining > 0)
                        .ToList();

                    // Balanced = at least 2 different ordinary stocks, 1 index fund, and 1 mutual fund
                    List<Stock> ownedStocks = held.Select(h => h.Lot.Stock).DistinctBy(s => s.StockID).ToList();

                    bool isBalanced =
                        ownedStocks.Count(s => s.StockType.TypeName == "Ordinary") >= 2 &&
                        ownedStocks.Any(s => s.StockType.TypeName == "Index Fund") &&
                        ownedStocks.Any(s => s.StockType.TypeName == "Mutual Fund");

                    if (isBalanced == false)
                    {
                        notBalanced++;
                        continue;
                    }

                    // The bonus needs the current value of every stock. If a price is missing we skip this
                    // account (we never guess a price), and say so in the message.
                    bool allPricesKnown = held.All(h => prices.GetValueOrDefault(h.Lot.Stock.TickerSymbol.ToUpper()) != null);

                    if (allPricesKnown == false)
                    {
                        skippedNoPrice++;
                        continue;
                    }

                    // Total value = value of all the securities + the cash, BEFORE the new bonus
                    decimal stockValue = held.Sum(h => h.Remaining * prices[h.Lot.Stock.TickerSymbol.ToUpper()]!.Value);
                    decimal totalValue = stockValue + account.Balance;
                    decimal bonus = Math.Round(totalValue * BONUS_RATE, 2, MidpointRounding.AwayFromZero);

                    if (bonus <= 0)
                    {
                        continue;
                    }

                    // The bonus is its own transaction (type Bonus), added to the cash-value
                    Transaction bonusTransaction = new Transaction();
                    bonusTransaction.AccountID = account.AccountID;
                    bonusTransaction.TransactionType = TransactionType.Bonus;
                    bonusTransaction.TransactionDate = DateTime.Today;
                    bonusTransaction.Amount = bonus;
                    bonusTransaction.Status = TransactionStatus.Approved;
                    bonusTransaction.Description = "Balanced Portfolio Bonus";

                    _context.Transactions.Add(bonusTransaction);
                    account.Balance += bonus;

                    bonusesGiven++;
                    totalBonus += bonus;
                }

                _context.SaveChanges();
                dbTransaction.Commit();
            }
            catch (DbUpdateException)
            {
                dbTransaction.Rollback();
                TempData["ErrorMessage"] = "The investment accounts could not be processed. No bonuses were added. Please try again.";
                return RedirectToAction("Index", "Dashboard");
            }

            // The confirmation message the project requires (shown on the dashboard)
            string message = "Investment accounts processed. Accounts checked: " + accounts.Count +
                ". Balanced portfolios that received a bonus: " + bonusesGiven +
                " (total " + totalBonus.ToString("C2") + "). Not balanced: " + notBalanced + ".";

            if (skippedNoPrice > 0)
            {
                message += " Skipped because current stock prices were unavailable: " + skippedNoPrice +
                    ". Press the button again later to process them.";
            }

            if (skippedNoPrice > 0)
            {
                TempData["ErrorMessage"] = message;
            }
            else
            {
                TempData["SuccessMessage"] = message;
            }

            return RedirectToAction("Index", "Dashboard");
        }
    }
}
