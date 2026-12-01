
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only admins can currently access all stock purchases
    [Authorize(Roles = "Admin")]
    public class StockPurchasesController : Controller
    {
        // Database connection
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public StockPurchasesController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // DISPLAY ALL STOCK PURCHASES
        // ==========================================

        // GET: /StockPurchases/Index
        [HttpGet]
        public IActionResult Index()
        {
            // Retrieve all stock purchases from the database
            // Include the related bank account and stock
            // Sort the purchases by StockPurchaseID
            List<StockPurchase> stockPurchases = _context.StockPurchases
                .Include(p => p.Account)
                .Include(p => p.Stock)
                .OrderBy(p => p.StockPurchaseID)
                .ToList();

            // Send the list of stock purchases to the view
            return View(stockPurchases);
        }
    }
}
