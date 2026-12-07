
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

using LonghornBank.DAL;
using LonghornBank.Models;
using LonghornBank.Services;
using LonghornBank.Utilities;

// Create the web application builder
var builder = WebApplication.CreateBuilder(args);

// ==========================================
// PART 1: CONFIGURE MVC
// ==========================================

builder.Services.AddControllersWithViews(options =>
{
    // Runs before every action: stops a customer whose profile is DISABLED from changing their accounts
    options.Filters.Add<DisabledCustomerFilter>();
});
builder.Services.AddRazorPages();

// ==========================================
// PART 2: DATABASE CONNECTION
// ==========================================

// Connection string for the group's Azure database
String connectionString = "Server=tcp:fa26kaileycartwright.database.windows.net,1433;Initial Catalog=Group2LonghornBank;Persist Security Info=False;User ID=MISAdmin;Password=Password123;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;";

// Connect the application to Azure SQL
builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlServer(connectionString));

// ==========================================
// PART 3: CONFIGURE IDENTITY
// ==========================================

// Use AppUser for users and IdentityRole for roles
builder.Services.AddDefaultIdentity<AppUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.Configure<IdentityOptions>(options =>
{
    // Password requirements
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;

    // Allowed username characters
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    // Prevent duplicate email addresses
    options.User.RequireUniqueEmail = true;
});

// ==========================================
// PART 4: CONFIGURE LOGIN COOKIES
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    // Protect the login cookie
    options.Cookie.HttpOnly = true;

    // Session expiration
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    options.SlidingExpiration = true;

    // Login and access denied pages
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath =
        "/Identity/Account/AccessDenied";
});
// Register the email service used by the controllers.
builder.Services.AddScoped<IBankEmailSender, SmtpBankEmailSender>();

// Register the live stock-price and Gemini services.
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IStockPriceService, StockPriceService>();
builder.Services.AddScoped<IGeminiService, GeminiService>();

// Build the application.
var app = builder.Build();

// ==========================================
// PART 5: ERROR HANDLING
// ==========================================

// Display detailed errors only during development
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseStatusCodePages();

// Allow CSS, JavaScript, and images
app.UseStaticFiles();

// Enable routing
app.UseRouting();

// Identify the logged-in user
app.UseAuthentication();

// A terminated employee or admin (IsActive = false) is signed out and shown an explanation page,
// so they cannot use the staff area even with the right password. This must come right after
// UseAuthentication, because it needs to know who is logged in.
app.UseMiddleware<AccountStatusMiddleware>();

// Check user permissions
app.UseAuthorization();

// ==========================================
// PART 6: PROTECT DEFAULT IDENTITY PAGES
// ==========================================

app.Use(async (context, next) =>
{
    // Retrieve the requested URL
    string path = context.Request.Path.Value ?? "";

    // Redirect default registration to our custom page
    if (path.TrimEnd('/').Equals(
        "/Identity/Account/Register",
        StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/Customer/Register");
        return;
    }

    // Prevent users from bypassing custom profile pages
    if (context.Request.Path.StartsWithSegments(
        "/Identity/Account/Manage"))
    {
        // Customers use our custom profile page
        if (context.User.IsInRole("Customer"))
        {
            context.Response.Redirect("/Customer/Profile");
        }
        else
        {
            // Employee and admin profile pages
            // will be implemented separately
            context.Response.Redirect("/");
        }

        return;
    }

    // Continue processing other requests
    await next.Invoke();
});

// ==========================================
// PART 7: CURRENCY FORMATTING
// ==========================================

app.Use(async (context, next) =>
{
    CultureInfo.CurrentCulture =
        CultureInfo.CreateSpecificCulture("en-US");

    CultureInfo.CurrentUICulture =
        CultureInfo.CurrentCulture;

    await next.Invoke();
});

// ==========================================
// PART 8: CONFIGURE ROUTES
// ==========================================

// Default MVC route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Enable Identity login and logout pages
app.MapRazorPages();

// Start the application
app.Run();
