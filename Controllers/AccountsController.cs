using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Data;

using LonghornBank.DAL;
using LonghornBank.Models;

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
        public AccountsController(
            AppDbContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // PART 1: DISPLAY BANK ACCOUNTS
        // ==========================================

        // GET: Accounts/Index
        public IActionResult Index()
        {
            // Create a list to store bank accounts
            List<Account> accounts;

            // Customers can only view their own accounts
            if (User.IsInRole("Customer"))
            {
                // Retrieve the logged-in customer's ID
                string? userID = _userManager.GetUserId(User);

                // Retrieve accounts belonging to this customer
                accounts = _context.Accounts
                    .Include(a => a.User)
                    .Include(a => a.ApprovedBy)
                    .Where(a => a.UserID == userID)
                    .OrderBy(a => a.AccountNumber)
                    .ToList();

                // Customers without any accounts must
                // apply for a banking product first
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

            // Send the account list to the view
            return View(accounts);
        }

        // ==========================================
        // PART 2: ACCOUNT DETAILS
        // ==========================================

        // GET: Accounts/Details/5
        public IActionResult Details(int? id)
        {
            // Make sure an account ID was provided
            if (id == null)
            {
                return NotFound();
            }

            // Retrieve the selected account and related information
            Account? account = _context.Accounts
                .Include(a => a.User)
                .Include(a => a.ApprovedBy)
                .Include(a => a.Transactions)
                .FirstOrDefault(a => a.AccountID == id);

            // Make sure the account exists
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

            // Display account details and transaction history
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
            // Make sure an account ID was provided
            if (id == null)
            {
                return NotFound();
            }

            // Retrieve the account and its owner
            Account? account = _context.Accounts
                .Include(a => a.User)
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // Retrieve the logged-in customer's ID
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

            // Display the rename form
            return View(account);
        }

        // POST: Accounts/Rename
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public IActionResult Rename(int id, string AccountName)
        {
            // Retrieve the original account from the database
            Account? account = _context.Accounts
                .Include(a => a.User)
                .FirstOrDefault(a => a.AccountID == id);

            if (account == null)
            {
                return NotFound();
            }

            // Retrieve the logged-in customer's ID
            string? userID = _userManager.GetUserId(User);

            // Prevent customers from modifying another user's account
            if (account.UserID != userID)
            {
                return Forbid();
            }

            // Prevent inactive customers from renaming accounts
            // Also prevent customers from renaming inactive accounts
            if (account.User.IsActive == false ||
                account.IsActive == false)
            {
                return Forbid();
            }

            // Make sure the customer entered an account name
            if (String.IsNullOrWhiteSpace(AccountName))
            {
                ModelState.AddModelError("AccountName",
                    "Please enter an account name.");

                return View(account);
            }

            // Update only the account name
            // The account number and other properties cannot be changed
            account.AccountName = AccountName.Trim();

            // Save the changes to the database
            _context.SaveChanges();

            // Display a confirmation message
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
            // Retrieve the currently logged-in customer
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

            // Display the account application form
            return View();
        }

        // POST: Accounts/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Apply(
            ApplyAccountViewModel model)
        {
            // Retrieve the currently logged-in customer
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

            // Check whether the application form is valid
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Retrieve the selected account type and deposit
            AccountType accountType = model.AccountType!.Value;
            decimal initialDeposit = model.InitialDeposit!.Value;

            // Make sure the selected account type is valid
            if (Enum.IsDefined(typeof(AccountType), accountType)
                == false)
            {
                ModelState.AddModelError("AccountType",
                    "Please select a valid account type.");

                return View(model);
            }

            // Deposit amounts cannot be negative
            if (initialDeposit < 0)
            {
                ModelState.AddModelError("InitialDeposit",
                    "The initial deposit cannot be negative.");

                return View(model);
            }

            // Money cannot contain more than two decimal places
            if (initialDeposit != Math.Round(initialDeposit, 2))
            {
                ModelState.AddModelError("InitialDeposit",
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
                    customer.Birthday.Value.AddYears(70)
                        <= DateTime.Today))
                {
                    ModelState.AddModelError("InitialDeposit",
                        "You must be younger than 70 " +
                        "to contribute to an IRA.");

                    return View(model);
                }

                // Maximum IRA contribution is $5,000
                if (initialDeposit > 5000)
                {
                    ModelState.AddModelError("InitialDeposit",
                        "The maximum IRA contribution is $5,000. " +
                        "Please reduce your deposit.");

                    return View(model);
                }
            }

            // ==========================================
            // INVESTMENT ACCOUNT REQUIREMENTS
            // ==========================================

            // Investment accounts begin with a zero balance
            // while awaiting approval
            if (accountType == AccountType.Investment &&
                initialDeposit != 0)
            {
                ModelState.AddModelError("InitialDeposit",
                    "Please enter $0 when applying " +
                    "for an investment account.");

                return View(model);
            }

            // ==========================================
            // CREATE THE ACCOUNT
            // ==========================================

            // Begin a database transaction so account creation
            // and the initial deposit are saved together
            // Serializable helps prevent duplicate account numbers
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Retrieve the customer's existing accounts
                List<Account> existingAccounts = _context.Accounts
                    .Where(a => a.UserID == customer.Id)
                    .ToList();

                // Customers can only have one IRA
                if (accountType == AccountType.IRA &&
                    existingAccounts.Any(a =>
                        a.AccountType == AccountType.IRA))
                {
                    ModelState.AddModelError("AccountType",
                        "You already have an IRA account.");

                    return View(model);
                }

                // Customers can only have one investment account
                if (accountType == AccountType.Investment &&
                    existingAccounts.Any(a =>
                        a.AccountType == AccountType.Investment))
                {
                    ModelState.AddModelError("AccountType",
                        "You already have an investment account.");

                    return View(model);
                }

                // Create a new Account object
                Account newAccount = new Account();

                // Assign the account to the logged-in customer
                newAccount.UserID = customer.Id;
                newAccount.AccountType = accountType;
                newAccount.IsActive = true;

                // ==========================================
                // GENERATE THE ACCOUNT NUMBER
                // ==========================================

                // Find the highest existing account number
                // and increase it by one
                if (_context.Accounts.Any())
                {
                    newAccount.AccountNumber = _context.Accounts
                        .Max(a => a.AccountNumber) + 1;
                }
                else
                {
                    // Starting account number if no accounts exist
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
                if (initialDeposit > 5000)
                {
                    newAccount.Balance = 0;
                }
                else
                {
                    newAccount.Balance = initialDeposit;
                }

                // Add the new account to the database
                _context.Accounts.Add(newAccount);

                // ==========================================
                // CREATE THE INITIAL DEPOSIT TRANSACTION
                // ==========================================

                // Only create a deposit transaction
                // if the customer deposits money
                if (initialDeposit > 0)
                {
                    Transaction deposit = new Transaction();

                    // Connect the deposit to the new account
                    deposit.Account = newAccount;

                    // Store transaction information
                    deposit.TransactionType =
                        TransactionType.Deposit;

                    deposit.TransactionDate = DateTime.Today;
                    deposit.Amount = initialDeposit;
                    deposit.Description = "Initial Deposit";

                    // Large deposits require admin approval
                    if (initialDeposit > 5000)
                    {
                        deposit.Status =
                            TransactionStatus.Pending;
                    }
                    else
                    {
                        deposit.Status =
                            TransactionStatus.Approved;
                    }

                    // Add the transaction to the database
                    _context.Transactions.Add(deposit);
                }

                // Save the new account and initial deposit
                _context.SaveChanges();

                // Complete the database transaction
                dbTransaction.Commit();

                // ==========================================
                // DISPLAY A CONFIRMATION MESSAGE
                // ==========================================

                if (accountType == AccountType.Investment)
                {
                    TempData["SuccessMessage"] =
                        "Your investment account application " +
                        "is awaiting approval.";
                }
                else if (initialDeposit > 5000)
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

                // Return to the customer's account dashboard
                return RedirectToAction("Index");
            }
            catch (DbUpdateException)
            {
                // Undo database changes if saving fails
                dbTransaction.Rollback();

                // Display an error message
                ModelState.AddModelError("",
                    "The account could not be created. " +
                    "Please try again.");

                return View(model);
            }
        }
    }
}