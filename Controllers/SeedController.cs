
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.Models;
using LonghornBank.DAL;

namespace LonghornBank.Controllers
{
    // Only admins can access the seeding controller
    // Customers and employees cannot seed the database
    [Authorize(Roles = "Admin")]
    public class SeedController : Controller
    {
        // Database connection and Identity managers
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        // Constructor: dependency injection
        public SeedController(
            AppDbContext db,
            UserManager<AppUser> um,
            RoleManager<IdentityRole> rm)
        {
            _context = db;
            _userManager = um;
            _roleManager = rm;
        }

        // Display the page containing the seeding buttons
        public IActionResult Index()
        {
            return View();
        }

        // ==========================================
        // STEP 1: SEED IDENTITY ROLES
        // ==========================================

        public async Task<IActionResult> SeedRoles()
        {
            return await RunSeed(async () =>
                await Seeding.SeedRoles.AddAllRoles(_roleManager));
        }

        // ==========================================
        // STEP 2: SEED USERS
        // ==========================================

        // Requires the roles from Step 1
        public async Task<IActionResult> SeedPeople()
        {
            return await RunSeed(async () =>
                await Seeding.SeedUsers.SeedAllUsers(
                    _userManager, _context));
        }

        // ==========================================
        // STEP 3: SEED STOCK TYPES
        // ==========================================

        public async Task<IActionResult> SeedStockTypes()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStockTypes
                    .SeedAllStockTypes(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // STEP 4: SEED STOCKS
        // ==========================================

        // Requires the stock types from Step 3
        public async Task<IActionResult> SeedStocks()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStocks
                    .SeedAllStocks(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // STEP 5: SEED BANK ACCOUNTS
        // ==========================================

        // Requires the users from Step 2
        public async Task<IActionResult> SeedAccounts()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedAccounts
                    .SeedAllAccounts(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // STEP 6: SEED TRANSACTIONS
        // ==========================================

        // Requires the accounts from Step 5
        public async Task<IActionResult> SeedTransactions()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedTransactions
                    .SeedAllTransactions(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // STEP 7: SEED DISPUTES
        // ==========================================

        // Requires the transactions from Step 6
        public async Task<IActionResult> SeedDisputes()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedDisputes
                    .SeedAllDisputes(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // STEP 8: SEED STOCK PURCHASES
        // ==========================================

        // Requires accounts, stocks, and transactions
        public async Task<IActionResult> SeedStockPurchases()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStockPurchases
                    .SeedAllStockPurchases(_context);

                return Task.CompletedTask;
            });
        }

        // ==========================================
        // SHARED SEEDING HELPER METHOD
        // ==========================================

        // Runs a seeding step and handles any errors
        private async Task<IActionResult> RunSeed(
            Func<Task> seedStep)
        {
            try
            {
                // Execute the selected seeding step
                await seedStep();
            }
            catch (Exception ex)
            {
                // Create a list to store error messages
                List<String> errorList = new List<String>();

                // Add the main error message
                errorList.Add(ex.Message);

                // Check for additional error messages
                if (ex.InnerException != null)
                {
                    errorList.Add(
                        ex.InnerException.Message);

                    if (ex.InnerException.InnerException != null)
                    {
                        errorList.Add(
                            ex.InnerException.InnerException.Message);
                    }
                }

                // Display the error page
                return View("Error", errorList);
            }

            // Display confirmation if seeding succeeds
            return View("Confirm");
        }
    }
}
