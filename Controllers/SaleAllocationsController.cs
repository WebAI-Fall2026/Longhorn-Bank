using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of sale allocations (the "List" view for this entity)
    public class SaleAllocationsController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public SaleAllocationsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /SaleAllocations
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<SaleAllocation> saleAllocations = _context.SaleAllocations
                .OrderBy(a => a.SaleAllocationID)
                .ToList();

            return View(saleAllocations);
        }
    }
}
