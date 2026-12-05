using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // The home page for staff. Employees and admins are sent here after they log in.
    // [Authorize(Roles = "Employee,Admin")] keeps customers out completely.
    [Authorize(Roles = "Employee,Admin")]
    public class DashboardController : Controller
    {
        // _context is our connection to the database (ASP.NET provides it automatically)
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // THE DASHBOARD
        // ==========================================

        // GET: Dashboard
        [HttpGet]
        public IActionResult Index()
        {
            DashboardViewModel model = new DashboardViewModel();

            // Only admins handle approvals and disputes, so only admins need these counts
            if (User.IsInRole("Admin"))
            {
                // Deposits of $5,000 or more wait here until an admin approves or rejects them
                model.PendingDepositCount = _context.Transactions.Count(t =>
                    t.TransactionType == TransactionType.Deposit &&
                    t.Status == TransactionStatus.Pending);

                // Disputes a customer submitted that an admin has not answered yet
                model.OpenDisputeCount = _context.Disputes.Count(d =>
                    d.DisputeStatus == DisputeStatus.Submitted);

                // Investment accounts customers applied for that still need approval
                model.PendingInvestmentAccountCount = _context.Accounts.Count(a =>
                    a.AccountType == AccountType.Investment &&
                    a.ApprovalStatus == ApprovalStatus.Pending);
            }

            return View(model);
        }

        // ==========================================
        // THE "APPROVE DEPOSITS" SCREEN (admins only)
        // ==========================================

        // Lists every deposit waiting for approval. The Approve and Reject buttons on this page
        // call the ApproveDeposit and RejectDeposit actions that already exist in TransactionsController.
        // GET: Dashboard/PendingDeposits
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult PendingDeposits()
        {
            List<Transaction> pendingDeposits = _context.Transactions
                .Include(t => t.Account)
                    .ThenInclude(a => a.User)       // so we can show whose deposit it is
                .Where(t => t.TransactionType == TransactionType.Deposit &&
                            t.Status == TransactionStatus.Pending)
                .OrderBy(t => t.TransactionDate)    // oldest first
                .ThenBy(t => t.TransactionID)
                .ToList();

            return View(pendingDeposits);
        }
    }
}
