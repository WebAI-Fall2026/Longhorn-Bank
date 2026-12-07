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
    [Authorize(Roles = "Employee,Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IStockPriceService _prices;

        public DashboardController(
            AppDbContext context,
            IStockPriceService prices)
        {
            _context = context;
            _prices = prices;
        }

        [HttpGet]
        public IActionResult Index()
        {
            DashboardViewModel model = new DashboardViewModel();

            // Only admins see the counts for tasks that require their review.
            if (User.IsInRole("Admin"))
            {
                model.PendingDepositCount = _context.Transactions.Count(t =>
                    t.TransactionType == TransactionType.Deposit &&
                    t.Status == TransactionStatus.Pending);

                model.OpenDisputeCount = _context.Disputes.Count(d =>
                    d.DisputeStatus == DisputeStatus.Submitted);

                model.PendingInvestmentAccountCount = _context.Accounts.Count(a =>
                    a.AccountType == AccountType.Investment &&
                    a.ApprovalStatus == ApprovalStatus.Pending);
            }

            return View(model);
        }

        // Show deposits waiting for admin approval, oldest first.
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult PendingDeposits()
        {
            List<Transaction> pendingDeposits = _context.Transactions
                .Include(t => t.Account)
                    .ThenInclude(a => a.User)
                .Where(t => t.TransactionType == TransactionType.Deposit &&
                            t.Status == TransactionStatus.Pending)
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.TransactionID)
                .ToList();

            return View(pendingDeposits);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ProcessInvestmentAccounts()
        {
            // Approved investment accounts can receive a bonus whether they are active or inactive:
            // the Q&A (38) says an inactive investment account still gets the bonus when it is balanced.
            var eligiblePurchases = _context.StockPurchases.Where(lot =>
                lot.Account.AccountType == AccountType.Investment &&
                lot.Account.ApprovalStatus == ApprovalStatus.Approved)
                // Shares from a reversed purchase are no longer owned, so they never count toward a bonus.
                .WhereFundingNotReversed();

            // Fetch quotes before opening the database transaction.
            List<string> tickers = await eligiblePurchases
                .Where(lot => lot.Quantity >
                    (lot.SaleAllocations.Sum(sale => (int?)sale.SharesSold) ?? 0))
                .Select(lot => lot.Stock.TickerSymbol)
                .Distinct()
                .ToListAsync();

            Dictionary<string, decimal?> quotes = await _prices.GetPricesAsync(tickers);

            int paid = 0;
            int skipped = 0;

            await using var processing = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                List<StockPurchase> purchases = await eligiblePurchases
                    .Include(lot => lot.Account)
                    .Include(lot => lot.Stock)
                        .ThenInclude(stock => stock.StockType)
                    .Include(lot => lot.SaleAllocations)
                    .ToListAsync();

                // Subtract sold shares to calculate what each account still holds.
                var portfolios = purchases
                    .Select(lot => new
                    {
                        Lot = lot,
                        Shares = lot.Quantity -
                            lot.SaleAllocations.Sum(sale => sale.SharesSold)
                    })
                    .Where(holding => holding.Shares > 0)
                    .GroupBy(holding => holding.Lot.Account);

                foreach (var portfolio in portfolios)
                {
                    if (!PortfolioRules.IsBalanced(
                            portfolio.Select(holding => holding.Lot.Stock)))
                    {
                        continue;
                    }

                    var holdings = portfolio.Select(holding => new
                    {
                        holding.Shares,
                        Price = quotes.GetValueOrDefault(
                            holding.Lot.Stock.TickerSymbol.ToUpperInvariant())
                    }).ToList();

                    // Skip the portfolio if any holding is missing a valid quote.
                    if (holdings.Any(holding =>
                            !holding.Price.HasValue || holding.Price <= 0))
                    {
                        skipped++;
                        continue;
                    }

                    Account account = portfolio.Key;
                    decimal stockValue = holdings.Sum(
                        holding => holding.Shares * holding.Price!.Value);

                    // Pay 10% of current stock value plus the account's cash balance.
                    decimal bonus = Math.Round(
                        (stockValue + account.Balance) * 0.10m,
                        2,
                        MidpointRounding.AwayFromZero);

                    if (bonus <= 0)
                    {
                        continue;
                    }

                    // Credit the account and record the bonus in the same transaction.
                    account.Balance += bonus;

                    _context.Transactions.Add(new Transaction
                    {
                        AccountID = account.AccountID,
                        TransactionDate = DateTime.Today,
                        TransactionType = TransactionType.Bonus,
                        Status = TransactionStatus.Approved,
                        Amount = bonus,
                        Description = "Balanced Portfolio Bonus"
                    });

                    paid++;
                }

                await _context.SaveChangesAsync();
                await processing.CommitAsync();

                TempData["SuccessMessage"] =
                    $"Portfolio bonuses paid: {paid}. Skipped for unavailable prices: {skipped}.";
            }
            catch (DbUpdateException)
            {
                await processing.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Portfolio bonuses could not be saved. Please review the accounts and try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}