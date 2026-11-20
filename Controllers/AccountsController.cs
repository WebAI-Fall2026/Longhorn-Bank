using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Shows the list of accounts (the "List" view for this entity)
    public class AccountsController : Controller
    {
        // _context is our connection to the database; ASP.NET gives it to us automatically
        private readonly AppDbContext _context;

        public AccountsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Accounts
        public IActionResult Index()
        {
            // Get every row from the table. Include(...) also loads the related rows we show in the list
            // (for example the account's owner). OrderBy keeps the list in a predictable order.
            List<Account> accounts = _context.Accounts
                .Include(a => a.User)
                .Include(a => a.ApprovedBy)
                .OrderBy(a => a.AccountNumber)
                .ToList();

            return View(accounts);
        }
    }
}
