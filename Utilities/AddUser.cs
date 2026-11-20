using Microsoft.AspNetCore.Identity;
using System.Text;

using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Utilities
{
    public static class AddUser
    {
        // Adds one user (with their password and role). If the email already exists, it UPDATES
        // that user instead, so running the seed twice never creates duplicate users.
        public async static Task<IdentityResult> AddUserWithRoleAsync(AddUserModel aum, UserManager<AppUser> userManager, AppDbContext _context)
        {
            //check to see if the user already exists in the database
            AppUser? dbUser = await userManager.FindByEmailAsync(aum.User.Email!);

            //create a variable for result
            IdentityResult result;

            //if user hasn't been created, then add them
            if (dbUser == null)
            {
                try
                {
                    //NOTE: Attempt to add the user using the UserManager.
                    //The UserManager turns the plain password into a secure hash for us.
                    result = await userManager.CreateAsync(aum.User, aum.Password);
                }
                catch (Exception ex)
                {
                    StringBuilder msg = new StringBuilder();
                    msg.Append("There was an error adding the user with the email ");
                    msg.Append(aum.User.Email);
                    msg.Append(". This often happens because you are missing a required field on AppUser");
                    throw new Exception(msg.ToString(), ex);
                }

                //if the user was not added successfully, throw an exception so we know what happened
                if (result.Succeeded == false)
                {
                    //Create a new string builder object to hold the error message(s)
                    StringBuilder msg = new StringBuilder();

                    //loop through all of the errors and add them to the message
                    foreach (var error in result.Errors)
                    {
                        msg.AppendLine(error.Description);
                    }

                    throw new Exception("This user can't be added (" + aum.User.Email + "): " + msg.ToString());
                }

                dbUser = await userManager.FindByEmailAsync(aum.User.Email!);

                if (dbUser == null)
                {
                    throw new Exception("The user was added but could not be found again: " + aum.User.Email);
                }
            }
            else //user is already in database, update the fields
            {
                //update the fields that we inherit from identity (email and user name do not change)
                dbUser.PhoneNumber = aum.User.PhoneNumber;

                //update every field that we added to AppUser
                dbUser.FirstName = aum.User.FirstName;
                dbUser.MiddleInitial = aum.User.MiddleInitial;
                dbUser.LastName = aum.User.LastName;
                dbUser.Street = aum.User.Street;
                dbUser.City = aum.User.City;
                dbUser.State = aum.User.State;
                dbUser.ZipCode = aum.User.ZipCode;
                dbUser.Birthday = aum.User.Birthday;
                dbUser.UserType = aum.User.UserType;
                dbUser.IsActive = aum.User.IsActive;

                //update the database
                _context.Update(dbUser);
                _context.SaveChanges();

                //reset the password: generate a reset token, then use it to set the password
                var token = await userManager.GeneratePasswordResetTokenAsync(dbUser);
                result = await userManager.ResetPasswordAsync(dbUser, token, aum.Password);
            }

            //Add the user to the role specified in the AddUserModel
            if (await userManager.IsInRoleAsync(dbUser, aum.RoleName) == false)
            {
                await userManager.AddToRoleAsync(dbUser, aum.RoleName);
            }

            return result;
        }
    }

    // A small "package" that holds everything we need to add one user:
    // the AppUser object, the plain-text password, and the name of their role
    public class AddUserModel
    {
        public AppUser User { get; set; } = new AppUser();
        public String Password { get; set; } = string.Empty;
        public String RoleName { get; set; } = string.Empty;
    }
}
