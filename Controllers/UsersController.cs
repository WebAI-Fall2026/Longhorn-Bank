using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Only employees and admins can access user management
    [Authorize(Roles = "Employee,Admin")]
    public class UsersController : Controller
    {
        // Connection to the database
        private readonly AppDbContext _context;

        // Constructor: dependency injection
        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Users/Index
        public IActionResult Index()
        {
            // Retrieve users from the database
            List<AppUser> users = _context.Users
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToList();

            // Employees can only view customers
            // Admins can view all users
            if (User.IsInRole("Admin") == false)
            {
                users = users
                    .Where(u => u.UserType == UserType.Customer)
                    .ToList();
            }

            // Pass the list of users to the view
            return View(users);
        }
    }
}