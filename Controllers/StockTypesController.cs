
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only admins can currently access stock types
    [Authorize(Roles = "Admin")]
    public class StockTypesController : Controller
    {
        // Database connection
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public StockTypesController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // DISPLAY ALL STOCK TYPES
        // ==========================================

        // GET: /StockTypes/Index
        [HttpGet]
        public IActionResult Index()
        {
            // Retrieve all stock types from the database
            // Sort the stock types by StockTypeID
            List<StockType> stockTypes = _context.StockTypes
                .OrderBy(t => t.StockTypeID)
                .ToList();

            // Send the list of stock types to the view
            return View(stockTypes);
        }
    }
}
