using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using LonghornBank.Models;
using LonghornBank.DAL;

namespace LonghornBank.Controllers
{
    // The Seed page: one button per seeding step. Each button calls one action below, which
    // calls the matching class in the Seeding folder. Run the buttons in the order shown on the page.
    public class SeedController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        // ASP.NET gives us these three objects automatically (dependency injection)
        public SeedController(AppDbContext db, UserManager<AppUser> um, RoleManager<IdentityRole> rm)
        {
            _context = db;
            _userManager = um;
            _roleManager = rm;
        }

        // Shows the page with the seeding buttons
        public IActionResult Index()
        {
            return View();
        }

        // Step 1: the three Identity roles
        public async Task<IActionResult> SeedRoles()
        {
            return await RunSeed(async () => await Seeding.SeedRoles.AddAllRoles(_roleManager));
        }

        // Step 2: all 73 users (customers and employees). Needs the roles from step 1.
        public async Task<IActionResult> SeedPeople()
        {
            return await RunSeed(async () => await Seeding.SeedUsers.SeedAllUsers(_userManager, _context));
        }

        // Step 3: the 5 stock types
        public async Task<IActionResult> SeedStockTypes()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStockTypes.SeedAllStockTypes(_context);
                return Task.CompletedTask;
            });
        }

        // Step 4: the 21 stocks. Needs the stock types from step 3.
        public async Task<IActionResult> SeedStocks()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStocks.SeedAllStocks(_context);
                return Task.CompletedTask;
            });
        }

        // Step 5: the 28 accounts. Needs the users from step 2.
        public async Task<IActionResult> SeedAccounts()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedAccounts.SeedAllAccounts(_context);
                return Task.CompletedTask;
            });
        }

        // Step 6: the 28 transactions. Needs the accounts from step 5.
        public async Task<IActionResult> SeedTransactions()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedTransactions.SeedAllTransactions(_context);
                return Task.CompletedTask;
            });
        }

        // Step 7: the 3 disputes. Needs the transactions from step 6.
        public async Task<IActionResult> SeedDisputes()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedDisputes.SeedAllDisputes(_context);
                return Task.CompletedTask;
            });
        }

        // Step 8: the 8 stock purchases. Needs accounts, stocks, and transactions.
        public async Task<IActionResult> SeedStockPurchases()
        {
            return await RunSeed(() =>
            {
                Seeding.SeedStockPurchases.SeedAllStockPurchases(_context);
                return Task.CompletedTask;
            });
        }

        // Shared helper so every step handles errors the same way (instead of repeating the same
        // try/catch eight times). It runs the seeding step it is given:
        //   - if it works, show the Confirm page
        //   - if it fails, collect the error messages and show the Error page
        private async Task<IActionResult> RunSeed(Func<Task> seedStep)
        {
            try
            {
                await seedStep();
            }
            catch (Exception ex)
            {
                //add the error messages to a list of strings
                List<String> errorList = new List<String>();

                //Add the outer message
                errorList.Add(ex.Message);

                if (ex.InnerException != null)
                {
                    //Add the message from the inner exception
                    errorList.Add(ex.InnerException.Message);

                    //Add additional inner exception messages, if there are any
                    if (ex.InnerException.InnerException != null)
                    {
                        errorList.Add(ex.InnerException.InnerException.Message);
                    }
                }

                return View("Error", errorList);
            }

            //this is the happy path - seeding worked!
            return View("Confirm");
        }
    }
}
