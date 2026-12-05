using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Utilities;

namespace LonghornBank.Controllers
{
    // The CUSTOMER side of disputes: a customer files a dispute about one of their own transactions.
    // (The admin side, where disputes are reviewed and resolved, is DisputesController.)
    //
    // [Authorize(Roles = "Customer")] means ONLY logged-in customers can use anything in this
    // controller. Employees and admins are blocked, which matches the project rule that employees
    // can view transaction details but cannot dispute.
    [Authorize(Roles = "Customer")]
    public class CustomerDisputesController : Controller
    {
        // _context is our connection to the database; _userManager tells us who is logged in.
        // ASP.NET gives us both automatically (dependency injection).
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public CustomerDisputesController(AppDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // STEP 1: SHOW THE DISPUTE FORM
        // ==========================================

        // GET: CustomerDisputes/Create?transactionId=5
        [HttpGet]
        public IActionResult Create(int? transactionId)
        {
            // We cannot dispute "nothing", so a missing ID is a 404 (page not found)
            if (transactionId == null)
            {
                return NotFound();
            }

            // Load the transaction, its account, and any disputes already filed on it
            Transaction? transaction = LoadTransaction(transactionId.Value);

            if (transaction == null)
            {
                return NotFound();
            }

            // SECURITY: a customer may only dispute THEIR OWN transactions.
            // Forbid() sends the user to the "access denied" page.
            if (transaction.Account.UserID != _userManager.GetUserId(User))
            {
                return Forbid();
            }

            // Check the dispute rule (accepted before? one already waiting?)
            string? blockReason = DisputeRules.GetBlockReason(transaction.Disputes);

            if (blockReason != null)
            {
                // Show the reason on the details page instead of the form
                TempData["ErrorMessage"] = blockReason;
                return RedirectToAction("Details", "Transactions", new { id = transaction.TransactionID });
            }

            // Build the ViewModel for the page: the summary is filled in, the three fields start empty
            CreateDisputeViewModel model = new CreateDisputeViewModel();
            FillTransactionSummary(model, transaction);

            return View(model);
        }

        // ==========================================
        // STEP 2: SAVE THE DISPUTE
        // ==========================================

        // POST: CustomerDisputes/Create
        // [ValidateAntiForgeryToken] checks the hidden security token that the form includes,
        // which stops other websites from submitting this form on the customer's behalf.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateDisputeViewModel model)
        {
            // Everything below is checked AGAIN on the server, even though the page also checks it
            // in the browser. A browser check can be skipped; the server check cannot.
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
                return RedirectToAction("Details", "Transactions", new { id = transaction.TransactionID });
            }

            // Did the customer fill in all three required fields correctly?
            // (ModelState holds the results of the [Required]/[Range] rules in the ViewModel.)
            if (ModelState.IsValid == false)
            {
                // Put the summary back (it is not part of the posted form) and show the form again.
                // The customer's typed answers are kept in the model, so nothing is lost.
                FillTransactionSummary(model, transaction);
                return View(model);
            }

            // Create the dispute. The status ALWAYS starts as "Submitted".
            Dispute dispute = new Dispute();
            dispute.TransactionID = transaction.TransactionID;
            dispute.SubmittedByUserID = userID!;               // who filed it
            dispute.CustomerComments = model.CustomerComments!.Trim();
            dispute.CorrectAmount = model.CorrectAmount!.Value;
            dispute.DeleteRequested = model.DeleteRequested;
            dispute.DisputeStatus = DisputeStatus.Submitted;
            // ResolvedByUserID, AdminComments, and AdjustedAmount stay empty until an admin resolves it.

            _context.Disputes.Add(dispute);
            _context.SaveChanges();

            // "Sending a message to all admins" works because the admin dispute page lists every
            // dispute whose status is Submitted. (The admin home page will also show a count.)
            TempData["SuccessMessage"] =
                "Your dispute was submitted. Its status is Submitted. " +
                "An admin will review it, and you will see the decision here.";

            // Go back to the transaction details page, which now shows the dispute
            return RedirectToAction("Details", "Transactions", new { id = transaction.TransactionID });
        }

        // ==========================================
        // HELPER METHODS (private: only used inside this controller)
        // ==========================================

        // Gets one transaction together with its account and its disputes
        private Transaction? LoadTransaction(int transactionID)
        {
            return _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Disputes)
                .FirstOrDefault(t => t.TransactionID == transactionID);
        }

        // Copies the display-only transaction details into the ViewModel
        private void FillTransactionSummary(CreateDisputeViewModel model, Transaction transaction)
        {
            model.TransactionID = transaction.TransactionID;
            model.TransactionType = transaction.TransactionType;
            model.TransactionDate = transaction.TransactionDate;
            model.Amount = transaction.Amount;
            model.Description = transaction.Description;
            model.AccountName = transaction.Account.AccountName;

            // Only the last four digits of the account number are shown to customers
            model.AccountNumberMasked =
                "XXXXXX" + transaction.Account.AccountNumber.ToString().Substring(6);
        }
    }
}
