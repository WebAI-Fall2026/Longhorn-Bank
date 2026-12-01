
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only admins can access the complete list of disputes
    [Authorize(Roles = "Admin")]
    public class DisputesController : Controller
    {
        // Database connection
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public DisputesController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // DISPLAY ALL DISPUTES
        // ==========================================

        // GET: /Disputes/Index
        [HttpGet]
        public IActionResult Index()
        {
            // Retrieve all disputes from the database
            // Include the users who submitted and
            // resolved each dispute
            List<Dispute> disputes = _context.Disputes
                .Include(d => d.SubmittedBy)
                .Include(d => d.ResolvedBy)
                .OrderBy(d => d.DisputeID)
                .ToList();

            // Send the list of disputes to the view
            return View(disputes);
        }
    }
}
