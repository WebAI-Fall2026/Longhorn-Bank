using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;
using LonghornBank.Utilities;

namespace LonghornBank.Controllers
{
    // Selling stock: the table of stocks, a details page, the sell form, a summary screen to
    // confirm or cancel, and the sale itself. Only logged-in customers can use it.
    [Authorize(Roles = "Customer")]
    public class SellController : Controller
    {
        private const string PricesUnavailableMessage =
            "Current stock prices are temporarily unavailable. Please try again later.";

        // The name under which we remember the price the customer was shown
        private const string PriceTokenKey = "SellPrice";

        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IStockPriceService _prices;
        // Sends notifications when a stock sale is declined.
        private readonly IBankEmailSender _email;
        public SellController(
                AppDbContext context,
                UserManager<AppUser> userManager,
                IStockPriceService prices,
                IBankEmailSender email)
        {
            _context = context;
            _userManager = userManager;
            _prices = prices;
            _email = email;
        }

        // A purchase and how many of its shares are still owned
        private class HeldLot
        {
            public StockPurchase Lot { get; set; } = null!;
            public int Remaining { get; set; }
        }

        // Everything worked out for one sale (used by both the summary screen and the real sale)
        private class SellPlan
        {
            public Stock Stock { get; set; } = null!;
            public List<(StockPurchase Lot, int Shares)> Allocations { get; set; } = new List<(StockPurchase Lot, int Shares)>();
            public int SharesHeld { get; set; }
            public int SharesSold { get; set; }
            public decimal Price { get; set; }
            public decimal Proceeds { get; set; }
            public decimal Fee { get; set; }
            public decimal CostBasis { get; set; }
        }

        // ==========================================
        // PART 1: THE TABLE OF STOCKS TO SELL
        // ==========================================

        // GET: Sell
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            Account? investment = GetInvestmentAccount(customer.Id);

            SellListViewModel model = new SellListViewModel();
            model.BlockReason = GetSellBlockReason(customer, investment);

            if (investment == null)
            {
                return View(model);
            }

            // One row per STOCK (all of its remaining purchases added together)
            List<HeldLot> held = LoadHeldLots(investment.AccountID, null);
            Dictionary<string, decimal?> prices = await _prices.GetPricesAsync(held.Select(h => h.Lot.Stock.TickerSymbol));

            foreach (IGrouping<int, HeldLot> group in held.GroupBy(h => h.Lot.StockID))
            {
                Stock stock = group.First().Lot.Stock;
                int sharesHeld = group.Sum(h => h.Remaining);

                SellRowViewModel row = new SellRowViewModel();
                row.StockID = stock.StockID;
                row.StockName = stock.StockName;
                row.TickerSymbol = stock.TickerSymbol;
                row.SaleFee = stock.SaleFee;
                row.SharesHeld = sharesHeld;
                row.AveragePurchasePrice = Math.Round(group.Sum(h => h.Remaining * h.Lot.PurchasePrice) / sharesHeld, 2);
                row.CurrentPrice = prices.GetValueOrDefault(stock.TickerSymbol.ToUpper());

                model.Rows.Add(row);
            }

            model.PricesUnavailable = model.Rows.Any(r => r.CurrentPrice == null);

            return View(model);
        }

        // ==========================================
        // PART 2: DETAILS OF ONE STOCK
        // ==========================================

        // Shows each purchase of the stock, its price on the purchase date, and how much it has gone up or down.
        // GET: Sell/Details/5   (5 is the StockID)
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            AppUser? customer = await _userManager.GetUserAsync(User);
            Account? investment = customer == null ? null : GetInvestmentAccount(customer.Id);

            if (customer == null || investment == null)
            {
                return NotFound();
            }

            List<HeldLot> held = LoadHeldLots(investment.AccountID, id);

            if (held.Count == 0)
            {
                return NotFound();
            }

            Stock stock = held[0].Lot.Stock;
            decimal? price = await _prices.GetPriceAsync(stock.TickerSymbol);

            SellDetailsViewModel model = new SellDetailsViewModel();
            model.StockID = stock.StockID;
            model.StockName = stock.StockName;
            model.TickerSymbol = stock.TickerSymbol;
            model.CurrentPrice = price;

            foreach (HeldLot h in held)
            {
                SellLotRow row = new SellLotRow();
                row.PurchaseDate = h.Lot.PurchaseDate;
                row.PurchasePrice = h.Lot.PurchasePrice;
                row.SharesHeld = h.Remaining;
                row.CurrentPrice = price;

                if (price != null)
                {
                    row.ChangePerShare = price.Value - h.Lot.PurchasePrice;
                    row.TotalChange = h.Remaining * (price.Value - h.Lot.PurchasePrice);
                }

                model.Lots.Add(row);
            }

            return View(model);
        }

        // ==========================================
        // PART 3: THE SELL FORM
        // ==========================================

        // GET: Sell/Order/5
        [HttpGet]
        public async Task<IActionResult> Order(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            Account? investment = GetInvestmentAccount(customer.Id);
            string? blockReason = GetSellBlockReason(customer, investment);

            if (blockReason != null || investment == null)
            {
                TempData["ErrorMessage"] = blockReason ?? "You do not have an investment account.";
                return RedirectToAction(nameof(Index));
            }

            List<HeldLot> held = LoadHeldLots(investment.AccountID, id);

            if (held.Count == 0)
            {
                return NotFound();
            }

            Stock stock = held[0].Lot.Stock;
            decimal? price = await _prices.GetPriceAsync(stock.TickerSymbol);

            // No price, no sale (and never a made-up price)
            if (price == null)
            {
                TempData["ErrorMessage"] = PricesUnavailableMessage;
                return RedirectToAction(nameof(Index));
            }

            // Remember the price the customer is about to be shown
            TempData[PriceTokenKey] = PriceToken.Make(stock.StockID, price.Value);

            SellStockViewModel model = new SellStockViewModel();
            FillDisplay(model, stock, price.Value, held.Sum(h => h.Remaining));
            model.SaleDate = DateTime.Today;   // the default date is today

            return View(model);
        }

        // ==========================================
        // PART 4: THE SUMMARY SCREEN (confirm or cancel)
        // ==========================================

        // POST: Sell/Review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(SellStockViewModel model)
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            Stock? stock = _context.Stocks.AsNoTracking().FirstOrDefault(s => s.StockID == model.StockID);

            if (stock == null)
            {
                return NotFound();
            }

            // The price this customer was shown (Peek keeps it for the confirm step)
            if (PriceToken.TryRead(TempData.Peek(PriceTokenKey) as string, stock.StockID, out decimal price) == false)
            {
                TempData["ErrorMessage"] = "The price on your screen has expired. Please review the current price and try again.";
                return RedirectToAction(nameof(Order), new { id = stock.StockID });
            }

            FillDisplay(model, stock, price, SharesOwned(customer.Id, stock.StockID));

            if (ModelState.IsValid == false)
            {
                return View("Order", model);
            }

            // Check every rule and work out the numbers
            string? error = BuildPlan(customer, model, price, out SellPlan? plan, out bool insufficientFunds);

            if (error != null || plan == null)
            {
                // Email the customer only when the sale fee could not be covered.
                if (insufficientFunds)
            {
                 await _email.SendAsync(
                customer.Email,
                "Stock sale declined",
                "Your available cash and sale proceeds could not cover the sale fee.");
        }
                ModelState.AddModelError("", error ?? "This sale cannot be completed.");
                return View("Order", model);
            }

            // Fill in the summary numbers
            model.Proceeds = plan.Proceeds;
            model.FifoCost = plan.CostBasis;                  // cost of the shares being sold, oldest purchases first
            model.SaleFee = plan.Fee;
            model.NetCash = plan.Proceeds - plan.Fee;          // cash added: the cost is NOT subtracted from cash
            model.SharesRemaining = plan.SharesHeld - plan.SharesSold;
            model.GainLoss = plan.Proceeds - plan.CostBasis;
            model.NetProfit = plan.Proceeds - plan.CostBasis - plan.Fee;   // profit or loss AFTER the sale fee

            // The purchases (oldest first) the shares will come from, shown on the summary screen
            model.Allocations = plan.Allocations
                .Select(a => new SellAllocationRow
                {
                    PurchaseDate = a.Lot.PurchaseDate,
                    PurchasePrice = a.Lot.PurchasePrice,
                    Shares = a.Shares
                })
                .ToList();

            return View("Summary", model);
        }

        // ==========================================
        // PART 5: THE SALE ITSELF
        // ==========================================

        // POST: Sell/Confirm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(SellStockViewModel model)
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            Stock? stock = _context.Stocks.AsNoTracking().FirstOrDefault(s => s.StockID == model.StockID);

            if (stock == null)
            {
                return NotFound();
            }

            if (PriceToken.TryRead(TempData.Peek(PriceTokenKey) as string, stock.StockID, out decimal price) == false)
            {
                TempData["ErrorMessage"] = "The price on your screen has expired. Please review the current price and try again.";
                return RedirectToAction(nameof(Order), new { id = stock.StockID });
            }

            FillDisplay(model, stock, price, SharesOwned(customer.Id, stock.StockID));

            if (ModelState.IsValid == false)
            {
                return View("Order", model);
            }

            // Do all of the database changes as ONE unit: either everything is saved or nothing is
            using var dbTransaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Check all the rules AGAIN inside the transaction, with the latest data
                string? error = BuildPlan(customer, model, price, out SellPlan? plan, out bool insufficientFunds);

                if (error != null || plan == null)
                {
                    dbTransaction.Rollback();
                    // Email the customer only when the sale fee could not be covered.
                    if (insufficientFunds)
                    {
                        await _email.SendAsync(
                             customer.Email,
                             "Stock sale declined",
                            "Your available cash and sale proceeds could not cover the sale fee.");
                    }
                    ModelState.AddModelError("", error ?? "This sale cannot be completed.");
                    return View("Order", model);
                }

                // The sale must use the SAME shares (oldest first) that the summary screen showed.
                // If the holdings changed since then, nothing is sold and the customer reviews again.
                if (Math.Round(plan.CostBasis, 2) != Math.Round(model.FifoCost, 2))
                {
                    dbTransaction.Rollback();
                    ModelState.AddModelError("", "Your holdings changed after you reviewed this sale, so nothing was sold. Please review the sale again.");
                    return View("Order", model);
                }

                Account investment = GetInvestmentAccount(customer.Id)!;
                Account cash = _context.Accounts.First(a => a.AccountID == investment.AccountID);

                DateTime date = model.SaleDate!.Value.Date;
                decimal gainLoss = plan.Proceeds - plan.CostBasis;
                decimal averageInitial = Math.Round(plan.CostBasis / plan.SharesSold, 2);

                // 1) The sale is recorded as a DEPOSIT of the full value of the shares sold
                Transaction deposit = new Transaction();
                deposit.AccountID = cash.AccountID;
                deposit.TransactionType = TransactionType.Deposit;
                deposit.TransactionDate = date;
                deposit.Amount = plan.Proceeds;
                deposit.Status = TransactionStatus.Approved;   // stock sales never need admin approval
                deposit.Description = "Sold " + plan.SharesSold + " share" + (plan.SharesSold == 1 ? "" : "s") +
                    " of " + plan.Stock.StockName + " (" + plan.Stock.TickerSymbol + "). Initial price " +
                    averageInitial.ToString("C2") + ", current price " + plan.Price.ToString("C2") +
                    ", total " + (gainLoss >= 0 ? "gain " : "loss ") + Math.Abs(gainLoss).ToString("C2") + ".";

                // 2) The $15 fee is its OWN transaction, taken from the cash-value
                Transaction feeTransaction = new Transaction();
                feeTransaction.AccountID = cash.AccountID;
                feeTransaction.TransactionType = TransactionType.Fee;
                feeTransaction.TransactionDate = date;
                feeTransaction.Amount = -plan.Fee;
                feeTransaction.Status = TransactionStatus.Approved;
                feeTransaction.Description = "Fee for sale of " + plan.Stock.StockName;

                _context.Transactions.Add(deposit);
                _context.Transactions.Add(feeTransaction);

                // 3) Record which purchases the shares came from (oldest first). This is what lowers the
                //    number of shares still held; completely sold purchases disappear from the portfolio.
                foreach ((StockPurchase Lot, int Shares) allocation in plan.Allocations)
                {
                    SaleAllocation record = new SaleAllocation();
                    record.StockPurchaseID = allocation.Lot.StockPurchaseID;
                    record.SaleTransaction = deposit;
                    record.SharesSold = allocation.Shares;
                    record.SalePrice = plan.Price;

                    _context.SaleAllocations.Add(record);
                }

                // 4) Add the proceeds and take out the fee
                cash.Balance += plan.Proceeds - plan.Fee;

                _context.SaveChanges();
                dbTransaction.Commit();

                // The price is used up, so a double click cannot sell twice
                TempData.Remove(PriceTokenKey);

                TempData["SuccessMessage"] = "Sale complete! You sold " + plan.SharesSold + " share" +
                    (plan.SharesSold == 1 ? "" : "s") + " of " + plan.Stock.StockName + " at " + plan.Price.ToString("C2") +
                    " per share. Proceeds " + plan.Proceeds.ToString("C2") + ", fee " + plan.Fee.ToString("C2") +
                    ", net cash added " + (plan.Proceeds - plan.Fee).ToString("C2") + ".";

                return RedirectToAction("Portfolio", "Invest");
            }
            catch (DbUpdateException)
            {
                dbTransaction.Rollback();
                ModelState.AddModelError("", "The sale could not be completed. Nothing was changed. Please try again.");
                return View("Order", model);
            }
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private Account? GetInvestmentAccount(string userID)
        {
            return _context.Accounts
                .AsNoTracking()
                .FirstOrDefault(a => a.UserID == userID && a.AccountType == AccountType.Investment);
        }

        // Returns null if the customer may sell right now; otherwise the reason they may not
        private string? GetSellBlockReason(AppUser customer, Account? investment)
        {
            if (customer.IsActive == false)
            {
                return "Your profile is disabled, so you cannot sell stocks.";
            }

            if (investment == null)
            {
                return "You do not have an investment account.";
            }

            if (investment.ApprovalStatus != ApprovalStatus.Approved)
            {
                return "Your investment account has not been approved, so you cannot sell stocks.";
            }

            if (investment.IsActive == false)
            {
                return "Your investment account is inactive, so you cannot sell stocks.";
            }

            return null;
        }

        // The purchases still owned (oldest first). Pass a stock ID to get just that stock's purchases.
        private List<HeldLot> LoadHeldLots(int investmentAccountID, int? stockID)
        {
            IQueryable<StockPurchase> query = _context.StockPurchases
                .AsNoTracking()
                .Include(p => p.Stock)
                .Include(p => p.SaleAllocations)
                .Where(p => p.AccountID == investmentAccountID)
                .WhereFundingNotReversed();   // reversed purchases cannot be sold

            if (stockID != null)
            {
                query = query.Where(p => p.StockID == stockID.Value);
            }

            List<StockPurchase> lots = query
                .OrderBy(p => p.PurchaseDate)
                .ThenBy(p => p.StockPurchaseID)
                .ToList();

            // Remaining shares = shares bought minus shares already sold from that purchase
            return lots
                .Select(l => new HeldLot { Lot = l, Remaining = l.Quantity - l.SaleAllocations.Sum(a => a.SharesSold) })
                .Where(h => h.Remaining > 0)
                .ToList();
        }

        private int SharesOwned(string userID, int stockID)
        {
            Account? investment = GetInvestmentAccount(userID);

            if (investment == null)
            {
                return 0;
            }

            return LoadHeldLots(investment.AccountID, stockID).Sum(h => h.Remaining);
        }

        private void FillDisplay(SellStockViewModel model, Stock stock, decimal price, int sharesHeld)
        {
            model.StockID = stock.StockID;
            model.StockName = stock.StockName;
            model.TickerSymbol = stock.TickerSymbol;
            model.SaleFee = stock.SaleFee;
            model.Price = price;
            model.SharesHeld = sharesHeld;
        }

        // Checks every rule for a sale and works out the numbers.
        // Returns null if the sale is allowed; otherwise returns the reason it is not.
        private string? BuildPlan(AppUser customer, SellStockViewModel model, decimal price, out SellPlan? plan, out bool insufficientFunds)
        {
            plan = null;

        // Most validation errors are unrelated to the customer's available funds.
        insufficientFunds = false;

            Account? investment = GetInvestmentAccount(customer.Id);
            string? blockReason = GetSellBlockReason(customer, investment);

            if (blockReason != null || investment == null)
            {
                return blockReason ?? "You do not have an investment account.";
            }

            List<HeldLot> held = LoadHeldLots(investment.AccountID, model.StockID);

            if (held.Count == 0)
            {
                return "You do not own any shares of this stock.";
            }

            int sharesHeld = held.Sum(h => h.Remaining);
            int shares = model.Shares ?? 0;

            // Whole shares, from 1 up to everything owned
            if (shares < 1 || shares > sharesHeld)
            {
                return "Enter a whole number of shares between 1 and " + sharesHeld + ".";
            }

            // Take the shares from the OLDEST purchase first
            List<(StockPurchase Lot, int Shares)> allocations = new List<(StockPurchase Lot, int Shares)>();
            int left = shares;

            foreach (HeldLot h in held)
            {
                if (left == 0)
                {
                    break;
                }

                int take = Math.Min(left, h.Remaining);
                allocations.Add((h.Lot, take));
                left -= take;
            }

            // The sale date cannot be before the purchase date of the shares being sold
            DateTime saleDate = model.SaleDate!.Value.Date;
            DateTime latestPurchase = allocations.Max(a => a.Lot.PurchaseDate);

            if (saleDate < latestPurchase.Date)
            {
                return "The sale date cannot be earlier than the purchase date of the shares being sold (" +
                    latestPurchase.ToShortDateString() + ").";
            }

            decimal proceeds = shares * price;
            decimal fee = held[0].Lot.Stock.SaleFee;

            // The sale may go through if the cash already in the account plus the proceeds covers the fee
            if (investment.Balance + proceeds - fee < 0)
            {
                insufficientFunds = true;
                return "Insufficient funds. The " + fee.ToString("C2") + " sale fee cannot be covered by your cash value (" +
                    investment.Balance.ToString("C2") + ") plus these proceeds (" + proceeds.ToString("C2") + "). Nothing was changed.";
            }

            SellPlan newPlan = new SellPlan();
            newPlan.Stock = held[0].Lot.Stock;
            newPlan.Allocations = allocations;
            newPlan.SharesHeld = sharesHeld;
            newPlan.SharesSold = shares;
            newPlan.Price = price;
            newPlan.Proceeds = proceeds;
            newPlan.Fee = fee;
            newPlan.CostBasis = allocations.Sum(a => a.Shares * a.Lot.PurchasePrice);

            plan = newPlan;
            return null;
        }
    }
}
