using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Employees and admins use this controller to manage CUSTOMER profiles:
    // search the customer list, edit a profile, set a new password, and enable or disable a profile.
    // [Authorize(Roles = "Employee,Admin")] keeps customers out of every page here.
    [Authorize(Roles = "Employee,Admin")]
    public class ManageCustomersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public ManageCustomersController(AppDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // PART 1: THE CUSTOMER LIST (with search)
        // ==========================================

        // GET: ManageCustomers?search=baker
        [HttpGet]
        public IActionResult Index(string? search)
        {
            // Start with ALL customers. Employees and admins are in the same table, so we filter
            // by UserType to make sure staff never appear (or get edited) on this page.
            IQueryable<AppUser> query = _context.Users.Where(u => u.UserType == UserType.Customer);

            int totalCustomers = query.Count();

            // If something was typed in the search box, match it against name or email
            if (String.IsNullOrWhiteSpace(search) == false)
            {
                string term = search.Trim();

                query = query.Where(u => u.FirstName.Contains(term) ||
                                         u.LastName.Contains(term) ||
                                         (u.Email != null && u.Email.Contains(term)));
            }

            List<AppUser> customers = query
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToList();

            // Sent to the view so it can show "Displaying X of Y customers" and keep the search text
            ViewData["Search"] = search;
            ViewData["TotalCustomers"] = totalCustomers;

            return View(customers);
        }

        // ==========================================
        // PART 2: EDIT A CUSTOMER'S PROFILE
        // ==========================================

        // GET: ManageCustomers/Edit/{customer id}
        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            AppUser? customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            // Copy the customer's current information into the form
            EditCustomerViewModel model = new EditCustomerViewModel();
            model.CustomerID = customer.Id;
            model.Email = customer.Email;
            model.FirstName = customer.FirstName;
            model.MiddleInitial = customer.MiddleInitial;
            model.LastName = customer.LastName;
            model.Street = customer.Street;
            model.City = customer.City;
            model.State = customer.State;
            model.ZipCode = customer.ZipCode;
            model.PhoneNumber = customer.PhoneNumber ?? "";

            return View(model);
        }

        // POST: ManageCustomers/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditCustomerViewModel model)
        {
            // Re-load the customer from the database; never trust the hidden ID alone
            AppUser? customer = await FindCustomerAsync(model.CustomerID);

            if (customer == null)
            {
                return NotFound();
            }

            // Did the form pass the validation rules (required fields, phone format, and so on)?
            if (ModelState.IsValid == false)
            {
                model.Email = customer.Email;    // email is display-only, so put it back
                return View(model);
            }

            // Change ONLY the fields staff are allowed to change.
            // Email (the username) and birthday are never changed here.
            customer.FirstName = model.FirstName;
            customer.MiddleInitial = model.MiddleInitial;
            customer.LastName = model.LastName;
            customer.Street = model.Street;
            customer.City = model.City;
            customer.State = model.State;
            customer.ZipCode = model.ZipCode;
            customer.PhoneNumber = model.PhoneNumber;

            IdentityResult result = await _userManager.UpdateAsync(customer);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "The profile for " + customer.FirstName + " " + customer.LastName + " was updated.";
                return RedirectToAction(nameof(Index));
            }

            // If Identity rejected the change, show its messages on the form
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            model.Email = customer.Email;
            return View(model);
        }

        // ==========================================
        // PART 3: SET A NEW PASSWORD (no old password needed)
        // ==========================================

        // GET: ManageCustomers/ResetPassword/{customer id}
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? id)
        {
            AppUser? customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            AdminResetPasswordViewModel model = new AdminResetPasswordViewModel();
            model.CustomerID = customer.Id;
            model.CustomerName = customer.FirstName + " " + customer.LastName;

            return View(model);
        }

        // POST: ManageCustomers/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
        {
            AppUser? customer = await FindCustomerAsync(model.CustomerID);

            if (customer == null)
            {
                return NotFound();
            }

            model.CustomerName = customer.FirstName + " " + customer.LastName;

            // Both boxes filled in, long enough, and matching?
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Identity will not let us set a password directly, so we ask it for a one-time
            // "reset token" and use that token to set the new password. This is the normal,
            // secure way to change a password without knowing the old one.
            string token = await _userManager.GeneratePasswordResetTokenAsync(customer);
            IdentityResult result = await _userManager.ResetPasswordAsync(customer, token, model.NewPassword!);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "A new password was set for " + customer.FirstName + " " + customer.LastName + ".";
                return RedirectToAction(nameof(Index));
            }

            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // ==========================================
        // PART 4: ENABLE OR DISABLE A CUSTOMER
        // ==========================================

        // A disabled customer can still log in, but cannot change their accounts
        // (that rule is enforced by DisabledCustomerFilter). Nothing is deleted, so
        // enabling the profile again restores everything.
        // POST: ManageCustomers/SetStatus/{customer id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(string id, bool enable)
        {
            AppUser? customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            customer.IsActive = enable;
            await _userManager.UpdateAsync(customer);

            TempData["SuccessMessage"] = customer.FirstName + " " + customer.LastName + "'s profile was " +
                (enable ? "enabled." : "disabled.");

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // HELPER METHOD
        // ==========================================

        // Finds a user by ID, but ONLY if that user is a customer.
        // This stops this page from being used to edit employees or admins.
        private async Task<AppUser?> FindCustomerAsync(string? id)
        {
            if (String.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            AppUser? user = await _userManager.FindByIdAsync(id);

            if (user == null || user.UserType != UserType.Customer)
            {
                return null;
            }

            return user;
        }
    }
}
