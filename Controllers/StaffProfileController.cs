using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // The "My Profile" pages for employees and admins (the customer version is CustomerController).
    // Project rule: an employee may change ONLY their address, phone number, and password, and
    // changing the password requires entering the old password again.
    // [Authorize(Roles = "Employee,Admin")] keeps customers out.
    [Authorize(Roles = "Employee,Admin")]
    public class StaffProfileController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public StaffProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // ==========================================
        // VIEW MY PROFILE
        // ==========================================

        // GET: StaffProfile
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            AppUser? me = await _userManager.GetUserAsync(User);

            if (me == null)
            {
                return NotFound();
            }

            // The page shows the profile. The password is never shown.
            return View(me);
        }

        // ==========================================
        // EDIT MY ADDRESS AND PHONE
        // ==========================================

        // GET: StaffProfile/Edit
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            AppUser? me = await _userManager.GetUserAsync(User);

            if (me == null)
            {
                return NotFound();
            }

            EditStaffProfileViewModel model = new EditStaffProfileViewModel();
            model.Street = me.Street;
            model.City = me.City;
            model.State = me.State;
            model.ZipCode = me.ZipCode;
            model.PhoneNumber = me.PhoneNumber;

            return View(model);
        }

        // POST: StaffProfile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditStaffProfileViewModel model)
        {
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            AppUser? me = await _userManager.GetUserAsync(User);

            if (me == null)
            {
                return NotFound();
            }

            // Change ONLY what the project allows: address and phone
            me.Street = model.Street!.Trim();
            me.City = model.City!.Trim();
            me.State = model.State!.Trim();
            me.ZipCode = model.ZipCode!;
            me.PhoneNumber = model.PhoneNumber;

            IdentityResult result = await _userManager.UpdateAsync(me);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your profile was updated.";
                return RedirectToAction(nameof(Index));
            }

            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // ==========================================
        // CHANGE MY PASSWORD (old password required)
        // ==========================================

        // GET: StaffProfile/ChangePassword
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // POST: StaffProfile/ChangePassword
        // Uses the same ChangePasswordViewModel as the customer page: old password once, new password twice.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            AppUser? me = await _userManager.GetUserAsync(User);

            if (me == null)
            {
                return NotFound();
            }

            // Identity checks the old password before changing it
            IdentityResult result = await _userManager.ChangePasswordAsync(me, model.OldPassword, model.NewPassword);

            if (result.Succeeded)
            {
                // Refresh the login so the employee stays signed in after the change
                await _signInManager.RefreshSignInAsync(me);

                TempData["SuccessMessage"] = "Your password was changed.";
                return RedirectToAction(nameof(Index));
            }

            // Show problems such as a wrong old password
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }
    }
}
