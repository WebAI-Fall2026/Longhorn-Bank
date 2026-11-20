using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of stock purchases (the "List" view for this entity)
    public class StockPurchasesController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public StockPurchasesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /StockPurchases
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<StockPurchase> stockPurchases = _context.StockPurchases
                .Include(p => p.Account)
                .Include(p => p.Stock)
                .OrderBy(p => p.StockPurchaseID)
                .ToList();

            return View(stockPurchases);
        }
    }
}
