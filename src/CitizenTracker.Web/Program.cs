using CitizenTracker.Web.Data;
using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services (what the app can hand out through dependency injection) ----------

// The connection string comes from appsettings.json. On the live server an app setting
// can override it (e.g. to put the database file in a folder that survives restarts).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

// ASP.NET Core Identity: user accounts, hashed passwords, roles and the login cookie.
builder.Services
    .AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
        // After 5 wrong passwords the account is locked for a few minutes, to slow down guessing.
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StaffOnly", policy => policy.RequireRole(Roles.Staff));
    options.AddPolicy("CitizenOnly", policy => policy.RequireRole(Roles.Citizen));
});

// Who may open which pages, all in one place. A new page in these folders is protected automatically.
// Not logged in -> sent to /Account/Login. Logged in with the wrong role -> /Account/AccessDenied.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Staff", "StaffOnly");
    options.Conventions.AuthorizeFolder("/Report", "CitizenOnly");
    options.Conventions.AuthorizeFolder("/MyRequests", "CitizenOnly");
});

// Scoped = one RequestService per web request, sharing that request's AppDbContext.
builder.Services.AddScoped<IRequestService, RequestService>();

var app = builder.Build();

// ---------- Startup: create or upgrade the database and make sure the roles exist ----------

using (var scope = app.Services.CreateScope())
{
    // Applies any migrations not yet applied, creating the SQLite file if needed.
    // This is why a fresh clone needs no manual database setup.
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // Sign-up puts every new user in a role, so both roles must exist first.
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { Roles.Staff, Roles.Citizen })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}

// ---------- The pipeline every web request passes through, in order ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Authentication reads the login cookie (who are you?). Authorization then checks the role (are you allowed?).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
