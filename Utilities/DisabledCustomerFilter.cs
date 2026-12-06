using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

using LonghornBank.Models;

namespace LonghornBank.Utilities
{
    // An "action filter" is code that runs automatically BEFORE a controller action.
    // This one is registered once in Program.cs, so it covers the whole site without us having
    // to edit every controller.
    //
    // Project rule: a customer whose profile is DISABLED may still log in and look around, but may
    // not change their accounts: no transfers, no applying for accounts, no renaming accounts.
    // (Deposits, withdrawals, and later stock purchases and sales are blocked for the same reason.)
    public class DisabledCustomerFilter : IAsyncActionFilter
    {
        // The actions a disabled customer is NOT allowed to use, written as "Controller/Action".
        // When we add the stock buy/sell pages later, we add their names to this list.
        private static readonly string[] BlockedActions =
        {
            "Accounts/Rename",
            "Accounts/Apply",
            "Transactions/Deposit",
            "Transactions/Withdraw",
            "Transactions/Transfer",
            "Transactions/ConfirmTransfer",
            "Invest/Buy",
            "Sell/Order",
            "Sell/Review",
            "Sell/Confirm"
        };

        private readonly UserManager<AppUser> _userManager;

        // ASP.NET gives us the UserManager automatically (dependency injection)
        public DisabledCustomerFilter(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ClaimsPrincipal principal = context.HttpContext.User;

            // This rule only applies to logged-in customers
            if (principal.Identity?.IsAuthenticated == true && principal.IsInRole("Customer"))
            {
                // Which controller and action is about to run?
                string controller = context.RouteData.Values["controller"]?.ToString() ?? "";
                string action = context.RouteData.Values["action"]?.ToString() ?? "";
                string name = controller + "/" + action;

                bool isBlockedAction = BlockedActions.Any(b =>
                    string.Equals(b, name, StringComparison.OrdinalIgnoreCase));

                if (isBlockedAction)
                {
                    // Look up the customer to see whether an employee has disabled them
                    AppUser? customer = await _userManager.GetUserAsync(principal);

                    if (customer != null && customer.IsActive == false)
                    {
                        // Setting context.Result stops the action from running and sends the
                        // customer to a page explaining why
                        context.Result = new RedirectToActionResult("Disabled", "AccountStatus", null);
                        return;
                    }
                }
            }

            // Everything else runs normally
            await next();
        }
    }
}
