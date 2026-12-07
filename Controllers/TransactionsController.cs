using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;

namespace LonghornBank.Controllers
{
    // Only authorized users can access transactions
    [Authorize(Roles = "Customer,Employee,Admin")]
    public class TransactionsController : Controller
    {
        // Connection to the database
        private readonly AppDbContext _context;

        // Used to identify the logged-in user
        private readonly UserManager<AppUser> _userManager;

        // Sends email notifications about customer transactions.
        private readonly IBankEmailSender _email;
        // Constructor: dependency injection
        public TransactionsController(
            AppDbContext context,
            UserManager<AppUser> userManager,
            IBankEmailSender email)
        {
             _context = context;
            _userManager = userManager;
            _email = email;
        }

        // ==========================================
        // PART 1: DISPLAY TRANSACTIONS
        // ==========================================

        // GET: Transactions/Index
        
// GET: Transactions/Index
public IActionResult Index(TransactionSearchViewModel model)
{
    // Begin with all transactions
    var query = _context.Transactions
        .Include(t => t.Account)
        .AsQueryable();

    // Customers can only search their own transactions
    if (User.IsInRole("Customer"))
    {
        string? userID = _userManager.GetUserId(User);

        query = query.Where(t =>
            t.Account.UserID == userID);
    }

    // Filter by a specific account if one was selected
    if (model.AccountID.HasValue)
    {
        query = query.Where(t =>
            t.AccountID == model.AccountID.Value);
    }

    // Count transactions before applying search filters
    model.TotalCount = query.Count();

    // Validate search ranges before applying filters
    if (model.MinAmount.HasValue && model.MinAmount.Value < 0)
    {
        ModelState.AddModelError("", "Minimum amount cannot be negative.");
    }
    if (model.MaxAmount.HasValue && model.MaxAmount.Value < 0)
    {
        ModelState.AddModelError("", "Maximum amount cannot be negative.");
    }
    if (model.MinAmount.HasValue && model.MaxAmount.HasValue &&
        model.MinAmount.Value > model.MaxAmount.Value)
    {
        ModelState.AddModelError("", "Minimum amount cannot exceed maximum amount.");
    }
    if (model.StartDate.HasValue && model.EndDate.HasValue &&
        model.StartDate.Value > model.EndDate.Value)
    {
        ModelState.AddModelError("", "Start date cannot be after end date.");
    }

    // Return the authorized transactions if the search is invalid
    if (ModelState.IsValid == false)
    {
        model.Transactions = query.OrderByDescending(t => t.TransactionDate).ToList();
        model.ResultCount = model.Transactions.Count;
        return View(model);
    }


    // ==========================================
    // SEARCH BY DESCRIPTION
    // ==========================================

    if (!String.IsNullOrWhiteSpace(model.Description))
    {
        query = query.Where(t =>
            t.Description != null &&
            t.Description.Contains(model.Description));
    }

    // ==========================================
    // SEARCH BY TRANSACTION TYPE
    // ==========================================

    if (model.TransactionType.HasValue)
    {
        query = query.Where(t =>
            t.TransactionType ==
            model.TransactionType.Value);
    }

    // ==========================================
    // SEARCH BY TRANSACTION NUMBER
    // ==========================================

    if (!String.IsNullOrWhiteSpace(model.TransactionNumber))
    {
        query = query.Where(t =>
            t.TransactionID.ToString()
                .Contains(model.TransactionNumber));
    }

    // ==========================================
    // SEARCH BY AMOUNT RANGE
    // ==========================================

    // Use absolute values because withdrawals
    // and outgoing transfers may be negative

    if (model.MinAmount.HasValue)
    {
        query = query.Where(t =>
            Math.Abs(t.Amount) >= model.MinAmount.Value);
    }

    if (model.MaxAmount.HasValue)
    {
        query = query.Where(t =>
            Math.Abs(t.Amount) <= model.MaxAmount.Value);
    }

    // ==========================================
    // SEARCH BY DATE RANGE
    // ==========================================

    if (model.StartDate.HasValue)
    {
        query = query.Where(t =>
            t.TransactionDate >= model.StartDate.Value.Date);
    }

    if (model.EndDate.HasValue)
    {
        query = query.Where(t =>
            t.TransactionDate.Date <= model.EndDate.Value.Date);
    }

    // ==========================================
    // SORT THE SEARCH RESULTS
    // ==========================================

    switch (model.SortBy)
    {
        case "NumberAsc":
            query = query.OrderBy(t => t.TransactionID);
            break;

        case "NumberDesc":
            query = query.OrderByDescending(t => t.TransactionID);
            break;

        case "TypeAsc":
            query = query.OrderBy(t => t.TransactionType);
            break;

        case "TypeDesc":
            query = query.OrderByDescending(t => t.TransactionType);
            break;

        case "DescriptionAsc":
            query = query.OrderBy(t => t.Description);
            break;

        case "DescriptionDesc":
            query = query.OrderByDescending(t => t.Description);
            break;

        case "AmountAsc":
            query = query.OrderBy(t => Math.Abs(t.Amount));
            break;

        case "AmountDesc":
            query = query.OrderByDescending(t => Math.Abs(t.Amount));
            break;

        case "DateAsc":
            query = query.OrderBy(t => t.TransactionDate);
            break;

        default:
            query = query.OrderByDescending(t => t.TransactionDate);
            break;
    }

    // Execute the query and store the matching transactions
    model.Transactions = query.ToList();

    // Count the matching records
    model.ResultCount = model.Transactions.Count;

    // Return the search criteria and results to the view
    return View(model);
}


// ==========================================
// DISPLAY INDIVIDUAL TRANSACTION DETAILS
// ==========================================

// GET: Transactions/Details/5
[HttpGet]
public IActionResult Details(int? id)
{
    // Make sure a transaction ID was provided
    if (id == null)
    {
        return NotFound();
    }

    // Retrieve the transaction and related information
    Transaction? transaction = _context.Transactions
        .Include(t => t.Account)
        .Include(t => t.Disputes)
            // Also load the admin who resolved each dispute, so we can show their email
            .ThenInclude(d => d.ResolvedBy)
        .FirstOrDefault(t => t.TransactionID == id);

    // Make sure the transaction exists
    if (transaction == null)
    {
        return NotFound();
    }

    // Customers can only view their own transactions
    if (User.IsInRole("Customer"))
    {
        string? userID = _userManager.GetUserId(User);

        if (transaction.Account.UserID != userID)
        {
            return Forbid();
        }
    }

    // Find the other account involved in a transfer
    if (transaction.TransferID.HasValue)
    {
        Transaction? relatedTransaction =
            _context.Transactions
                .Include(t => t.Account)
                .FirstOrDefault(t =>
                    t.TransferID == transaction.TransferID
                    && t.TransactionID != transaction.TransactionID
                    && t.Account.UserID == transaction.Account.UserID);

        // Send the related account information to the view
        if (relatedTransaction != null)
        {
            ViewBag.RelatedAccountName =
                relatedTransaction.Account.AccountName;

            ViewBag.RelatedAccountNumber =
                relatedTransaction.Account.AccountNumber;
        }
    }

    // Display the transaction details
    return View(transaction);
}

        // ==========================================
        // PART 2: ACCOUNT DROPDOWN LIST
        // ==========================================

        // Creates a dropdown containing only the customer's
        // active and approved bank accounts
        private SelectList GetAccounts(int? selectedAccount = null)
        {
            string? userID = _userManager.GetUserId(User);

            // Retrieve eligible accounts
            List<Account> accounts = _context.Accounts
                .Where(a => a.UserID == userID
                    && a.IsActive
                    && (a.AccountType != AccountType.Investment
                        || a.ApprovalStatus == ApprovalStatus.Approved))
                .OrderBy(a => a.AccountNumber)
                .ToList();

            // Create a list of dropdown options
            List<SelectListItem> accountList =
                new List<SelectListItem>();

            foreach (Account account in accounts)
            {
                SelectListItem item = new SelectListItem();

                // AccountID is the value submitted to the controller
                item.Value = account.AccountID.ToString();

                // Display the name, masked number, and balance
                item.Text = account.AccountName
                    + " (XXXXXX"
                    + account.AccountNumber.ToString().Substring(6)
                    + ") - "
                    + account.Balance.ToString("C2");

                accountList.Add(item);
            }

            // Return the completed dropdown list
            return new SelectList(accountList,
                "Value", "Text", selectedAccount);
        }

        // ==========================================
        // PART 3: DEPOSIT MONEY
        // ==========================================

        // GET: Transactions/Deposit
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Deposit(int? id)
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Disabled customers cannot deposit money
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Populate the account dropdown
            ViewBag.AllAccounts = GetAccounts(id);

            // Create a model with today's date
            TransactionViewModel model =
                new TransactionViewModel();

            model.AccountID = id;
            model.TransactionDate = DateTime.Today;

            return View(model);
        }

        // POST: Transactions/Deposit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Deposit(
            TransactionViewModel model)
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Repopulate dropdown if validation fails
            ViewBag.AllAccounts = GetAccounts(model.AccountID);

            // Validate the form
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            decimal amount = model.Amount!.Value;

            // Validate the deposit amount
            if (amount <= 0 ||
                amount != Math.Round(amount, 2))
            {
                ModelState.AddModelError("Amount",
                    "Enter a positive amount with no more " +
                    "than two decimal places.");

                return View(model);
            }

            // Use a database transaction to keep the balance
            // and transaction history consistent
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Retrieve the selected account
                Account? account = _context.Accounts
                    .FirstOrDefault(a =>
                        a.AccountID == model.AccountID);

                if (account == null)
                {
                    return NotFound();
                }

                // Verify that the customer owns the account
                if (account.UserID != customer.Id)
                {
                    return Forbid();
                }

                // Inactive accounts cannot receive deposits
                if (account.IsActive == false)
                {
                    return Forbid();
                }

                // Investment accounts must be approved
                if (account.AccountType == AccountType.Investment
                    && account.ApprovalStatus != ApprovalStatus.Approved)
                {
                    return Forbid();
                }

                // ======================================
                // IRA CONTRIBUTION RULES
                // ======================================

                if (account.AccountType == AccountType.IRA)
                {
                    // Customers must be younger than 70
                    if (customer.Birthday == null ||
                        customer.Birthday.Value.AddYears(71)
                            <= DateTime.Today)
                    {
                        ModelState.AddModelError("Amount",
                            "You must be 70 or younger " +
                            "to contribute to an IRA.");

                        return View(model);
                    }

                    // Retrieve previous IRA contributions
                    // Include pending contributions so customers
                    // cannot bypass the contribution limit
                    List<Transaction> contributions =
                        _context.Transactions
                            .Where(t =>
                                t.AccountID == account.AccountID
                                && t.Status != TransactionStatus.Rejected
                                && (t.TransactionType ==
                                    TransactionType.Deposit
                                    || (t.TransactionType ==
                                        TransactionType.Transfer
                                        && t.Amount > 0)))
                            .ToList();

                    // Calculate the total amount contributed
                    decimal totalContributions = contributions
                        .Sum(t => Math.Abs(t.Amount));

                    // Calculate the remaining contribution limit
                    decimal remainingLimit =
                        5000 - totalContributions;

                    if (remainingLimit <= 0)
                    {
                        ModelState.AddModelError("Amount",
                            "You have already reached your " +
                            "$5,000 IRA contribution limit.");

                        return View(model);
                    }

                    // Check whether the new deposit exceeds the limit
                    if (amount > remainingLimit)
                    {
                        if (model.AdjustIRAContribution)
                        {
                            // Automatically reduce the contribution
                            amount = remainingLimit;
                        }
                        else
                        {
                            ModelState.AddModelError("Amount",
                                "Your remaining IRA contribution " +
                                "limit is "
                                + remainingLimit.ToString("C2")
                                + ". Enter a smaller amount or select " +
                                "the automatic adjustment option.");

                            return View(model);
                        }
                    }
                }

                // ======================================
                // CREATE THE DEPOSIT TRANSACTION
                // ======================================

                Transaction deposit = new Transaction();

                deposit.AccountID = account.AccountID;
                deposit.TransactionType = TransactionType.Deposit;
                deposit.TransactionDate = model.TransactionDate;
                deposit.Amount = amount;

                // Use a default description if none was entered
                if (String.IsNullOrWhiteSpace(model.Description))
                {
                    deposit.Description = "Deposit";
                }
                else
                {
                    deposit.Description = model.Description;
                }

                // Deposits of $5,000 or more require approval
                if (amount >= 5000)
                {
                    deposit.Status = TransactionStatus.Pending;

                    // Do not increase the available balance
                    TempData["SuccessMessage"] =
                        "Your deposit of "
                        + amount.ToString("C2")
                        + " is awaiting admin approval.";
                }
                else
                {
                    deposit.Status = TransactionStatus.Approved;

                    // Add the deposit to the available balance
                    account.Balance += amount;

                    TempData["SuccessMessage"] =
                        "Your deposit of "
                        + amount.ToString("C2")
                        + " was completed successfully.";
                }

                // Save the transaction and updated account balance
                _context.Transactions.Add(deposit);
                _context.SaveChanges();

                dbTransaction.Commit();

                // Return to the customer's account dashboard
                return RedirectToAction("Index", "Accounts");
            }
            catch (DbUpdateException)
            {
                // Undo database changes if saving fails
                dbTransaction.Rollback();

                TempData.Remove("SuccessMessage");

                ModelState.AddModelError("",
                    "The deposit could not be completed. " +
                    "Please try again.");

                return View(model);
            }
        }

        // ==========================================
        // PART 4: WITHDRAW MONEY
        // ==========================================

        // GET: Transactions/Withdraw
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Withdraw(int? id)
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Disabled customers cannot withdraw money
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Populate the account dropdown
            ViewBag.AllAccounts = GetAccounts(id);

            TransactionViewModel model =
                new TransactionViewModel();

            model.AccountID = id;
            model.TransactionDate = DateTime.Today;

            return View(model);
        }

        // POST: Transactions/Withdraw
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Withdraw(
            TransactionViewModel model)
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Repopulate dropdown if validation fails
            ViewBag.AllAccounts = GetAccounts(model.AccountID);

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            decimal amount = model.Amount!.Value;

            // Validate the withdrawal amount
            if (amount <= 0 ||
                amount != Math.Round(amount, 2))
            {
                ModelState.AddModelError("Amount",
                    "Enter a positive amount with no more " +
                    "than two decimal places.");

                return View(model);
            }

            // Keep the balance, withdrawal, and fee consistent
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Retrieve the selected account
                Account? account = _context.Accounts
                    .FirstOrDefault(a =>
                        a.AccountID == model.AccountID);

                if (account == null)
                {
                    return NotFound();
                }

                // Verify account ownership
                if (account.UserID != customer.Id)
                {
                    return Forbid();
                }

                // Inactive accounts cannot be modified
                if (account.IsActive == false)
                {
                    return Forbid();
                }

                // Investment accounts must be approved
                if (account.AccountType == AccountType.Investment
                    && account.ApprovalStatus != ApprovalStatus.Approved)
                {
                    return Forbid();
                }

                // Default withdrawal fee is zero
                decimal fee = 0;

                // ======================================
                // IRA WITHDRAWAL RULES
                // ======================================

                if (account.AccountType == AccountType.IRA)
                {
                    // Birthday is required to determine eligibility
                    if (customer.Birthday == null)
                    {
                        ModelState.AddModelError("",
                            "A birthday is required for IRA withdrawals.");

                        return View(model);
                    }

                    // Customers older than 65 have qualified
                    // distributions and do not pay a fee
                    bool qualified =
                        customer.Birthday.Value.AddYears(65)
                            <= DateTime.Today;

                    // Unqualified distributions have a $30 fee
                    if (qualified == false)
                    {
                        fee = 30;

                        // The customer can choose to include
                        // the fee in the amount entered
                        if (model.IncludeFee)
                        {
                            amount = amount - fee;
                        }

                        // Ensure the withdrawal is greater than zero
                        if (amount <= 0)
                        {
                            ModelState.AddModelError("Amount",
                                "The amount must cover the $30 fee " +
                                "and leave money to withdraw.");

                            return View(model);
                        }

                        // Maximum unqualified distribution is $3,000
                        if (amount > 3000)
                        {
                            ModelState.AddModelError("Amount",
                                "The maximum unqualified IRA " +
                                "withdrawal is $3,000.");

                            return View(model);
                        }
                    }
                }

                // Calculate the total deduction
                decimal totalWithdrawal = amount + fee;

                // Prevent withdrawals that exceed the balance
                if (totalWithdrawal > account.Balance)
            {
                ModelState.AddModelError("Amount",
                "Insufficient funds. Your available balance is "
                + account.Balance.ToString("C2") + ".");

                // End the database transaction before sending the email.
                dbTransaction.Rollback();

                // Explain why the withdrawal was declined.
                await _email.SendAsync(
                    customer.Email,
                    "Withdrawal declined",
                    "Your withdrawal was declined because your available balance "
                    + "could not cover the amount and any applicable fee.");

                return View(model);
            }

                // ======================================
                // CREATE THE WITHDRAWAL TRANSACTION
                // ======================================

                Transaction withdrawal = new Transaction();

                withdrawal.AccountID = account.AccountID;
                withdrawal.TransactionType = TransactionType.Withdraw;
                withdrawal.TransactionDate = model.TransactionDate;

                // Negative amount represents money leaving the account
                withdrawal.Amount = -amount;
                withdrawal.Status = TransactionStatus.Approved;

                if (String.IsNullOrWhiteSpace(model.Description))
                {
                    withdrawal.Description = "Withdrawal";
                }
                else
                {
                    withdrawal.Description = model.Description;
                }

                // Add the withdrawal to transaction history
                _context.Transactions.Add(withdrawal);

                // ======================================
                // CREATE A SEPARATE IRA FEE TRANSACTION
                // ======================================

                if (fee > 0)
                {
                    Transaction feeTransaction = new Transaction();

                    feeTransaction.AccountID = account.AccountID;
                    feeTransaction.TransactionType = TransactionType.Fee;
                    feeTransaction.TransactionDate = model.TransactionDate;
                    feeTransaction.Amount = -fee;
                    feeTransaction.Status = TransactionStatus.Approved;
                    feeTransaction.Description =
                        "Unqualified IRA Distribution Fee";

                    // Record the fee separately
                    _context.Transactions.Add(feeTransaction);
                }

                // Subtract the withdrawal and any applicable fee
                account.Balance -= totalWithdrawal;

                // Save all changes together
                _context.SaveChanges();

                dbTransaction.Commit();

                // Display a confirmation message
                TempData["SuccessMessage"] =
                    "Your withdrawal of "
                    + amount.ToString("C2")
                    + " was completed successfully. Fee: "
                    + fee.ToString("C2") + ".";

                return RedirectToAction("Index", "Accounts");
            }
            catch (DbUpdateException)
            {
                // Undo changes if saving fails
                dbTransaction.Rollback();

                ModelState.AddModelError("",
                    "The withdrawal could not be completed. " +
                    "Please try again.");

                return View(model);
            }
        }
                // ==========================================
        // PART 5: TRANSFER BETWEEN BANK ACCOUNTS
        // ==========================================

        // GET: Transactions/Transfer
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Transfer()
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Disabled customers cannot transfer money
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Populate both account dropdowns
            ViewBag.FromAccounts = GetAccounts();
            ViewBag.ToAccounts = GetAccounts();

            // Create the transfer form
            TransferViewModel model =
                new TransferViewModel();

            model.TransactionDate = DateTime.Today;

            return View(model);
        }

        // POST: Transactions/Transfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Transfer(
            TransferViewModel model)
        {
            // Validate and preview the transfer
            // False means do not save anything yet
            return await ProcessTransfer(model, false);
        }

        // POST: Transactions/ConfirmTransfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> ConfirmTransfer(
            TransferViewModel model)
        {
            // Validate again and complete the transfer
            // True means save the transaction records
            return await ProcessTransfer(model, true);
        }

        // ==========================================
        // VALIDATE AND PROCESS THE TRANSFER
        // ==========================================

        // This helper method is used by both the preview
        // and confirmation actions to avoid repeated code
        private async Task<IActionResult> ProcessTransfer(
            TransferViewModel model, bool confirmed)
        {
            // Retrieve the logged-in customer
            AppUser? customer =
                await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Prevent disabled customers from transferring money
            if (customer.IsActive == false)
            {
                return Forbid();
            }

            // Repopulate the dropdowns if validation fails
            ViewBag.FromAccounts =
                GetAccounts(model.FromAccountID);

            ViewBag.ToAccounts =
                GetAccounts(model.ToAccountID);

            // Check whether the form is valid
            if (ModelState.IsValid == false)
            {
                return View("Transfer", model);
            }

            // Prevent transfers to the same account
            if (model.FromAccountID == model.ToAccountID)
            {
                ModelState.AddModelError("",
                    "Please select two different accounts.");

                return View("Transfer", model);
            }

            // Retrieve the entered amount
            decimal amount = model.Amount!.Value;

            // Validate the amount
            if (amount <= 0 ||
                amount != Math.Round(amount, 2))
            {
                ModelState.AddModelError("Amount",
                    "Enter a positive amount with no more " +
                    "than two decimal places.");

                return View("Transfer", model);
            }

            // Keep both account balances and transaction
            // records consistent when saving
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            try
            {
                // Retrieve the originating account
                Account? fromAccount = _context.Accounts
                    .FirstOrDefault(a =>
                        a.AccountID == model.FromAccountID);

                // Retrieve the destination account
                Account? toAccount = _context.Accounts
                    .FirstOrDefault(a =>
                        a.AccountID == model.ToAccountID);

                // Make sure both accounts exist
                if (fromAccount == null || toAccount == null)
                {
                    return NotFound();
                }

                // Both accounts must belong to the customer
                if (fromAccount.UserID != customer.Id ||
                    toAccount.UserID != customer.Id)
                {
                    return Forbid();
                }

                // Both accounts must be active
                if (fromAccount.IsActive == false ||
                    toAccount.IsActive == false)
                {
                    return Forbid();
                }

                // Investment accounts must be approved
                if (fromAccount.AccountType ==
                    AccountType.Investment &&
                    fromAccount.ApprovalStatus !=
                    ApprovalStatus.Approved)
                {
                    return Forbid();
                }

                if (toAccount.AccountType ==
                    AccountType.Investment &&
                    toAccount.ApprovalStatus !=
                    ApprovalStatus.Approved)
                {
                    return Forbid();
                }

                // Default transfer fee is zero
                decimal fee = 0;

                // ======================================
                // TRANSFERRING MONEY OUT OF AN IRA
                // ======================================

                if (fromAccount.AccountType == AccountType.IRA)
                {
                    // Birthday is required for IRA withdrawals
                    if (customer.Birthday == null)
                    {
                        ModelState.AddModelError("",
                            "A birthday is required for IRA transfers.");

                        return View("Transfer", model);
                    }

                    // Determine whether the distribution
                    // is qualified
                    bool qualified =
                        customer.Birthday.Value.AddYears(65)
                            <= DateTime.Today;

                    // Unqualified distributions have a $30 fee
                    if (qualified == false)
                    {
                        fee = 30;

                        // Include the fee in the entered amount
                        // if the customer selected this option
                        if (model.IncludeFee)
                        {
                            amount -= fee;
                        }

                        if (amount <= 0)
                        {
                            ModelState.AddModelError("Amount",
                                "The amount must cover the $30 fee.");

                            return View("Transfer", model);
                        }

                        // Maximum unqualified distribution
                        if (amount > 3000)
                        {
                            ModelState.AddModelError("Amount",
                                "The maximum unqualified IRA " +
                                "distribution is $3,000.");

                            return View("Transfer", model);
                        }
                    }
                }

                // ======================================
                // TRANSFERRING MONEY INTO AN IRA
                // ======================================

                if (toAccount.AccountType == AccountType.IRA)
                {
                    // Customers must be younger than 70
                    if (customer.Birthday == null ||
                        customer.Birthday.Value.AddYears(71)
                            <= DateTime.Today)
                    {
                        ModelState.AddModelError("Amount",
                            "You must be 70 or younger " +
                            "to contribute to an IRA.");

                        return View("Transfer", model);
                    }

                    // Retrieve previous IRA contributions
                    List<Transaction> contributions =
                        _context.Transactions
                            .Where(t =>
                                t.AccountID == toAccount.AccountID
                                && t.Status != TransactionStatus.Rejected
                                && (t.TransactionType ==
                                    TransactionType.Deposit
                                    || (t.TransactionType ==
                                        TransactionType.Transfer
                                        && t.Amount > 0)))
                            .ToList();

                    // Calculate total previous contributions
                    decimal totalContributions =
                        contributions.Sum(t => Math.Abs(t.Amount));

                    // Calculate remaining contribution limit
                    decimal remainingLimit =
                        5000 - totalContributions;

                    if (remainingLimit <= 0)
                    {
                        ModelState.AddModelError("Amount",
                            "You have already reached your " +
                            "$5,000 IRA contribution limit.");

                        return View("Transfer", model);
                    }

                    // Check whether the transfer exceeds the limit
                    if (amount > remainingLimit)
                    {
                        if (model.AdjustIRAContribution)
                        {
                            // Reduce the transfer automatically
                            amount = remainingLimit;
                        }
                        else
                        {
                            ModelState.AddModelError("Amount",
                                "Your remaining IRA contribution " +
                                "limit is "
                                + remainingLimit.ToString("C2")
                                + ". Enter a smaller amount or " +
                                "select automatic adjustment.");

                            return View("Transfer", model);
                        }
                    }
                }

                // ======================================
                // CHECK AVAILABLE FUNDS
                // ======================================

                decimal totalDeduction = amount + fee;

                // The originating account must have enough
                // money to cover the transfer and fee
                if (totalDeduction > fromAccount.Balance)
            {
                ModelState.AddModelError("Amount",
                "Insufficient funds. Your available balance is "
                + fromAccount.Balance.ToString("C2") + ".");

                // End the database transaction before sending the notification.
                dbTransaction.Rollback();

                // Explain why the transfer was declined.
                await _email.SendAsync(
                    customer.Email,
                    "Transfer declined",
                    "Your transfer was declined because your available balance "
                    + "could not cover the amount and any applicable fee.");

                return View("Transfer", model);
            }

                // ======================================
                // DISPLAY THE CONFIRMATION PAGE
                // ======================================

                // If the customer has not confirmed,
                // display the transfer summary without saving
                // Build the same confirmation value during review and submission.
                // Include the customer ID to bind the preview to this customer.
                string confirmationValue = customer.Id + "|"
                    + fromAccount.AccountID.ToString() + "|"
                    + toAccount.AccountID.ToString() + "|"
                    + amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "|"
                    + fee.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "|"
                    + model.TransactionDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

                if (confirmed == false)
                {
                    ViewBag.FromAccountName =
                        fromAccount.AccountName;

                    ViewBag.ToAccountName =
                        toAccount.AccountName;

                    // Mask the account numbers
                    ViewBag.FromAccountNumber =
                        "XXXXXX" + fromAccount.AccountNumber
                            .ToString().Substring(6);

                    ViewBag.ToAccountNumber =
                        "XXXXXX" + toAccount.AccountNumber
                            .ToString().Substring(6);

                    // Display the actual transfer amount
                    // after any IRA adjustments
                    ViewBag.TransferAmount = amount;
                    ViewBag.Fee = fee;
                    ViewBag.TotalDeduction = totalDeduction;

                    // Display the expected balances
                    ViewBag.FromNewBalance =
                        fromAccount.Balance - totalDeduction;

                    ViewBag.ToNewBalance =
                        toAccount.Balance + amount;

                    // Store one confirmation value using consistent formatting.
                    TempData["PendingTransfer"] = confirmationValue;
                    TempData.Keep("PendingTransfer");

                    return View("ConfirmTransfer", model);
                }

                // Verify that the submitted transfer matches the preview.
                string? savedConfirmation = TempData["PendingTransfer"] as string;
                TempData.Remove("PendingTransfer");

                if (String.IsNullOrEmpty(savedConfirmation))
                {
                    ModelState.AddModelError("",
                        "The transfer confirmation was not retained. Please review again.");
                    return View("Transfer", model);
                }

                if (savedConfirmation != confirmationValue)
                {
                    ModelState.AddModelError("",
                        "The transfer details no longer match the preview. Please review again.");
                    return View("Transfer", model);
                }

                // ======================================
                // GENERATE A SHARED TRANSFER ID
                // ======================================

                // Both transactions must share the same ID
                int? highestTransferID = _context.Transactions
                    .Max(t => t.TransferID);

                int transferID = (highestTransferID ?? 0) + 1;

                // ======================================
                // CREATE THE OUTGOING TRANSACTION
                // ======================================

                Transaction outgoing = new Transaction();

                outgoing.AccountID = fromAccount.AccountID;
                outgoing.TransactionType = TransactionType.Transfer;
                outgoing.TransactionDate = model.TransactionDate;

                // Negative amount represents money leaving
                outgoing.Amount = -amount;

                outgoing.Status = TransactionStatus.Approved;
                outgoing.TransferID = transferID;

                outgoing.Description =
                    "Transfer to account "
                    + toAccount.AccountNumber;

                // ======================================
                // CREATE THE INCOMING TRANSACTION
                // ======================================

                Transaction incoming = new Transaction();

                incoming.AccountID = toAccount.AccountID;
                incoming.TransactionType = TransactionType.Transfer;
                incoming.TransactionDate = model.TransactionDate;

                // Positive amount represents money entering
                incoming.Amount = amount;

                incoming.Status = TransactionStatus.Approved;
                incoming.TransferID = transferID;

                incoming.Description =
                    "Transfer from account "
                    + fromAccount.AccountNumber;

                // Add both transactions to the database
                _context.Transactions.Add(outgoing);
                _context.Transactions.Add(incoming);

                // ======================================
                // RECORD THE IRA FEE IF APPLICABLE
                // ======================================

                if (fee > 0)
                {
                    Transaction feeTransaction =
                        new Transaction();

                    feeTransaction.AccountID =
                        fromAccount.AccountID;

                    feeTransaction.TransactionType =
                        TransactionType.Fee;

                    feeTransaction.TransactionDate =
                        model.TransactionDate;

                    feeTransaction.Amount = -fee;

                    feeTransaction.Status =
                        TransactionStatus.Approved;

                    feeTransaction.Description =
                        "Unqualified IRA Distribution Fee";

                    _context.Transactions.Add(feeTransaction);
                }

                // ======================================
                // UPDATE BOTH ACCOUNT BALANCES
                // ======================================

                // Deduct money from the originating account
                fromAccount.Balance -= totalDeduction;

                // Add money to the destination account
                toAccount.Balance += amount;

                // Save both transactions and balances together
                _context.SaveChanges();

                dbTransaction.Commit();

                // Display a confirmation message
                TempData["SuccessMessage"] =
                    "Your transfer of "
                    + amount.ToString("C2")
                    + " was completed successfully. Fee: "
                    + fee.ToString("C2") + ".";

                // Return to My Accounts
                return RedirectToAction("Index", "Accounts");
            }
            catch (DbUpdateException)
            {
                // Undo all changes if saving fails
                dbTransaction.Rollback();

                ModelState.AddModelError("",
                    "The transfer could not be completed. " +
                    "Please try again.");

                return View("Transfer", model);
            }
        }


        // ==========================================
        // ADMIN: APPROVE A PENDING DEPOSIT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveDeposit(int id)
        {
            using var dbTransaction = _context.Database
                .BeginTransaction(IsolationLevel.Serializable);

            Transaction? transaction = _context.Transactions
                .Include(t => t.Account)
                .ThenInclude(a => a.User)
                .FirstOrDefault(t => t.TransactionID == id);

            if (transaction == null)
            {
                return NotFound();
            }

            // Only pending deposits may be approved. This also prevents
            // approving the same deposit twice and crediting it twice.
            if (transaction.TransactionType != TransactionType.Deposit ||
                transaction.Status != TransactionStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This transaction is not a pending deposit.";
                return RedirectToAction("Index");
            }

            try
            {
                transaction.Account.Balance += transaction.Amount;
                transaction.Status = TransactionStatus.Approved;

                _context.SaveChanges();
                dbTransaction.Commit();
            // Notify the customer after the approval has been saved.
            await _email.SendAsync(
                transaction.Account.User.Email,
                "Deposit approved",
                $"Your deposit #{transaction.TransactionID} for {transaction.Amount:C2} was approved.");
                TempData["SuccessMessage"] =
                    "Deposit #" + transaction.TransactionID
                    + " was approved successfully.";
            }
            catch (DbUpdateException)
            {
                dbTransaction.Rollback();
                TempData["ErrorMessage"] =
                    "The deposit could not be approved. Please try again.";
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // ADMIN: REJECT A PENDING DEPOSIT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectDeposit(int id)
        {
            Transaction? transaction = _context.Transactions
                .Include(t => t.Account)
                .ThenInclude(a => a.User)
                .FirstOrDefault(t => t.TransactionID == id);

            if (transaction == null)
            {
                return NotFound();
            }

            // Only pending deposits may be rejected. Rejected deposits
            // do not change the account balance.
            if (transaction.TransactionType != TransactionType.Deposit ||
                transaction.Status != TransactionStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This transaction is not a pending deposit.";
                return RedirectToAction("Index");
            }

            transaction.Status = TransactionStatus.Rejected;
            _context.SaveChanges();
            // Notify the customer after the rejection has been saved.
            await _email.SendAsync(
                transaction.Account.User.Email,
                "Deposit rejected",
                $"Your deposit #{transaction.TransactionID} for {transaction.Amount:C2} was rejected.");
            TempData["SuccessMessage"] =
                "Deposit #" + transaction.TransactionID
                + " was rejected.";

            return RedirectToAction("Index");
        }
    }
}