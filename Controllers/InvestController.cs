using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;

namespace LonghornBank.Controllers
{
    // The customer's investing pages: the stock list, buying a stock, and the portfolio detail page.
    // [Authorize(Roles = "Customer")] means only logged-in customers can use any of it.
    [Authorize(Roles = "Customer")]
    public class InvestController : Controller
    {
        // The message the project requires when the live price service cannot be reached
        private const string PricesUnavailableMessage =
            "Current stock prices are temporarily unavailable. Please try again later.";

        // The name under which we remember the price the customer was SHOWN (see Buy below)
        private const string PriceTokenKey = "BuyPrice";

        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IStockPriceService _prices;
        // Sends notifications about declined stock purchases.
        private readonly IBankEmailSender _email;
        public InvestController(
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

        // ==========================================
        // PART 1: THE STOCK LIST ("Buy Stocks")
        // ==========================================

        // GET: Invest/Browse
        [HttpGet]
        public async Task<IActionResult> Browse()
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            BrowseStocksViewModel model = new BrowseStocksViewModel();

            // Can this customer buy right now? If not, the page explains why (and disables the Buy buttons)
            Account? investment = GetInvestmentAccount(customer.Id);
            model.BlockReason = GetPurchaseBlockReason(customer, investment);

            List<Stock> stocks = _context.Stocks
                .AsNoTracking()
                .Include(s => s.StockType)
                .OrderBy(s => s.StockName)
                .ToList();

            // Look up the live price of every stock at the same time
            Dictionary<string, decimal?> prices = await _prices.GetPricesAsync(stocks.Select(s => s.TickerSymbol));

            foreach (Stock stock in stocks)
            {
                StockPriceRow row = new StockPriceRow();
                row.StockID = stock.StockID;
                row.TickerSymbol = stock.TickerSymbol;
                row.StockName = stock.StockName;
                row.TypeName = stock.StockType.TypeName;
                row.PurchaseFee = stock.PurchaseFee;
                row.Price = prices.GetValueOrDefault(stock.TickerSymbol.ToUpper());

                model.Rows.Add(row);
            }

            model.AllPricesUnavailable = model.Rows.Count > 0 && model.Rows.All(r => r.Price == null);

            return View(model);
        }

        // ==========================================
        // PART 2: BUY A STOCK
        // ==========================================

        // Shows the stock, its CURRENT price, and the purchase form.
        // GET: Invest/Buy/5   (5 is the StockID)
        [HttpGet]
        public async Task<IActionResult> Buy(int? id)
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
            string? blockReason = GetPurchaseBlockReason(customer, investment);

            if (blockReason != null)
            {
                TempData["ErrorMessage"] = blockReason;
                return RedirectToAction(nameof(Browse));
            }

            Stock? stock = _context.Stocks
                .AsNoTracking()
                .Include(s => s.StockType)
                .FirstOrDefault(s => s.StockID == id);

            if (stock == null)
            {
                return NotFound();
            }

            // Get the live price. If we cannot, we do NOT let the customer continue (and never guess a price).
            decimal? price = await _prices.GetPriceAsync(stock.TickerSymbol);

            if (price == null)
            {
                TempData["ErrorMessage"] = PricesUnavailableMessage;
                return RedirectToAction(nameof(Browse));
            }

            // The project says the price SHOWN to the customer is the price used for the purchase.
            // We remember it on the server (TempData is stored in an encrypted cookie, so the customer
            // cannot edit it) instead of trusting a price typed into a hidden form field.
            TempData[PriceTokenKey] = MakePriceToken(stock.StockID, price.Value);

            BuyStockViewModel model = new BuyStockViewModel();
            FillStockDetails(model, stock, price.Value);
            model.TransactionDate = DateTime.Today;   // the default date is today

            ViewBag.FundingAccounts = BuildFundingAccountList(customer.Id, investment);

            return View(model);
        }

        // Processes the purchase.
        // POST: Invest/Buy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Buy(BuyStockViewModel model)
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            Account? investment = GetInvestmentAccount(customer.Id);
            string? blockReason = GetPurchaseBlockReason(customer, investment);

            if (blockReason != null || investment == null)
            {
                TempData["ErrorMessage"] = blockReason ?? "You do not have an investment account.";
                return RedirectToAction(nameof(Browse));
            }

            Stock? stock = _context.Stocks
                .AsNoTracking()
                .Include(s => s.StockType)
                .FirstOrDefault(s => s.StockID == model.StockID);

            if (stock == null)
            {
                return NotFound();
            }

            // Which price was this customer shown? (Peek reads it without removing it, so the
            // form can be shown again if there is a mistake.)
            if (TryReadPriceToken(stock.StockID, out decimal price) == false)
            {
                TempData["ErrorMessage"] = "The price on your screen has expired. " +
                    "Please review the current price and submit your order again.";
                return RedirectToAction(nameof(Buy), new { id = stock.StockID });
            }

            // Whenever we show the form again, we need the display details and the account list back
            FillStockDetails(model, stock, price);
            ViewBag.FundingAccounts = BuildFundingAccountList(customer.Id, investment);

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            int shares = model.Shares!.Value;

            // The account the customer chose must be one of THEIR eligible accounts
            Account? chosenAccount = GetFundingAccounts(customer.Id, investment)
                .FirstOrDefault(a => a.AccountID == model.FundingAccountID);

            if (chosenAccount == null)
            {
                ModelState.AddModelError("FundingAccountID", "Please choose one of your own accounts.");
                return View(model);
            }

            // The cost is shares x price. The $10 fee is charged once per purchase (not per share)
            // and comes from the SAME account that pays for the stock.
            decimal cost = shares * price;
            decimal fee = stock.PurchaseFee;
            decimal total = cost + fee;

            if (total > chosenAccount.Balance)
            {
                ModelState.AddModelError("",
                InsufficientFundsMessage(total, chosenAccount.Balance));

                // Tell the customer why the purchase was declined.
                await _email.SendAsync(
                    customer.Email,
                    "Stock purchase declined",
                    "Your available balance could not cover the stock purchase and fee.");

                return View(model);
            }

            // Do all of the database changes as ONE unit: either everything is saved or nothing is.
            using var dbTransaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Load the account again INSIDE the transaction so the balance is the latest one
                Account payingAccount = _context.Accounts.First(a => a.AccountID == chosenAccount.AccountID);

                // An inactive account cannot fund a stock purchase.
if (!payingAccount.IsActive)
{
    return Forbid();
}

// Check the latest balance before recording the purchase.
if (total > payingAccount.Balance)
{
    dbTransaction.Rollback();

    ModelState.AddModelError("",
        InsufficientFundsMessage(total, payingAccount.Balance));

    await _email.SendAsync(
        customer.Email,
        "Stock purchase declined",
        "Your available balance could not cover the stock purchase and fee.");

    return View(model);
}

                DateTime date = model.TransactionDate!.Value.Date;

                // 1) The cash that pays for the shares. Money going out is stored as a negative amount,
                //    the same as every other withdrawal in the project.
                Transaction withdrawal = new Transaction();
                withdrawal.AccountID = payingAccount.AccountID;
                withdrawal.TransactionType = TransactionType.Withdraw;
                withdrawal.TransactionDate = date;
                withdrawal.Amount = -cost;
                withdrawal.Status = TransactionStatus.Approved;
                withdrawal.Description = "Stock Purchase - Account " + investment.AccountNumber;

                // 2) The $10 fee is its OWN transaction (type Fee)
                Transaction feeTransaction = new Transaction();
                feeTransaction.AccountID = payingAccount.AccountID;
                feeTransaction.TransactionType = TransactionType.Fee;
                feeTransaction.TransactionDate = date;
                feeTransaction.Amount = -fee;
                feeTransaction.Status = TransactionStatus.Approved;
                feeTransaction.Description = "Fee: " + stock.TickerSymbol;

                // 3) The purchase itself. It points at the investment account that HOLDS the shares and
                //    at the exact withdrawal that paid for it (so two identical purchases can never be mixed up).
                StockPurchase purchase = new StockPurchase();
                purchase.AccountID = investment.AccountID;
                purchase.StockID = stock.StockID;
                purchase.FundingTransaction = withdrawal;
                purchase.FeeTransaction = feeTransaction;   // the exact fee transaction for this purchase
                purchase.PurchaseDate = date;
                purchase.PurchasePrice = price;
                purchase.Quantity = shares;

                // 4) Take the money out of the paying account
                payingAccount.Balance -= total;

                _context.Transactions.Add(withdrawal);
                _context.Transactions.Add(feeTransaction);
                _context.StockPurchases.Add(purchase);

                _context.SaveChanges();
                dbTransaction.Commit();
            }
            catch (DbUpdateException)
            {
                dbTransaction.Rollback();
                ModelState.AddModelError("", "The purchase could not be completed. Nothing was charged. Please try again.");
                return View(model);
            }

            // The price is used up. If the page is submitted a second time (a double click), it is refused.
            TempData.Remove(PriceTokenKey);

            TempData["SuccessMessage"] = "Purchase complete! You bought " + shares + " share" + (shares == 1 ? "" : "s") +
                " of " + stock.StockName + " (" + stock.TickerSymbol + ") at " + price.ToString("C2") +
                " per share. Total charged: " + total.ToString("C2") + " (including the " + fee.ToString("C2") + " fee).";

            return RedirectToAction(nameof(Portfolio));
        }

        // ==========================================
        // PART 3: THE PORTFOLIO DETAIL PAGE
        // ==========================================

        // GET: Invest/Portfolio
        [HttpGet]
        public async Task<IActionResult> Portfolio()
        {
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            PortfolioViewModel model = new PortfolioViewModel();
            Account? investment = GetInvestmentAccount(customer.Id);

            if (investment == null)
            {
                model.Message = "You do not have an investment account yet. Apply for one from My Accounts.";
                return View(model);
            }

            model.Account = investment;

            if (investment.ApprovalStatus == ApprovalStatus.Pending)
            {
                model.Message = "Your investment account is waiting for admin approval. You can buy stocks once it is approved.";
                return View(model);
            }

            if (investment.ApprovalStatus == ApprovalStatus.Rejected)
            {
                model.Message = "Your investment account application was not approved.";
                return View(model);
            }

            // Every purchase in this account, with its stock, the stock's type, and any sales taken from it
            List<StockPurchase> lots = _context.StockPurchases
                .AsNoTracking()
                .Include(p => p.Stock)
                    .ThenInclude(s => s.StockType)
                .Include(p => p.SaleAllocations)
                .Include(p => p.FundingTransaction)
                .Include(p => p.FeeTransaction)
                .Where(p => p.AccountID == investment.AccountID)
                .OrderBy(p => p.PurchaseDate)
                .ThenBy(p => p.StockPurchaseID)
                .ToList();

            // Shares still owned from a purchase = shares bought minus shares sold from it.
            // A purchase that is completely sold (0 left) is no longer shown.
            // A purchase whose funding transaction was REVERSED by an accepted dispute is not owned any more.
            // Its row stays as history, and its fee is still counted in the total fees below.
            List<StockPurchase> heldLots = lots
                .Where(p => p.FundingTransaction.Status != TransactionStatus.Reversed
                    && p.Quantity - p.SaleAllocations.Sum(a => a.SharesSold) > 0)
                .ToList();

            // Live prices for the stocks still owned
            Dictionary<string, decimal?> prices = await _prices.GetPricesAsync(heldLots.Select(p => p.Stock.TickerSymbol));

            foreach (StockPurchase lot in heldLots)
            {
                HoldingRow row = new HoldingRow();
                row.StockPurchaseID = lot.StockPurchaseID;
                row.StockName = lot.Stock.StockName;
                row.TickerSymbol = lot.Stock.TickerSymbol;
                row.TypeName = lot.Stock.StockType.TypeName;
                row.PurchaseDate = lot.PurchaseDate;
                row.PurchasePrice = lot.PurchasePrice;
                row.SharesHeld = lot.Quantity - lot.SaleAllocations.Sum(a => a.SharesSold);
                row.CurrentPrice = prices.GetValueOrDefault(lot.Stock.TickerSymbol.ToUpper());

                // If the price is unavailable, the value stays null and the page says "Unavailable"
                if (row.CurrentPrice != null)
                {
                    row.CurrentValue = row.SharesHeld * row.CurrentPrice.Value;
                    row.GainLoss = row.SharesHeld * (row.CurrentPrice.Value - row.PurchasePrice);
                }

                model.Holdings.Add(row);
            }

            // ----- Cash-value portion: the account's balance and its recent activity -----
            model.CashValue = investment.Balance;

            model.RecentCashTransactions = _context.Transactions
                .AsNoTracking()
                .Where(t => t.AccountID == investment.AccountID)
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.TransactionID)
                .Take(10)
                .ToList();

            // ----- Totals -----
            model.PricesUnavailable = model.Holdings.Any(h => h.CurrentPrice == null);

            if (model.PricesUnavailable == false)
            {
                model.StockValue = model.Holdings.Sum(h => h.CurrentValue ?? 0);
                model.TotalValue = model.StockValue + model.CashValue;
            }

            // Fees paid = the purchase fee for every purchase ever made in this account (even ones that
            // were later sold or reversed: the fee was paid and is not refunded) plus any sale fees
            // taken from the cash-value
            // For a purchase with an exact fee link, use the ACTUAL fee transaction: a fee that was
            // reversed no longer counts as paid. A purchase without the link (made before the link
            // existed) uses the stock's standard purchase fee.
            decimal purchaseFees = lots.Sum(p => p.FeeTransaction == null
                ? p.Stock.PurchaseFee
                : (p.FeeTransaction.Status == TransactionStatus.Reversed
                    ? 0m
                    : Math.Abs(p.FeeTransaction.Amount)));

            decimal saleFees = _context.Transactions
                .Where(t => t.AccountID == investment.AccountID
                    && t.TransactionType == TransactionType.Fee
                    && t.Description != null
                    && t.Status != TransactionStatus.Reversed   // a reversed sale fee no longer counts
                    && t.Description.StartsWith("Fee for sale of"))
                .Sum(t => -t.Amount);

            model.TotalFees = purchaseFees + saleFees;

            // ----- Balanced? Based on the DIFFERENT stocks currently owned -----
            List<Stock> ownedStocks = heldLots.Select(p => p.Stock).DistinctBy(s => s.StockID).ToList();

            int ordinaryCount = ownedStocks.Count(s => s.StockType.TypeName == "Ordinary");
            bool hasIndexFund = ownedStocks.Any(s => s.StockType.TypeName == "Index Fund");
            bool hasMutualFund = ownedStocks.Any(s => s.StockType.TypeName == "Mutual Fund");

            model.IsBalanced = ordinaryCount >= 2 && hasIndexFund && hasMutualFund;

            return View(model);
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        // A customer may have only one investment account
        private Account? GetInvestmentAccount(string userID)
        {
            return _context.Accounts
                .AsNoTracking()
                .FirstOrDefault(a => a.UserID == userID && a.AccountType == AccountType.Investment);
        }

        // Returns null if the customer may buy stock right now. Otherwise returns the reason they may not.
        private string? GetPurchaseBlockReason(AppUser customer, Account? investment)
        {
            if (customer.IsActive == false)
            {
                return "Your profile is disabled, so you cannot buy stocks.";
            }

            if (investment == null)
            {
                return "You need an investment account before you can buy stocks. You can apply for one from My Accounts.";
            }

            if (investment.ApprovalStatus == ApprovalStatus.Pending)
            {
                return "Your investment account is waiting for admin approval. You can buy stocks once it is approved.";
            }

            if (investment.ApprovalStatus != ApprovalStatus.Approved)
            {
                return "Your investment account application was not approved, so you cannot buy stocks.";
            }

            if (investment.IsActive == false)
            {
                return "Your investment account is inactive, so you cannot buy stocks.";
            }

            return null;
        }

        // The accounts that can pay for a stock: active checking and savings accounts, plus the
        // cash-value of the approved investment account. IRAs can NEVER be used to buy stock.
        private List<Account> GetFundingAccounts(string userID, Account? investment)
        {
            return _context.Accounts
                .AsNoTracking()
                .Where(a => a.UserID == userID
                    && a.IsActive
                    && (a.AccountType == AccountType.Checking
                        || a.AccountType == AccountType.Savings
                        || (a.AccountType == AccountType.Investment
                            && a.ApprovalStatus == ApprovalStatus.Approved)))
                .OrderBy(a => a.AccountNumber)
                .ToList();
        }

        // Builds the "Pay With" drop-down: name, last four digits of the number, and balance
        private SelectList BuildFundingAccountList(string userID, Account? investment)
        {
            List<SelectListItem> items = new List<SelectListItem>();

            foreach (Account account in GetFundingAccounts(userID, investment))
            {
                SelectListItem item = new SelectListItem();
                item.Value = account.AccountID.ToString();

                item.Text = account.AccountName
                    + " (XXXXXX" + account.AccountNumber.ToString().Substring(6) + ")"
                    + (account.AccountType == AccountType.Investment ? " cash value" : "")
                    + " - " + account.Balance.ToString("C2");

                items.Add(item);
            }

            return new SelectList(items, "Value", "Text");
        }

        // Copies the stock's details and the price into the form's display-only fields
        private void FillStockDetails(BuyStockViewModel model, Stock stock, decimal price)
        {
            model.StockID = stock.StockID;
            model.TickerSymbol = stock.TickerSymbol;
            model.StockName = stock.StockName;
            model.TypeName = stock.StockType.TypeName;
            model.PurchaseFee = stock.PurchaseFee;
            model.Price = price;
        }

        private string InsufficientFundsMessage(decimal total, decimal balance)
        {
            return "Insufficient funds. This purchase costs " + total.ToString("C2") +
                " including the fee, but the account you chose only has " + balance.ToString("C2") + ". Nothing was charged.";
        }

        // ----- Remembering the price the customer was shown -----

        // Packs the stock, the price, and the time into one piece of text
        private string MakePriceToken(int stockID, decimal price)
        {
            return stockID + "|" + price.ToString("F2", CultureInfo.InvariantCulture) + "|" + DateTime.UtcNow.Ticks;
        }

        // Reads the remembered price. Returns false if there is none, it is for a different stock,
        // it is damaged, or it is more than 30 minutes old.
        private bool TryReadPriceToken(int stockID, out decimal price)
        {
            price = 0;

            string? token = TempData.Peek(PriceTokenKey) as string;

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
