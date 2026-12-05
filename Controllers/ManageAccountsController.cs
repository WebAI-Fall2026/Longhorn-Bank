using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // The admin page for ACTIVATING and DEACTIVATING bank accounts.
    // Project rules: only admins can change an account's active/inactive setting, an admin can do it
    // for any reason, and a customer can never re-activate an account an admin deactivated
    // (there is no customer page for it at all). Accounts are never deleted, only deactivated.
    // [Authorize(Roles = "Admin")] keeps everyone else out.
    [Authorize(Roles = "Admin")]
    public class ManageAccountsController : Controller
    {
        private readonly AppDbContext _context;

        public ManageAccountsController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // THE ACCOUNT LIST (search + status filter)
        // ==========================================

        // GET: ManageAccounts?search=checking&status=inactive
        [HttpGet]
        public IActionResult Index(string? search, string? status)
        {
            IQueryable<Account> query = _context.Accounts.Include(a => a.User);

            int totalAccounts = query.Count();

            // Optional filter: only active or only inactive accounts
            if (status == "active")
            {
                query = query.Where(a => a.IsActive);
            }
            else if (status == "inactive")
            {
                query = query.Where(a => a.IsActive == false);
            }

            // Optional search: matches the account name, the account number, or the owner's email
            if (String.IsNullOrWhiteSpace(search) == false)
            {
                string term = search.Trim();

                query = query.Where(a => a.AccountName.Contains(term) ||
                                         a.AccountNumber.ToString().Contains(term) ||
                                         (a.User.Email != null && a.User.Email.Contains(term)));
            }

            List<Account> accounts = query.OrderBy(a => a.AccountNumber).ToList();

            ViewData["Search"] = search;
            ViewData["Status"] = status;
            ViewData["TotalAccounts"] = totalAccounts;

            return View(accounts);
        }

        // ==========================================
        // ACTIVATE OR DEACTIVATE ONE ACCOUNT
        // ==========================================

        // POST: ManageAccounts/SetStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetStatus(int id, bool activate)
        {
            Account? account = _context.Accounts.FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // An investment account that has not been APPROVED must not be switched on here, or this
            // page would skip the approval step. Approving it (on the dashboard) activates it.
            if (activate && account.AccountType == AccountType.Investment &&
                account.ApprovalStatus != ApprovalStatus.Approved)
            {
                TempData["ErrorMessage"] = "This investment account has not been approved yet. " +
                    "Approve it from the dashboard first; approving it also activates it.";
                return RedirectToAction(nameof(Index));
            }

            account.IsActive = activate;
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Account " + account.AccountName + " was " +
                (activate ? "activated." : "deactivated.");

            return RedirectToAction(nameof(Index));
        }
    }
}
