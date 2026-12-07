
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Data;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;

namespace LonghornBank.Controllers
{
    // Only authenticated customers, employees, and admins
    // can access the Accounts controller
    [Authorize(Roles = "Customer,Employee,Admin")]
    public class AccountsController : Controller
    {
        // Connection to the database
        private readonly AppDbContext _context;

        // UserManager retrieves information about Identity users
        private readonly UserManager<AppUser> _userManager;

        // Constructor: dependency injection
        // The service this controller uses to send account emails.
        private readonly IBankEmailSender _email;
        public AccountsController(
            AppDbContext context,
            UserManager<AppUser> userManager,
            IBankEmailSender email)
        {
            _context = context;
            _userManager = userManager;
            _email = email;
        }

        // ==========================================
        // PART 1: DISPLAY BANK ACCOUNTS
        // ==========================================

        // GET: Accounts/Index
        public IActionResult Index()
        {
            List<Account> accounts;

            // Customers can only view their own accounts
            if (User.IsInRole("Customer"))
            {
                string? userID = _userManager.GetUserId(User);

                accounts = _context.Accounts
                    .Include(a => a.User)
                    .Include(a => a.ApprovedBy)
                    .Where(a => a.UserID == userID)
                    .OrderBy(a => a.AccountNumber)
                    .ToList();

                // Customers without accounts must apply first
                if (accounts.Count == 0)
                {
                    AppUser? customer = _context.Users
                        .FirstOrDefault(u => u.Id == userID);

                    if (customer != null && customer.IsActive)
                    {
                        return RedirectToAction("Apply");
                    }
                }
            }
            else
            {
                // Employees and admins can view all accounts
                accounts = _context.Accounts
                    .Include(a => a.User)
                    .Include(a => a.ApprovedBy)
                    .OrderBy(a => a.AccountNumber)
                    .ToList();
            }

            return View(accounts);
        }

        // ==========================================
        // PART 2: ACCOUNT DETAILS
        // ==========================================

        // GET: Accounts/Details/5
        public IActionResult Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Account? account = _context.Accounts
                .Include(a => a.User)
                .Include(a => a.ApprovedBy)
                .Include(a => a.Transactions)
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // Customers cannot view another customer's account
            if (User.IsInRole("Customer"))
            {
                string? userID = _userManager.GetUserId(User);

                if (account.UserID != userID)
                {
                    return Forbid();
                }
            }

            return View(account);
        }

        // ==========================================
        // PART 3: RENAME AN ACCOUNT
        // ==========================================

        // GET: Accounts/Rename/5
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public IActionResult Rename(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Account? account = _context.Accounts
                .Include(a => a.User)
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            string? userID = _userManager.GetUserId(User);

            // Customers can only rename their own accounts
            if (account.UserID != userID)
            {
                return Forbid();
            }

            // Both the customer and account must be active
            if (account.User.IsActive == false ||
                account.IsActive == false)
            {
                return Forbid();
            }

            return View(account);
        }

        // POST: Accounts/Rename
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public IActionResult Rename(int id, string AccountName)
        {
            Account? account = _context.Accounts
                .Include(a => a.User)
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            string? userID = _userManager.GetUserId(User);

            // Customers cannot modify another user's account
            if (account.UserID != userID)
            {
                return Forbid();
            }

            // Inactive customers or accounts cannot be renamed
            if (account.User.IsActive == false ||
                account.IsActive == false)
            {
                return Forbid();
            }

            if (String.IsNullOrWhiteSpace(AccountName))
            {
                ModelState.AddModelError(
                    "AccountName",
                    "Please enter an account name.");

                return View(account);
            }

            // Update only the account name
            account.AccountName = AccountName.Trim();

            _context.SaveChanges();

            TempData["SuccessMessage"] =
                "Your account name has been updated.";

            return RedirectToAction("Index");
        }

        // ==========================================
        // PART 4: APPLY FOR A NEW BANK ACCOUNT
        // ==========================================

        // GET: Accounts/Apply
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Apply()
        {
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Disabled customers cannot open new accounts
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            return View();
        }

        // POST: Accounts/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Apply(
            ApplyAccountViewModel model)
        {
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Disabled customers cannot open new accounts
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            AccountType accountType = model.AccountType!.Value;
            decimal initialDeposit = model.InitialDeposit!.Value;

            // Validate the selected account type
            if (Enum.IsDefined(typeof(AccountType), accountType)
                == false)
            {
                ModelState.AddModelError(
                    "AccountType",
                    "Please select a valid account type.");

                return View(model);
            }

            // Deposits cannot be negative
            if (initialDeposit < 0)
            {
                ModelState.AddModelError(
                    "InitialDeposit",
                    "The initial deposit cannot be negative.");

                return View(model);
            }

            // Money cannot have more than two decimal places
            if (initialDeposit != Math.Round(initialDeposit, 2))
            {
                ModelState.AddModelError(
                    "InitialDeposit",
                    "Please enter an amount with no more than " +
                    "two decimal places.");

                return View(model);
            }

            // ==========================================
            // IRA ACCOUNT REQUIREMENTS
            // ==========================================

            if (accountType == AccountType.IRA)
            {
                // Customers must be younger than 70
                // to contribute money to an IRA
                if (initialDeposit > 0 &&
                    (customer.Birthday == null ||
                    customer.Birthday.Value.AddYears(71)
                        <= DateTime.Today))
                {
                    ModelState.AddModelError(
                        "InitialDeposit",
                        "You must be 70 or younger " +
                        "to contribute to an IRA.");

                    return View(model);
                }

                // Exactly $5,000 is the maximum contribution to an IRA, with usual deposit approval.
                if (initialDeposit > 5000)
                {
                    ModelState.AddModelError(
                        "InitialDeposit",
                        "The maximum IRA contribution is $5,000. " +
                        "Please reduce your deposit.");

                    return View(model);
                }
            }

            // ==========================================
            // INVESTMENT ACCOUNT REQUIREMENTS
            // ==========================================

            // Investment accounts begin with zero balance
            // while awaiting approval
            if (accountType == AccountType.Investment &&
                initialDeposit != 0)
            {
                ModelState.AddModelError(
                    "InitialDeposit",
                    "Please enter $0 when applying " +
                    "for an investment account.");

                return View(model);
            }

            // ==========================================
            // CREATE THE ACCOUNT
            // ==========================================

            // Save account and initial deposit together
            // Serializable helps prevent duplicate numbers
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            try
            {
                List<Account> existingAccounts =
                    _context.Accounts
                        .Where(a => a.UserID == customer.Id)
                        .ToList();

                // Customers can only have one IRA
                if (accountType == AccountType.IRA &&
                    existingAccounts.Any(a =>
                        a.AccountType == AccountType.IRA))
                {
                    ModelState.AddModelError(
                        "AccountType",
                        "You already have an IRA account.");

                    return View(model);
                }

                // Customers can only have one investment account
                if (accountType == AccountType.Investment &&
                    existingAccounts.Any(a =>
                        a.AccountType == AccountType.Investment))
                {
                    ModelState.AddModelError(
                        "AccountType",
                        "You already have an investment account.");

                    return View(model);
                }

                Account newAccount = new Account();

                // Assign account to the logged-in customer
                newAccount.UserID = customer.Id;
                newAccount.AccountType = accountType;
                newAccount.IsActive = true;

                // ==========================================
                // GENERATE THE ACCOUNT NUMBER
                // ==========================================

                if (_context.Accounts.Any())
                {
                    newAccount.AccountNumber =
                        _context.Accounts.Max(a => a.AccountNumber) + 1;
                }
                else
                {
                    newAccount.AccountNumber = 2290000001;
                }

                // ==========================================
                // ASSIGN THE DEFAULT ACCOUNT NAME
                // ==========================================

                if (accountType == AccountType.Checking)
                {
                    newAccount.AccountName = "Longhorn Checking";
                }
                else if (accountType == AccountType.Savings)
                {
                    newAccount.AccountName = "Longhorn Savings";
                }
                else if (accountType == AccountType.IRA)
                {
                    newAccount.AccountName = "Longhorn IRA";
                }
                else
                {
                    newAccount.AccountName = "Longhorn Investment";
                }

                // Investment accounts require approval
                if (accountType == AccountType.Investment)
                {
                    newAccount.ApprovalStatus =
                        ApprovalStatus.Pending;

                    newAccount.IsActive = false;
                }

                // ==========================================
                // CALCULATE THE STARTING BALANCE
                // ==========================================

                // Deposits greater than $5,000 require approval
                // Pending deposits are not available to spend
                if (initialDeposit >= 5000)
                {
                    newAccount.Balance = 0;
                }
                else
                {
                    newAccount.Balance = initialDeposit;
                }

                _context.Accounts.Add(newAccount);

                // ==========================================
                // CREATE THE INITIAL DEPOSIT TRANSACTION
                // ==========================================

                if (initialDeposit > 0)
                {
                    Transaction deposit = new Transaction();

                    // Connect the deposit to the new account
                    deposit.Account = newAccount;

                    deposit.TransactionType =
                        TransactionType.Deposit;

                    deposit.TransactionDate = DateTime.Today;
                    deposit.Amount = initialDeposit;
                    deposit.Description = "Initial Deposit";

                    // Large deposits require admin approval
                    if (initialDeposit >= 5000)
                    {
                        deposit.Status =
                            TransactionStatus.Pending;
                    }
                    else
                    {
                        deposit.Status =
                            TransactionStatus.Approved;
                    }

                    _context.Transactions.Add(deposit);
                }

                // Save account and initial deposit
                _context.SaveChanges();

                dbTransaction.Commit();

                // Send the confirmation after the account has been saved.
                // Use only the last four digits of the account number in the email.
                string accountEnding = newAccount.AccountNumber.ToString()[^4..];

                string accountMessage = accountType == AccountType.Investment
                    ? $"Your application for an investment account ending in {accountEnding} is awaiting approval."
                    : $"Your new Longhorn Bank account ending in {accountEnding} has been created.";

                await _email.SendAsync(customer.Email, "New account", accountMessage);
                // ==========================================
                // DISPLAY A CONFIRMATION MESSAGE
                // ==========================================

                if (accountType == AccountType.Investment)
                {
                    TempData["SuccessMessage"] =
                        "Your investment account application " +
                        "is awaiting approval.";
                }
                else if (initialDeposit >= 5000)
                {
                    TempData["SuccessMessage"] =
                        "Your account has been created. " +
                        "Your initial deposit is awaiting " +
                        "admin approval.";
                }
                else
                {
                    TempData["SuccessMessage"] =
                        "Your new account has been " +
                        "created successfully.";
                }

                return RedirectToAction("Index");
            }
            catch (DbUpdateException)
            {
                // Undo database changes if saving fails
                dbTransaction.Rollback();

                ModelState.AddModelError(
                    "",
                    "The account could not be created. " +
                    "Please try again.");

                return View(model);
            }
        }

        // ==========================================
        // PART 5: APPROVE AN INVESTMENT ACCOUNT
        // ==========================================

        // POST: Accounts/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Approve(int id)
        {
            Account? account = _context.Accounts
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // Only pending investment accounts can be approved
            if (account.AccountType != AccountType.Investment ||
                account.ApprovalStatus != ApprovalStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This account is not awaiting approval.";

                return RedirectToAction("Index");
            }

            account.ApprovalStatus = ApprovalStatus.Approved;
            account.IsActive = true;

            // Record the admin who approved the account
            account.ApprovedByUserID =
                _userManager.GetUserId(User);

            _context.SaveChanges();

            TempData["SuccessMessage"] =
                "The investment account has been approved.";

            return RedirectToAction("Index");
        }

        // ==========================================
        // PART 6: REJECT AN INVESTMENT ACCOUNT
        // ==========================================

        // POST: Accounts/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Reject(int id)
        {
            Account? account = _context.Accounts
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // Only pending investment accounts can be rejected
            if (account.AccountType != AccountType.Investment ||
                account.ApprovalStatus != ApprovalStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This account is not awaiting approval.";

                return RedirectToAction("Index");
            }

            account.ApprovalStatus = ApprovalStatus.Rejected;
            account.IsActive = false;

            _context.SaveChanges();

            TempData["SuccessMessage"] =
                "The investment account has been rejected.";

            return RedirectToAction("Index");
        }
    }
}