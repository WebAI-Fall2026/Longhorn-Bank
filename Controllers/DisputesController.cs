using System.Data;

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
        public async Task<IActionResult> Index()
        {
            List<Dispute> disputes = await _context.Disputes
                .Include(d => d.SubmittedBy)
                .Include(d => d.ResolvedBy)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.Account)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.StockPurchase)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.SaleAllocations)
                .OrderBy(d => d.DisputeStatus)
                .ThenBy(d => d.DisputeID)
                .ToListAsync();

            return View(disputes);
        }

        // Save an admin's decision on a submitted dispute.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(
            int id,
            DisputeStatus decision,
            string? adminComments,
            decimal? adjustedAmount)
        {
            // Only Accept, Reject, and Adjust are valid decisions.
            if (decision != DisputeStatus.Accepted &&
                decision != DisputeStatus.Rejected &&
                decision != DisputeStatus.Adjusted)
            {
                TempData["Error"] = "Please choose Accept, Reject, or Adjust.";
                return RedirectToAction(nameof(Index));
            }

            // Save the dispute decision and any balance changes together.
            await using var resolution = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            Dispute? dispute = await _context.Disputes
                .Include(d => d.SubmittedBy)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.Account)
                .FirstOrDefaultAsync(d => d.DisputeID == id);

            if (dispute == null)
            {
                TempData["Error"] = "That dispute could not be found.";
                return RedirectToAction(nameof(Index));
            }

            // A decision can only be saved while the dispute is still submitted.
            if (dispute.DisputeStatus != DisputeStatus.Submitted)
            {
                TempData["Error"] = "This dispute has already been resolved.";
                return RedirectToAction(nameof(Index));
            }

            Transaction transaction = dispute.Transaction;

            bool changesTransaction = decision != DisputeStatus.Rejected;
            bool reverseTransaction =
                decision == DisputeStatus.Accepted && dispute.DeleteRequested == true;

            if (changesTransaction && transaction.Status == TransactionStatus.Reversed)
            {
                TempData["Error"] = "That transaction has already been reversed.";
                return RedirectToAction(nameof(Index));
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
                return RedirectToAction(nameof(Index));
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
                    return RedirectToAction(nameof(Index));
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
                    return RedirectToAction(nameof(Index));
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

                return RedirectToAction(nameof(Index));
            }

            // Email the customer after the decision and balance changes are saved.
            string body = $"Your dispute #{dispute.DisputeID} was {statusText.ToLowerInvariant()}.";

            if (dispute.AdminComments != null)
            {
                body += "\n\nAdmin comments: " + dispute.AdminComments;
            }

            await _email.SendAsync(
                dispute.SubmittedBy?.Email,
                "Dispute " + statusText.ToLowerInvariant(),
                body);

            TempData["Success"] =
                $"Dispute #{dispute.DisputeID} was {statusText.ToLowerInvariant()}.";

            return RedirectToAction(nameof(Index));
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

            string prefix = $"Dispute {decision}: ";

            if (transaction.Description?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) != true)
            {
                transaction.Description = (prefix + transaction.Description).TrimEnd();
            }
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