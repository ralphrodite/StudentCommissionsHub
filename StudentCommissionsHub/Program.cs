using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // Retry when the database is briefly unavailable. Azure SQL's free database pauses when
    // nobody uses it, and the first request after that has to wait for it to wake up.
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// Saves profile pictures as files in wwwroot/uploads/profiles.
builder.Services.AddSingleton<ProfilePhotoStore>();

// Re-check logged-in users every minute, so a suspended student is signed out quickly
// (the admin's Suspend button changes their security stamp).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

var app = builder.Build();

// Create or update the database tables when the app starts, so a new database
// (such as the one on Azure) gets every migration without running Update-Database by hand.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
}
await DbSeeder.SeedAdminAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Show a friendly page instead of a blank one when a page returns an error code,
// for example 404 when a listing or profile doesn't exist.
app.UseStatusCodePagesWithReExecute("/Home/StatusError", "?code={0}");

app.UseHttpsRedirection();
// Serves files created while the app runs (profile pictures in wwwroot/uploads).
// MapStaticAssets below only serves files that existed when the app was built.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
