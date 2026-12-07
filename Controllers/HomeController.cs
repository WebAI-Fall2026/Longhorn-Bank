
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace LonghornBank.Controllers
{
    public class HomeController : Controller
    {
        // ==========================================
        // DISPLAY THE HOME PAGE
        // ==========================================

        // Allow visitors to access the home page
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Index()
        {
            // Check whether the user is logged in
            if (User.Identity?.IsAuthenticated == true)
            {
                // Redirect customers to their bank accounts
                if (User.IsInRole("Customer"))
                {
                    return RedirectToAction("Index", "Accounts");
                }

                // Employees and admins go to their dashboard
                if (User.IsInRole("Admin") || User.IsInRole("Employee"))
                {
                    return RedirectToAction("Index", "Dashboard");
                }
            }

            // Display the home page
            return View();
        }
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }
    }
}
