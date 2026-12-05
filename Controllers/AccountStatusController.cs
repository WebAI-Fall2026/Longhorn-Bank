using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LonghornBank.Controllers
{
    // Two simple pages that explain WHY someone is blocked.
    public class AccountStatusController : Controller
    {
        // Shown to a customer whose profile was disabled and who tried to change an account
        // GET: AccountStatus/Disabled
        [Authorize(Roles = "Customer")]
        public IActionResult Disabled()
        {
            return View();
        }

        // Shown to a terminated employee or admin after they are signed out.
        // [AllowAnonymous] because they are already logged out by the time they see it.
        // GET: AccountStatus/Deactivated
        [AllowAnonymous]
        public IActionResult Deactivated()
        {
            return View();
        }
    }
}
