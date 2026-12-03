
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DisputesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DisputesController(
            AppDbContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Admin dispute list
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

        // Admin resolves a dispute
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
                TempData["Error"] =
                    "Please choose Accept, Reject, or Adjust.";

                return RedirectToAction(nameof(Index));
            }

            Dispute? dispute = await _context.Disputes
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.Account)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.StockPurchase)
                .Include(d => d.Transaction)
                    .ThenInclude(t => t.SaleAllocations)
                .FirstOrDefaultAsync(d => d.DisputeID == id);

            if (dispute == null)
            {
                TempData["Error"] = "That dispute could not be found.";
                return RedirectToAction(nameof(Index));
            }

            // Do not allow a resolved dispute to be resolved again.
            if (dispute.DisputeStatus != DisputeStatus.Submitted)
            {
                TempData["Error"] =
                    "This dispute has already been resolved.";

                return RedirectToAction(nameof(Index));
            }

            Transaction transaction = dispute.Transaction;

            // A deletion request needs its own deletion workflow.
            // Do not delete a transaction or related records here.
            if (dispute.DeleteRequested == true &&
                decision == DisputeStatus.Accepted)
            {
                TempData["Error"] =
                    $"Dispute #{dispute.DisputeID} requests deletion. " +
                    "Deletion is not handled by this form. " +
                    "Please reject it or use the project's deletion process.";

                return RedirectToAction(nameof(Index));
            }

            // The customer-provided corrected amount must be positive.
            if (decision == DisputeStatus.Accepted &&
                dispute.CorrectAmount <= 0)
            {
                TempData["Error"] =
                    "The customer's corrected amount must be greater than $0.";

                return RedirectToAction(nameof(Index));
            }

            // Adjust requires an amount entered by the Admin.
            if (decision == DisputeStatus.Adjusted &&
                (!adjustedAmount.HasValue ||
                 adjustedAmount.Value <= 0))
            {
                TempData["Error"] =
                    "Enter an adjusted amount greater than $0.";

                return RedirectToAction(nameof(Index));
            }

            // Avoid changing an investment transaction's amount without
            // also updating the related investment records.
            bool hasInvestmentRecords =
                transaction.StockPurchase != null ||
                transaction.SaleAllocations.Any();

            if (hasInvestmentRecords &&
                (decision == DisputeStatus.Accepted ||
                 decision == DisputeStatus.Adjusted))
            {
                TempData["Error"] =
                    "This transaction is connected to an investment record. " +
                    "Its amount cannot safely be changed from this screen yet.";

                return RedirectToAction(nameof(Index));
            }

            // Transfers have two transaction rows. Update both together.
            Transaction? pairedTransfer = null;

            if (transaction.TransactionType ==
                TransactionType.Transfer)
            {
                if (!transaction.TransferID.HasValue)
                {
                    TempData["Error"] =
                        "This transfer does not have a pairing ID. " +
                        "No changes were made.";

                    return RedirectToAction(nameof(Index));
                }

                pairedTransfer = await _context.Transactions
                    .Include(t => t.Account)
                    .FirstOrDefaultAsync(t =>
                        t.TransferID == transaction.TransferID &&
                        t.TransactionID != transaction.TransactionID);

                if (pairedTransfer == null)
                {
                    TempData["Error"] =
                        "The matching transfer could not be found. " +
                        "No changes were made.";

                    return RedirectToAction(nameof(Index));
                }
            }

            decimal oldAmount = transaction.Amount;
            decimal newAmount = oldAmount;

            // ACCEPT: use the customer's corrected amount.
            if (decision == DisputeStatus.Accepted)
            {
                newAmount = NormalizeAmount(
                    transaction.TransactionType,
                    dispute.CorrectAmount,
                    oldAmount);
            }

            // ADJUST: use the amount entered by the Admin.
            if (decision == DisputeStatus.Adjusted)
            {
                newAmount = NormalizeAmount(
                    transaction.TransactionType,
                    adjustedAmount!.Value,
                    oldAmount);

                dispute.AdjustedAmount =
                    Math.Abs(adjustedAmount.Value);
            }

            // Rejected disputes do not change the transaction amount.
            if (decision == DisputeStatus.Accepted ||
                decision == DisputeStatus.Adjusted)
            {
                // Only approved transactions affect the stored balance.
                if (transaction.Status ==
                    TransactionStatus.Approved)
                {
                    transaction.Account.Balance +=
                        GetBalanceImpact(
                            transaction.TransactionType,
                            newAmount)
                        -
                        GetBalanceImpact(
                            transaction.TransactionType,
                            oldAmount);
                }

                transaction.Amount = newAmount;

                // Keep the paired transfer row balanced.
                if (pairedTransfer != null)
                {
                    decimal pairedOldAmount =
                        pairedTransfer.Amount;

                    decimal pairedNewAmount = -newAmount;

                    if (pairedTransfer.Status ==
                        TransactionStatus.Approved)
                    {
                        pairedTransfer.Account.Balance +=
                            GetBalanceImpact(
                                pairedTransfer.TransactionType,
                                pairedNewAmount)
                            -
                            GetBalanceImpact(
                                pairedTransfer.TransactionType,
                                pairedOldAmount);
                    }

                    pairedTransfer.Amount = pairedNewAmount;
                }
            }

            // Save the dispute resolution details.
            dispute.DisputeStatus = decision;

            dispute.AdminComments =
                string.IsNullOrWhiteSpace(adminComments)
                    ? null
                    : adminComments.Trim();

            dispute.ResolvedByUserID =
                _userManager.GetUserId(User);

            // Add the resolution to the transaction description.
            string statusText = decision.ToString();
            string prefix = $"Dispute {statusText}: ";

            if (string.IsNullOrWhiteSpace(transaction.Description))
            {
                transaction.Description = prefix;
            }
            else if (!transaction.Description.StartsWith(
                         prefix,
                         StringComparison.OrdinalIgnoreCase))
            {
                transaction.Description =
                    prefix + transaction.Description;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Dispute #{dispute.DisputeID} was " +
                $"{statusText.ToLowerInvariant()}.";

            return RedirectToAction(nameof(Index));
        }

        // Preserve the transaction's direction and normalize
        // non-transfer amounts to a positive magnitude.
        private static decimal NormalizeAmount(
            TransactionType type,
            decimal submittedAmount,
            decimal originalAmount)
        {
            decimal magnitude = Math.Abs(submittedAmount);

            if (type == TransactionType.Transfer)
            {
                return originalAmount < 0
                    ? -magnitude
                    : magnitude;
            }

            return magnitude;
        }

        // Calculate how much a transaction contributes to
        // the account balance.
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
