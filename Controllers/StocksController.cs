using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of stocks (the "List" view for this entity)
    public class StocksController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public StocksController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Stocks
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<Stock> stocks = _context.Stocks
                .Include(s => s.StockType)
                .OrderBy(s => s.StockID)
                .ToList();

            return View(stocks);
        }
    }
}
