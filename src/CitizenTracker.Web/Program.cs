using CitizenTracker.Web.Data;
using CitizenTracker.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services (what the app can hand out through dependency injection) ----------

// The connection string comes from appsettings.json. On the live server an app setting
// can override it (e.g. to put the database file in a folder that survives restarts).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddRazorPages();

// Scoped = one RequestService per web request, sharing that request's AppDbContext.
builder.Services.AddScoped<IRequestService, RequestService>();

var app = builder.Build();

// ---------- Startup: create or upgrade the database ----------

// Applies any migrations not yet applied, creating the SQLite file if needed.
// This is why a fresh clone needs no manual database setup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// ---------- The pipeline every web request passes through, in order ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
