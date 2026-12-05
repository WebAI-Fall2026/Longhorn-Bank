using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Admin-only pages for adding new stocks and new stock TYPES.
    // [Authorize(Roles = "Admin")] means employees and customers cannot open any page here.
    [Authorize(Roles = "Admin")]
    public class StockManagementController : Controller
    {
        // The flat fees from the project description: $10 to buy and $15 to sell.
        // Every new stock gets these, the same as the seeded stocks.
        private const decimal PURCHASE_FEE = 10m;
        private const decimal SALE_FEE = 15m;

        private readonly AppDbContext _context;

        public StockManagementController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // PART 1: ADD A NEW STOCK
        // ==========================================

        // GET: StockManagement/Create
        [HttpGet]
        public IActionResult Create()
        {
            LoadStockTypes();
            return View(new CreateStockViewModel());
        }

        // POST: StockManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateStockViewModel model)
        {
            // Tickers are stored in capital letters with no spaces (aapl -> AAPL)
            string ticker = (model.TickerSymbol ?? "").Trim().ToUpper();

            // Only run the database checks if the basic rules (required, length, characters) passed
            if (ModelState.IsValid)
            {
                // Project rule: ticker symbols must be unique.
                // (SQL Server compares text without caring about capitals, so "aapl" also matches "AAPL".)
                if (_context.Stocks.Any(s => s.TickerSymbol == ticker))
                {
                    ModelState.AddModelError(nameof(model.TickerSymbol),
                        "A stock with the ticker symbol " + ticker + " already exists.");
                }

                // The drop-down only offers real types, but we check again on the server
                if (_context.StockTypes.Any(t => t.StockTypeID == model.StockTypeID) == false)
                {
                    ModelState.AddModelError(nameof(model.StockTypeID), "Please choose a valid stock type.");
                }
            }

            if (ModelState.IsValid == false)
            {
                // Show the form again with the error messages; what the admin typed is kept
                LoadStockTypes();
                return View(model);
            }

            Stock stock = new Stock();
            stock.TickerSymbol = ticker;
            stock.StockName = model.StockName!.Trim();
            stock.StockTypeID = model.StockTypeID!.Value;
            stock.PurchaseFee = PURCHASE_FEE;
            stock.SaleFee = SALE_FEE;
            // CurrentPrice stays empty: prices come from a live web service, not from the admin

            try
            {
                _context.Stocks.Add(stock);
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Most likely two admins added the same ticker at the same moment
                ModelState.AddModelError("", "The stock could not be saved. Please check the ticker symbol and try again.");
                LoadStockTypes();
                return View(model);
            }

            // The confirmation message the project requires. We go back to the form (a fresh, empty one)
            // so the admin can add another stock right away.
            TempData["SuccessMessage"] = "The stock " + stock.StockName + " (" + stock.TickerSymbol + ") was added successfully.";
            return RedirectToAction(nameof(Create));
        }

        // ==========================================
        // PART 2: ADD A NEW STOCK TYPE
        // ==========================================

        // GET: StockManagement/CreateType
        [HttpGet]
        public IActionResult CreateType()
        {
            return View(new CreateStockTypeViewModel());
        }

        // POST: StockManagement/CreateType
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateType(CreateStockTypeViewModel model)
        {
            string typeName = (model.TypeName ?? "").Trim();

            // Two types with the same name would be confusing, so refuse a duplicate
            if (ModelState.IsValid && _context.StockTypes.Any(t => t.TypeName == typeName))
            {
                ModelState.AddModelError(nameof(model.TypeName), "A stock type named " + typeName + " already exists.");
            }

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            StockType stockType = new StockType();
            stockType.TypeName = typeName;

            try
            {
                _context.StockTypes.Add(stockType);
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "The stock type could not be saved. Please try again.");
                return View(model);
            }

            // Send the admin to the "Add New Stock" form, where the new type is now in the drop-down
            TempData["SuccessMessage"] = "The stock type " + typeName + " was added. You can now choose it when adding a stock.";
            return RedirectToAction(nameof(Create));
        }

        // ==========================================
        // HELPER METHOD
        // ==========================================

        // Fills the "Stock Type" drop-down with every type in the database, in alphabetical order.
        // ViewBag is a simple way to hand extra data (the list) to the page.
        private void LoadStockTypes()
        {
            ViewBag.StockTypes = new SelectList(
                _context.StockTypes.OrderBy(t => t.TypeName).ToList(),
                "StockTypeID",
                "TypeName");
        }
    }
}
