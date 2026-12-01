using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

using LonghornBank.Models;

namespace LonghornBank.Controllers
{
    // Customer registration and profile management
    [Authorize(Roles = "Customer")]
    public class CustomerController : Controller
    {
        // UserManager manages Identity users
        private readonly UserManager<AppUser> _userManager;

        // SignInManager handles signing users in
        private readonly SignInManager<AppUser> _signInManager;

        // Constructor: dependency injection
        public CustomerController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: Customer/Register
        // Visitors do not need to be logged in to register
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            // Prevent logged-in users from registering again
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Customer/Register
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            // Prevent logged-in users from registering again
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            // Birthday cannot be in the future
            if (model.Birthday > DateTime.Today)
            {
                ModelState.AddModelError("Birthday",
                    "Birthday cannot be in the future.");
            }

            // Check the information entered on the form
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Create a new AppUser object
            AppUser newUser = new AppUser();

            // Copy the registration information
            newUser.FirstName = model.FirstName;
            newUser.MiddleInitial = model.MiddleInitial;
            newUser.LastName = model.LastName;
            newUser.Street = model.Street;
            newUser.City = model.City;
            newUser.State = model.State;
            newUser.ZipCode = model.ZipCode;
            newUser.PhoneNumber = model.PhoneNumber;
            newUser.Birthday = model.Birthday;

            // Email is also the username
            newUser.Email = model.Email;
            newUser.UserName = model.Email;

            // New users are always active customers
            newUser.UserType = UserType.Customer;
            newUser.IsActive = true;

            // Create the user using ASP.NET Identity
            IdentityResult result = await _userManager
                .CreateAsync(newUser, model.Password);

            if (result.Succeeded)
            {
                // Assign the Customer role
                IdentityResult roleResult = await _userManager
                    .AddToRoleAsync(newUser, "Customer");

                // Only sign in if the role was assigned
                if (roleResult.Succeeded)
                {
                    await _signInManager.SignInAsync(
                        newUser, isPersistent: false);

                    // Temporarily redirect to My Accounts
                    // We will add account applications next
                    // New customers must apply for a banking product
                    // immediately after creating their profile
                    return RedirectToAction("Apply", "Accounts");
                }

                // Remove incomplete registration if role assignment fails
                IdentityResult deleteResult = await _userManager
                    .DeleteAsync(newUser);

                if (deleteResult.Succeeded == false)
                {
                    ModelState.AddModelError("",
                        "Registration could not be completed. Contact support.");
                }

                foreach (IdentityError error in roleResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            else
            {
                // Display registration errors
                foreach (IdentityError error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            return View(model);
        }

        // GET: Customer/Profile
        public async Task<IActionResult> Profile()
        {
            // Retrieve the currently logged-in customer
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Display the customer's personal information
            return View(customer);
        }

        // GET: Customer/EditProfile
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            // Retrieve the currently logged-in customer
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Copy editable information into the view model
            ProfileViewModel model = new ProfileViewModel();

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

        // POST: Customer/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            ProfileViewModel model)
        {
            // Check the information entered on the form
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Retrieve the currently logged-in customer
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Update only the permitted properties
            customer.FirstName = model.FirstName;
            customer.MiddleInitial = model.MiddleInitial;
            customer.LastName = model.LastName;
            customer.Street = model.Street;
            customer.City = model.City;
            customer.State = model.State;
            customer.ZipCode = model.ZipCode;
            customer.PhoneNumber = model.PhoneNumber;

            // Save changes using Identity
            IdentityResult result = await _userManager
                .UpdateAsync(customer);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Your profile has been updated.";

                return RedirectToAction("Profile");
            }

            // Display errors if the update failed
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // GET: Customer/ChangePassword
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: Customer/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            // Verify the form is valid
            if (ModelState.IsValid == false)
            {
                return View(model);
            }

            // Retrieve the currently logged-in customer
            AppUser? customer = await _userManager.GetUserAsync(User);

            if (customer == null)
            {
                return NotFound();
            }

            // Identity verifies the old password before changing it
            IdentityResult result = await _userManager
                .ChangePasswordAsync(customer,
                    model.OldPassword, model.NewPassword);

            if (result.Succeeded)
            {
                // Refresh the customer's login session
                await _signInManager.RefreshSignInAsync(customer);

                TempData["SuccessMessage"] =
                    "Your password has been changed.";

                return RedirectToAction("Profile");
            }

            // Display errors such as an incorrect old password
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }
    }
}