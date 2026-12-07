
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Utilities;
using LonghornBank.Services;

namespace LonghornBank.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CustomerDisputesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IGeminiService _geminiService;

        public CustomerDisputesController(
            AppDbContext context,
            UserManager<AppUser> userManager,
            IGeminiService geminiService)
        {
            _context = context;
            _userManager = userManager;
            _geminiService = geminiService;
        }

        // ==========================================
        // STEP 1: SHOW THE DISPUTE FORM
        // ==========================================

        [HttpGet]
        public IActionResult Create(int? transactionId)
        {
            if (transactionId == null)
            {
                return NotFound();
            }

            Transaction? transaction = LoadTransaction(transactionId.Value);

            if (transaction == null)
            {
                return NotFound();
            }

            if (transaction.Account.UserID != _userManager.GetUserId(User))
            {
                return Forbid();
            }

            string? blockReason = DisputeRules.GetBlockReason(transaction.Disputes);

            if (blockReason != null)
            {
                TempData["ErrorMessage"] = blockReason;
                return RedirectToAction("Details", "Transactions",
                    new { id = transaction.TransactionID });
            }

            CreateDisputeViewModel model = new CreateDisputeViewModel();
            FillTransactionSummary(model, transaction);

            return View(model);
        }

        // ==========================================
        // STEP 2: GENERATE AN AI DRAFT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateDraft(
            int transactionId,
            string? aiExplanation)
        {
            // Reload the transaction from the database.
            // Never trust transaction information sent by the browser.
            Transaction? transaction = LoadTransaction(transactionId);

            if (transaction == null)
            {
                return NotFound();
            }

            // Make sure the logged-in customer owns this transaction.
            string? userID = _userManager.GetUserId(User);

            if (transaction.Account.UserID != userID)
            {
                return Forbid();
            }

            // Make sure this transaction is still eligible for a dispute.
            string? blockReason = DisputeRules.GetBlockReason(transaction.Disputes);

            if (blockReason != null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = blockReason
                });
            }

            // The explanation is optional, but cannot exceed 1,000 characters.
            if (aiExplanation != null && aiExplanation.Length > 1000)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Please keep your explanation under 1,000 characters."
                });
            }

            // Only send relevant transaction facts and the customer's explanation.
            // Do not send account numbers or other unnecessary personal information.
            string prompt = $"""
                You are helping a bank customer write a draft explanation
                for a transaction dispute.

                Use only the facts provided below.
                Do not invent events, dates, amounts, conversations, or details.
                Do not make decisions about whether the dispute is valid.
                Write in the customer's first person.
                Use a clear, professional, natural tone.
                Keep the draft concise and under 1,000 characters.
                Return only the suggested dispute comments.

                Transaction information:
                Transaction type: {transaction.TransactionType}
                Transaction date: {transaction.TransactionDate:MMMM d, yyyy}
                Transaction amount: {transaction.Amount:C2}
                Transaction description: {transaction.Description}

                Customer's explanation:
                {aiExplanation ?? "No additional explanation provided."}
                """;

            try
            {
                string draft = await _geminiService.GetResponseAsync(prompt);

                return Json(new
                {
                    success = true,
                    draft = draft.Trim()
                });
            }
            catch (Exception ex)
            {
                // Print the technical error in the terminal for debugging.
                // Never print or expose the API key.
                Console.WriteLine("==========================================");
                Console.WriteLine("GEMINI ERROR:");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("==========================================");

                // Keep the customer-facing error message generic.
                return StatusCode(503, new
                {
                    success = false,
                    message = "The AI writing assistant is temporarily unavailable. Please write your comments manually."
                });
            }
        }

        // ==========================================
        // STEP 3: SAVE THE DISPUTE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateDisputeViewModel model)
        {
            Transaction? transaction = LoadTransaction(model.TransactionID);

            if (transaction == null)
            {
                return NotFound();
            }

            string? userID = _userManager.GetUserId(User);

            if (transaction.Account.UserID != userID)
            {
                return Forbid();
            }

            string? blockReason = DisputeRules.GetBlockReason(transaction.Disputes);

            if (blockReason != null)
            {
                TempData["ErrorMessage"] = blockReason;
                return RedirectToAction("Details", "Transactions",
                    new { id = transaction.TransactionID });
            }

            if (ModelState.IsValid == false)
            {
                FillTransactionSummary(model, transaction);
                return View(model);
            }

            // Create the dispute. The status ALWAYS starts as "Submitted".
            Dispute dispute = new Dispute();
            dispute.TransactionID = transaction.TransactionID;
            dispute.SubmittedByUserID = userID!;
            dispute.CustomerComments = model.CustomerComments!.Trim();
            dispute.CorrectAmount = model.CorrectAmount!.Value;
            dispute.DeleteRequested = model.DeleteRequested;
            dispute.DisputeStatus = DisputeStatus.Submitted;

            // ResolvedByUserID, AdminComments, and AdjustedAmount stay empty
            // until an admin resolves it.

            _context.Disputes.Add(dispute);
            _context.SaveChanges();

            TempData["SuccessMessage"] =
                "Your dispute was submitted. Its status is Submitted. " +
                "An admin will review it, and you will see the decision here.";

            return RedirectToAction("Details", "Transactions",
                new { id = transaction.TransactionID });
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private Transaction? LoadTransaction(int transactionID)
        {
            return _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Disputes)
                .FirstOrDefault(t => t.TransactionID == transactionID);
        }

        private void FillTransactionSummary(
            CreateDisputeViewModel model,
            Transaction transaction)
        {
            model.TransactionID = transaction.TransactionID;
            model.TransactionType = transaction.TransactionType;
            model.TransactionDate = transaction.TransactionDate;
            model.Amount = transaction.Amount;
            model.Description = transaction.Description;
            model.AccountName = transaction.Account.AccountName;

            model.AccountNumberMasked =
                "XXXXXX" + transaction.Account.AccountNumber.ToString().Substring(6);
        }
    }
}
