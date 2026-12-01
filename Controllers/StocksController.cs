
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only admins can currently access the stock list
    [Authorize(Roles = "Admin")]
    public class StocksController : Controller
    {
        // Database connection
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public StocksController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // DISPLAY ALL STOCKS
        // ==========================================

        // GET: /Stocks/Index
        [HttpGet]
        public IActionResult Index()
        {
            // Retrieve all stocks from the database
            // Include the related stock type information
            // Sort the stocks by StockID
            List<Stock> stocks = _context.Stocks
                .Include(s => s.StockType)
                .OrderBy(s => s.StockID)
                .ToList();

            // Send the list of stocks to the view
            return View(stocks);
        }
    }
}
