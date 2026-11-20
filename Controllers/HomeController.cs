using Microsoft.AspNetCore.Mvc;

namespace LonghornBank.Controllers
{
    // The home page. The starter's Error() action was removed because the project now uses
    // the class-style Error page, which the Seed controller shows when something goes wrong.
    public class HomeController : Controller
    {
        // Shows the home page (Views/Home/Index.cshtml)
        public IActionResult Index()
        {
            return View();
        }
    }
}
