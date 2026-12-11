using ContentPlanner.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Every POST must carry the anti-forgery token the form tag helper adds (CSRF protection).
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton(TimeProvider.System);

// Database: SQL Server by default (LocalDB on a dev machine), or SQLite when
// Database:Provider is "Sqlite", which needs nothing installed and is what the tests use.
var provider = builder.Configuration["Database:Provider"] ?? "SqlServer";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=contentplanner.db");
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
});

var app = builder.Build();

// Create the schema on first run and add demo data (skipped if any clients exist).
if (!app.Configuration.GetValue<bool>("Database:SkipInitialise"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (app.Configuration.GetValue("Database:SeedDemoData", true))
        SeedData.EnsureSeeded(db, app.Services.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseRouting();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "review",
    pattern: "review/{token}/{action=Index}/{id?}",
    defaults: new { controller = "Review" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Lets the integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;
