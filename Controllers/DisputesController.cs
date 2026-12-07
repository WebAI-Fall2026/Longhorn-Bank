using System.Data;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;

namespace LonghornBank.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DisputesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IBankEmailSender _email;
        private readonly UserManager<AppUser> _userManager;

        public DisputesController(
            AppDbContext context,
            UserManager<AppUser> userManager,
            IBankEmailSender email)
        {
            _context = context;
            _email = email;
            _userManager = userManager;
        }

        // Load the admin dispute list with the details used by the view.
        [HttpGet]
        public async Task<IActionResult> Index(bool showAll = false)
        {
            List<Dispute> disputes = await DisputesForDisplay()
                .Where(d => showAll || d.DisputeStatus == DisputeStatus.Submitted)
                .OrderBy(d => d.DisputeStatus)
                .ThenBy(d => d.DisputeID)
                .ToListAsync();

            ViewBag.ShowAll = showAll;

            return View(disputes);
        }

        [HttpGet]
        public async Task<IActionResult> Review(int id, bool showAll = false)
        {
            Dispute? dispute = await DisputesForDisplay()
                .FirstOrDefaultAsync(d => d.DisputeID == id);

            if (dispute == null)
            {
                return NotFound();
            }

            ViewBag.ShowAll = showAll;
            return View(dispute);
        }

        private IQueryable<Dispute> DisputesForDisplay()
        {
            return _context.Disputes
                .AsNoTracking()
                .Include(d => d.SubmittedBy)
                .Include(d => d.ResolvedBy)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.Account);
        }

        // Save an admin's decision on a submitted dispute.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(
            int id,
            DisputeStatus decision,
            string? adminComments,
            decimal? adjustedAmount,
            bool showAll = false)
        {
            // Only Accept, Reject, and Adjust are valid decisions.
            if (decision != DisputeStatus.Accepted &&
                decision != DisputeStatus.Rejected &&
                decision != DisputeStatus.Adjusted)
            {
                TempData["Error"] = "Please choose Accept, Reject, or Adjust.";
                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            // Save the dispute decision and any balance changes together.
            await using var resolution = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            Dispute? dispute = await _context.Disputes
                .Include(d => d.SubmittedBy)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.Account)
                // The exact purchase this transaction paid for (StockPurchase.FundingTransactionID),
                // and any shares already sold from it
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.StockPurchase)
                        .ThenInclude(p => p!.SaleAllocations)
                // Sale allocations that point at this transaction (it recorded the cash from a sale)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.SaleAllocations)
                .FirstOrDefaultAsync(d => d.DisputeID == id);

            if (dispute == null)
            {
                TempData["Error"] = "That dispute could not be found.";
                return RedirectToAction(nameof(Index), new { showAll });
            }

            // A decision can only be saved while the dispute is still submitted.
            if (dispute.DisputeStatus != DisputeStatus.Submitted)
            {
                TempData["Error"] = "This dispute has already been resolved.";
                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            Transaction transaction = dispute.Transaction;

            bool changesTransaction = decision != DisputeStatus.Rejected;
            bool reverseTransaction =
                decision == DisputeStatus.Accepted && dispute.DeleteRequested == true;

            if (changesTransaction && transaction.Status == TransactionStatus.Reversed)
            {
                TempData["Error"] = "That transaction has already been reversed.";
                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            // STOCK SAFETY RULES for an accepted removal.
            // The purchase is found through the exact link StockPurchase.FundingTransactionID
            // (never by matching ticker, price, amount, or date). The account that paid may be a
            // different account from the investment account that holds the shares.
            StockPurchase? purchase = transaction.StockPurchase;

            if (reverseTransaction)
            {
                // This transaction recorded the cash from a stock SALE. Taking that cash back while the
                // shares stay sold would leave the books wrong, so it is not reversed here.
                if (transaction.SaleAllocations.Any())
                {
                    TempData["Error"] =
                        "This transaction records the cash from a stock sale, so it cannot be reversed here " +
                        "(the shares would stay sold). No changes were made. You can reject this dispute.";
                    return RedirectToAction(nameof(Review), new { id, showAll });
                }

                // Some shares from this purchase were already sold (their sale history is first-in, first-out).
                // The supplied rules do not say whether an earlier sale should be undone or only the
                // unsold shares reversed, so a partial or cash-only reversal is blocked instead of guessing.
                if (purchase != null && purchase.SaleAllocations.Any())
                {
                    TempData["Error"] =
                        "Some shares from this stock purchase were already sold, so it cannot be reversed. " +
                        "The project rules do not say how to undo an earlier sale, so nothing was changed. " +
                        "You can reject this dispute.";
                    return RedirectToAction(nameof(Review), new { id, showAll });
                }
            }

            // An accepted or adjusted AMOUNT change is also blocked on stock-linked cash. Changing the
            // cash of a purchase (or of a sale) while the shares stay the same would leave the account
            // and the portfolio out of step with each other.
            if (changesTransaction && !reverseTransaction &&
                (purchase != null || transaction.SaleAllocations.Any()))
            {
                TempData["Error"] =
                    "This transaction is part of a stock purchase or sale, so its amount cannot be changed here " +
                    "(the shares would not change). No changes were made. You can reject this dispute, " +
                    "or the customer can ask for the purchase to be removed instead.";
                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            // An accepted removal reverses the original amount.
            // An amount correction needs a valid dollar amount.
            decimal? correction = decision == DisputeStatus.Adjusted
                ? adjustedAmount
                : dispute.CorrectAmount;

            if (changesTransaction && !reverseTransaction &&
                (!correction.HasValue ||
                 correction.Value <= 0 ||
                 correction.Value != Math.Round(correction.Value, 2) ||
                 correction.Value > 9999999999999999.99m))
            {
                TempData["Error"] =
                    "Enter a valid corrected amount above $0 with up to two decimal places.";
                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            // Transfers have two transaction records. Find the other
            // record before changing either account.
            Transaction? pairedTransfer = null;

            if (changesTransaction && transaction.TransactionType == TransactionType.Transfer)
            {
                if (!transaction.TransferID.HasValue)
                {
                    TempData["Error"] =
                        "This transfer does not have a pairing ID. No changes were made.";
                    return RedirectToAction(nameof(Review), new { id, showAll });
                }

                pairedTransfer = await _context.Transactions
                    .Include(t => t.Account)
                    .FirstOrDefaultAsync(t =>
                        t.TransferID == transaction.TransferID &&
                        t.TransactionType == TransactionType.Transfer &&
                        t.Account.UserID == transaction.Account.UserID &&
                        t.AccountID != transaction.AccountID);

                if (pairedTransfer == null || pairedTransfer.Status == TransactionStatus.Reversed)
                {
                    TempData["Error"] =
                        "The matching active transfer could not be found. No changes were made.";
                    return RedirectToAction(nameof(Review), new { id, showAll });
                }
            }

            string statusText = decision.ToString();

            // Rejection records the decision below without editing the transaction.
            if (changesTransaction)
            {
                decimal newAmount = reverseTransaction
                    ? transaction.Amount
                    : NormalizeAmount(
                        transaction.TransactionType,
                        correction!.Value,
                        transaction.Amount);

                ApplyCorrection(transaction, newAmount, reverseTransaction, statusText);

                // Both sides use the same amount, with opposite signs.
                if (pairedTransfer != null)
                {
                    ApplyCorrection(pairedTransfer, -newAmount, reverseTransaction, statusText);
                }
            }

            dispute.DisputeStatus = decision;

            if (decision == DisputeStatus.Adjusted)
            {
                dispute.AdjustedAmount = correction;
            }

            dispute.AdminComments = string.IsNullOrWhiteSpace(adminComments)
                ? null
                : adminComments.Trim();

            dispute.ResolvedByUserID = _userManager.GetUserId(User);

            try
            {
                await _context.SaveChangesAsync();
                await resolution.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await resolution.RollbackAsync();

                TempData["Error"] =
                    "This dispute could not be resolved. Please review it and try again.";

                return RedirectToAction(nameof(Review), new { id, showAll });
            }

            // When a stock purchase was reversed, tell the admin and the customer exactly what happened.
            // The reversal refunded the purchase cost to the account that paid. The shares left the portfolio
            // because their funding transaction is now Reversed. The separate purchase fee is not linked to
            // the purchase, so it was not refunded.
            string purchaseNote = "";

            if (reverseTransaction && purchase != null)
            {
                purchaseNote =
                    "The stock purchase was reversed: " + Math.Abs(transaction.Amount).ToString("C2") +
                    " was returned to " + transaction.Account.AccountName + " and " + purchase.Quantity +
                    " share" + (purchase.Quantity == 1 ? "" : "s") +
                    " were removed from the portfolio. The purchase fee was not refunded.";
            }

            // Email the customer after the decision and balance changes are saved.
            string customerName = String.IsNullOrWhiteSpace(dispute.SubmittedBy?.FirstName)
                ? "Customer"
                : dispute.SubmittedBy!.FirstName;

            // One plain sentence saying what the decision means for the transaction
            string decisionLine;

            if (decision == DisputeStatus.Rejected)
            {
                decisionLine = "We reviewed your request and made no changes to the transaction.";
            }
            else if (decision == DisputeStatus.Adjusted)
            {
                decisionLine = "The transaction amount was adjusted to " +
                    (dispute.AdjustedAmount ?? 0m).ToString("C2") + ".";
            }
            else if (reverseTransaction)
            {
                decisionLine = "The transaction was removed from your account, as you requested.";
            }
            else
            {
                decisionLine = "The transaction amount was changed to " +
                    Math.Abs(transaction.Amount).ToString("C2") + ", as you requested.";
            }

            string body =
                "Hello " + customerName + ",\n\n" +
                "Your dispute #" + dispute.DisputeID + " about transaction #" + transaction.TransactionID +
                " (" + transaction.TransactionType + ", " + transaction.TransactionDate.ToShortDateString() + ")" +
                " was " + statusText.ToLowerInvariant() + ".\n\n" + decisionLine;

            if (dispute.AdminComments != null)
            {
                body += "\n\nAdmin comments: " + dispute.AdminComments;
            }

            if (purchaseNote != "")
            {
                body += "\n\n" + purchaseNote;
            }

            body += "\n\nThank you for banking with Longhorn Bank & Trust.";

            await _email.SendAsync(
                dispute.SubmittedBy?.Email,
                "Dispute " + statusText.ToLowerInvariant(),
                body);

            TempData["Success"] =
                $"Dispute #{dispute.DisputeID} was {statusText.ToLowerInvariant()}." +
                (purchaseNote == "" ? "" : " " + purchaseNote);

            return RedirectToAction(nameof(Index), new { showAll });
        }

        // A reversal keeps the original record and removes its balance effect.
        // An amount correction replaces the original balance effect with the new one.
        private static void ApplyCorrection(
            Transaction transaction,
            decimal newAmount,
            bool reverse,
            string decision)
        {
            if (transaction.Status == TransactionStatus.Approved)
            {
                transaction.Account.Balance -= GetBalanceImpact(
                    transaction.TransactionType, transaction.Amount);

                if (!reverse)
                {
                    transaction.Account.Balance += GetBalanceImpact(
                        transaction.TransactionType, newAmount);
                }
            }

            if (reverse)
            {
                transaction.Status = TransactionStatus.Reversed;
            }
            else
            {
                // Correct the cash amount and keep any linked share records.
                transaction.Amount = newAmount;

                // A pending deposit adjusted by an admin is already reviewed.
                if (decision == nameof(DisputeStatus.Adjusted) &&
                    transaction.TransactionType == TransactionType.Deposit &&
                    transaction.Status == TransactionStatus.Pending)
                {
                    transaction.Status = TransactionStatus.Approved;
                    transaction.Account.Balance += newAmount;
                }
            }

            // Only the LATEST dispute label is kept (Q&A 79). An older "Dispute Adjusted:" or
            // "Dispute Accepted:" label is removed first, so labels never pile up.
            string description = Regex.Replace(
                transaction.Description ?? "",
                @"^Dispute (Accepted|Adjusted|Rejected):\s*",
                "",
                RegexOptions.IgnoreCase);

            transaction.Description = ("Dispute " + decision + ": " + description).TrimEnd();
        }

        // Preserve the direction of a transfer when its amount changes.
        private static decimal NormalizeAmount(
            TransactionType type,
            decimal submittedAmount,
            decimal originalAmount)
        {
            decimal magnitude = Math.Abs(submittedAmount);

            if (type == TransactionType.Transfer)
            {
                return originalAmount < 0 ? -magnitude : magnitude;
            }

            return magnitude;
        }

        // Calculate the signed effect of a transaction on the account balance.
        private static decimal GetBalanceImpact(
            TransactionType type,
            decimal amount)
        {
            return type switch
            {
                TransactionType.Deposit => amount,
                TransactionType.Bonus => amount,
                TransactionType.Withdraw => -Math.Abs(amount),
                TransactionType.Fee => -Math.Abs(amount),
                TransactionType.Transfer => amount,
                _ => 0m
            };
        }
    }
}