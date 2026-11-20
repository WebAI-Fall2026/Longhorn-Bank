using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of users (the "List" view for this entity)
    public class UsersController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Users
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<AppUser> users = _context.Users
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToList();

            return View(users);
        }
    }
}
