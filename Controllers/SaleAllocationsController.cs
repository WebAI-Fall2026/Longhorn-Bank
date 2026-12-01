
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only admins can currently access all sale allocations
    [Authorize(Roles = "Admin")]
    public class SaleAllocationsController : Controller
    {
        // Database connection
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public SaleAllocationsController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // DISPLAY ALL SALE ALLOCATIONS
        // ==========================================

        // GET: /SaleAllocations/Index
        [HttpGet]
        public IActionResult Index()
        {
            // Retrieve all sale allocations from the database
            // Sort the allocations by SaleAllocationID
            List<SaleAllocation> saleAllocations =
                _context.SaleAllocations
                .OrderBy(a => a.SaleAllocationID)
                .ToList();

            // Send the list of sale allocations to the view
            return View(saleAllocations);
        }
    }
}
