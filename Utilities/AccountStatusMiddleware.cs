using Microsoft.AspNetCore.Identity;

using LonghornBank.Models;

namespace LonghornBank.Utilities
{
    // "Middleware" is code that runs on EVERY request, before the page is chosen.
    //
    // Project rule: a terminated employee (or admin) must be blocked from logging in and must see an
    // appropriate message. IsActive = false on an employee means "terminated". Their record stays in
    // the database in case they are re-hired.
    //
    // How it works: if a logged-in employee/admin is inactive, we sign them out and send them to a
    // page that explains why. Even if they type the right password, they never get into the site.
    public class AccountStatusMiddleware
    {
        private readonly RequestDelegate _next;

        public AccountStatusMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        // UserManager and SignInManager are created fresh for each request, so ASP.NET passes them
        // in here (not through the constructor above).
        public async Task InvokeAsync(HttpContext context, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            if (context.User.Identity?.IsAuthenticated == true &&
                (context.User.IsInRole("Employee") || context.User.IsInRole("Admin")))
            {
                string path = context.Request.Path.Value ?? "";

                // Do not interfere with the explanation page itself (that would loop forever)
                // or with the sign-out page
                bool isExemptPage =
                    path.StartsWith("/AccountStatus/Deactivated", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Identity/Account/Logout", StringComparison.OrdinalIgnoreCase);

                if (isExemptPage == false)
                {
                    AppUser? staffMember = await userManager.GetUserAsync(context.User);

                    if (staffMember != null && staffMember.IsActive == false)
                    {
                        // End their login session, then show the explanation page
                        await signInManager.SignOutAsync();
                        context.Response.Redirect("/AccountStatus/Deactivated");
                        return;
                    }
                }
            }

            // Everyone else continues on to the page they asked for
            await _next(context);
        }
    }
}
