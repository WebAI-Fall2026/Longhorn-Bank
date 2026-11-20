//add a using statement for currency
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

//Our project's namespaces: DAL holds AppDbContext, Models holds AppUser and our entity classes
using LonghornBank.DAL;
using LonghornBank.Models;

//create a web application builder
var builder = WebApplication.CreateBuilder(args);

// Add services to the container (this turns on MVC: controllers + views)
builder.Services.AddControllersWithViews();

//TODO: Replace this PLACEHOLDER with our real Azure connection string once we get
//the server name, database name, login, and password from the TA/groupmates.
//It is correctly formatted so the project still builds and a migration can be created.
String connectionString = "Server=tcp:fa26kaileycartwright.database.windows.net,1433;Initial Catalog=Group2LonghornBank;Persist Security Info=False;User ID=MISAdmin;Password=Password123;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;";

//NOTE: This tells your application how to get a connection to the database
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

//NOTE: You need this line for including Identity in your project.
//AppUser is our single User entity; IdentityRole is Identity's built-in role table.
builder.Services.AddDefaultIdentity<AppUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.Configure<IdentityOptions>(options =>
{
    // Password settings. Relaxed because the supplied seed passwords are short,
    // all-lowercase words (Identity's default rules would reject them).
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;

    // User settings.
    options.User.AllowedUserNameCharacters =
    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;   // two users can't share an email
});

builder.Services.ConfigureApplicationCookie(options =>
{
    // Cookie settings
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);

    // Where people are sent to log in or when they lack permission.
    // (The Account controller for these pages gets added in a later milestone.)
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
});

//build the app
var app = builder.Build();

//These lines allow you to see more detailed error messages
app.UseDeveloperExceptionPage();
app.UseStatusCodePages();

//This line allows you to use static pages like style sheets and images
app.UseStaticFiles();

//This marks the position in the middleware pipeline where a routing decision is made for a URL.
app.UseRouting();

//Identity: "who are you?" (Authentication) must come before "are you allowed?" (Authorization)
app.UseAuthentication();
app.UseAuthorization();

//This allows the data annotations for currency to work on Macs
app.Use(async (context, next) =>
{
    CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CreateSpecificCulture("en-US");
    CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;

    await next.Invoke();
});

//Default route: Home controller, Index action, optional id
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();