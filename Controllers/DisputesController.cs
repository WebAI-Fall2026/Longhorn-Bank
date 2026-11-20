using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of disputes (the "List" view for this entity)
    public class DisputesController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public DisputesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Disputes
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<Dispute> disputes = _context.Disputes
                .Include(d => d.SubmittedBy)
                .Include(d => d.ResolvedBy)
                .OrderBy(d => d.DisputeID)
                .ToList();

            return View(disputes);
        }
    }
}
