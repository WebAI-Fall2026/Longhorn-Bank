using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Admin-only pages for managing STAFF: hire (create) an employee, edit one, set a new password,
    // and terminate or reinstate one. The instructor confirmed on Slack that admins can also
    // edit and terminate OTHER admins, so this list shows both employees and admins.
    // [Authorize(Roles = "Admin")] keeps employees and customers out of every page here.
    [Authorize(Roles = "Admin")]
    public class ManageEmployeesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public ManageEmployeesController(AppDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // PART 1: LIST ALL STAFF
        // ==========================================

        // GET: ManageEmployees
        [HttpGet]
        public IActionResult Index()
        {
            // Staff are every user whose type is Employee or Admin (customers are never listed here)
            List<AppUser> staff = _context.Users
                .Where(u => u.UserType == UserType.Employee || u.UserType == UserType.Admin)
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToList();

            // The page hides the Terminate button on the admin's OWN row so nobody locks themselves out
            ViewData["CurrentUserId"] = _userManager.GetUserId(User);

            return View(staff);
        }

        // ==========================================
        // PART 2: CREATE A NEW EMPLOYEE
        // ==========================================

        // GET: ManageEmployees/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateEmployeeViewModel());
        }

        // POST: ManageEmployees/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateEmployeeViewModel model)
        {
            // This page can only create staff. Never allow a "Customer" to be created through it.
            if (model.UserType != UserType.Employee && model.UserType != UserType.Admin)
            {
                ModelState.AddModelError(nameof(model.UserType), "Please choose Employee or Admin.");
            }

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Build the new user. The email is also the username.
            AppUser employee = new AppUser();
            employee.UserName = model.Email!.Trim();
            employee.Email = model.Email.Trim();
            employee.FirstName = model.FirstName!.Trim();
            employee.MiddleInitial = model.MiddleInitial;
            employee.LastName = model.LastName!.Trim();
            employee.Street = model.Street!.Trim();
            employee.City = model.City!.Trim();
            employee.State = model.State!.Trim();
            employee.ZipCode = model.ZipCode!;
            employee.PhoneNumber = model.PhoneNumber;
            employee.Birthday = model.Birthday;
            employee.UserType = model.UserType;
            employee.IsActive = true;

            // Identity saves the user and securely hashes the password. It also refuses a
            // duplicate email, and we show whatever it says if something is wrong.
            IdentityResult result = await _userManager.CreateAsync(employee, model.Password!);

            if (result.Succeeded == false)
            {
                foreach (IdentityError error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            // Put the new user in the matching Identity role ("Employee" or "Admin").
            // The role is what unlocks the staff pages.
            IdentityResult roleResult = await _userManager.AddToRoleAsync(employee, model.UserType.ToString());

            if (roleResult.Succeeded == false)
            {
                // Without a role the account would be useless, so undo the creation and report why
                await _userManager.DeleteAsync(employee);

                foreach (IdentityError error in roleResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            TempData["SuccessMessage"] = "The new " + model.UserType.ToString().ToLower() + " " +
                employee.FirstName + " " + employee.LastName + " was created.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // PART 3: EDIT AN EMPLOYEE (everything except the email)
        // ==========================================

        // GET: ManageEmployees/Edit/{employee id}
        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            AppUser? employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            EditEmployeeViewModel model = new EditEmployeeViewModel();
            model.EmployeeID = employee.Id;
            model.Email = employee.Email;
            model.FirstName = employee.FirstName;
            model.MiddleInitial = employee.MiddleInitial;
            model.LastName = employee.LastName;
            model.Street = employee.Street;
            model.City = employee.City;
            model.State = employee.State;
            model.ZipCode = employee.ZipCode;
            model.PhoneNumber = employee.PhoneNumber ?? "";
            model.Birthday = employee.Birthday;

            return View(model);
        }

        // POST: ManageEmployees/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditEmployeeViewModel model)
        {
            // Re-load from the database; never trust the hidden ID alone
            AppUser? employee = await FindStaffAsync(model.EmployeeID);

            if (employee == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid == false)
            {
                model.Email = employee.Email;    // display-only, so put it back
                return View(model);
            }

            // Everything EXCEPT the email can be changed
            employee.FirstName = model.FirstName;
            employee.MiddleInitial = model.MiddleInitial;
            employee.LastName = model.LastName;
            employee.Street = model.Street;
            employee.City = model.City;
            employee.State = model.State;
            employee.ZipCode = model.ZipCode;
            employee.PhoneNumber = model.PhoneNumber;
            employee.Birthday = model.Birthday;

            IdentityResult result = await _userManager.UpdateAsync(employee);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "The profile for " + employee.FirstName + " " + employee.LastName + " was updated.";
                return RedirectToAction(nameof(Index));
            }

            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            model.Email = employee.Email;
            return View(model);
        }

        // ==========================================
        // PART 4: SET A NEW PASSWORD (no old password needed)
        // ==========================================

        // GET: ManageEmployees/ResetPassword/{employee id}
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? id)
        {
            AppUser? employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            ResetEmployeePasswordViewModel model = new ResetEmployeePasswordViewModel();
            model.EmployeeID = employee.Id;
            model.EmployeeName = employee.FirstName + " " + employee.LastName;

            return View(model);
        }

        // POST: ManageEmployees/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetEmployeePasswordViewModel model)
        {
            AppUser? employee = await FindStaffAsync(model.EmployeeID);

            if (employee == null)
            {
                return NotFound();
            }

            model.EmployeeName = employee.FirstName + " " + employee.LastName;

            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Identity will not set a password directly, so we get a one-time reset token and use it.
            // This is the normal, secure way to change a password without knowing the old one.
            string token = await _userManager.GeneratePasswordResetTokenAsync(employee);
            IdentityResult result = await _userManager.ResetPasswordAsync(employee, token, model.NewPassword!);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "A new password was set for " + employee.FirstName + " " + employee.LastName + ".";
                return RedirectToAction(nameof(Index));
            }

            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // ==========================================
        // PART 5: TERMINATE OR REINSTATE
        // ==========================================

        // "Terminated" means IsActive = false. Nothing is deleted, so the employee's information is
        // kept in case they are re-hired. A terminated employee is blocked from logging in by
        // AccountStatusMiddleware, and sees an explanation page instead.
        // POST: ManageEmployees/SetStatus/{employee id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(string id, bool enable)
        {
            AppUser? employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            // Safety rule: an admin cannot terminate THEMSELVES (they would be locked out immediately)
            if (enable == false && employee.Id == _userManager.GetUserId(User))
            {
                TempData["ErrorMessage"] = "You cannot terminate your own account.";
                return RedirectToAction(nameof(Index));
            }

            employee.IsActive = enable;
            await _userManager.UpdateAsync(employee);

            TempData["SuccessMessage"] = employee.FirstName + " " + employee.LastName +
                (enable ? " was reinstated." : " was terminated and can no longer log in.");

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // HELPER METHOD
        // ==========================================

        // Finds a user by ID, but ONLY if that user is an employee or admin.
        // This stops these pages from being used to edit customers.
        private async Task<AppUser?> FindStaffAsync(string? id)
        {
            if (String.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            AppUser? user = await _userManager.FindByIdAsync(id);

            if (user == null || (user.UserType != UserType.Employee && user.UserType != UserType.Admin))
            {
                return null;
            }

            return user;
        }
    }
}
