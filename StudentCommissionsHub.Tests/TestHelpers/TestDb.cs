using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Tests.TestHelpers;

// Everything the controller tests need: a fresh database, test students, listings and
// commissions, and controllers that act as if a certain student is signed in.
public static class TestDb
{
    // Every test gets its own empty in-memory database, so one test can't affect another.
    // It is the same ApplicationDbContext the app uses, just not stored in SQL Server.
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated(); // adds the seed data: the two roles and the four categories
        return context;
    }

    // The real ASP.NET Core Identity UserManager, reading users from the test database.
    public static UserManager<ApplicationUser> CreateUserManager(ApplicationDbContext context)
    {
        return new UserManager<ApplicationUser>(
            new UserStore<ApplicationUser>(context),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!, // services: only needed for password reset tokens, which the tests don't use
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    // A student account with the Student role.
    public static ApplicationUser AddStudent(ApplicationDbContext context, string fullName, bool suspended = false)
    {
        var email = fullName.Replace(" ", ".").ToLowerInvariant() + "@iskolarngbayan.pup.edu.ph";
        var user = new ApplicationUser
        {
            FullName = fullName,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            IsSuspended = suspended
        };
        context.Users.Add(user);
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = "role-student" });
        context.SaveChanges();
        return user;
    }

    // A service listing. Category 1 is the seeded "Graphic Design".
    public static Service AddService(ApplicationDbContext context, ApplicationUser freelancer, string title,
        decimal price = 500, int days = 5, int categoryId = 1, bool active = true, DateTime? createdAt = null)
    {
        var service = new Service
        {
            FreelancerId = freelancer.Id,
            CategoryId = categoryId,
            Title = title,
            Description = "Test listing: " + title,
            StartingPrice = price,
            TurnaroundDays = days,
            IsActive = active,
            CreatedAt = createdAt ?? DateTime.Now
        };
        context.Services.Add(service);
        context.SaveChanges();
        return service;
    }

    // A commission request that is already at the given status.
    public static CommissionRequest AddCommission(ApplicationDbContext context, Service service, ApplicationUser client,
        CommissionStatus status = CommissionStatus.Pending)
    {
        var request = new CommissionRequest
        {
            ServiceId = service.ServiceId,
            ClientId = client.Id,
            Scope = "A test request",
            Budget = service.StartingPrice,
            Deadline = DateTime.Today.AddDays(7),
            Status = status
        };
        context.CommissionRequests.Add(request);
        context.SaveChanges();
        return request;
    }

    // Makes the controller act as if this user is signed in. Pass null for a guest.
    public static T SignIn<T>(T controller, ApplicationUser? user) where T : Controller
    {
        var identity = user == null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.Id) }, "Test");
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new NoTempDataStorage());
        return controller;
    }

    // TempData (the one-time messages like "Your request was sent") is kept in memory only.
    private class NoTempDataStorage : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
