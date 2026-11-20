using Microsoft.AspNetCore.Identity;

namespace LonghornBank.Seeding
{
    // Creates the three Identity roles. Roles control who is ALLOWED to do what
    // (for example, only an Admin can approve a dispute). They are Identity's technical
    // table (AspNetRoles), not one of our business entities.
    public class SeedRoles
    {
        public static async Task AddAllRoles(RoleManager<IdentityRole> roleManager)
        {
            // if the Admin role doesn't exist, add it
            if (await roleManager.RoleExistsAsync("Admin") == false)
            {
                //this code uses the role manager object to create the Admin role
                await roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            // if the Customer role doesn't exist, add it
            if (await roleManager.RoleExistsAsync("Customer") == false)
            {
                await roleManager.CreateAsync(new IdentityRole("Customer"));
            }

            // if the Employee role doesn't exist, add it
            if (await roleManager.RoleExistsAsync("Employee") == false)
            {
                await roleManager.CreateAsync(new IdentityRole("Employee"));
            }
        }
    }
}
