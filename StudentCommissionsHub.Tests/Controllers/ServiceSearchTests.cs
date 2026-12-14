using Microsoft.AspNetCore.Mvc;
using StudentCommissionsHub.Controllers;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Controllers;

// Browse Services: ServiceController.SearchServices, opened by a guest.
[TestFixture]
public class ServiceSearchTests
{
    private ApplicationDbContext _context = null!;
    private ServiceController _controller = null!;
    private ApplicationUser _freelancer = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _controller = TestDb.SignIn(new ServiceController(_context, TestDb.CreateUserManager(_context)), user: null);
        _freelancer = TestDb.AddStudent(_context, "Test Freelancer");
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _context.Dispose();
    }

    // Runs the search and returns the titles found, in the order shown.
    private async Task<List<string>> SearchAsync(string? keyword = null, int? categoryId = null, decimal? maxPrice = null, int? maxDays = null)
    {
        var result = await _controller.SearchServices(keyword, categoryId, maxPrice, maxDays);
        var model = (ServiceSearchViewModel)((ViewResult)result).Model!;
        return model.Results.Select(s => s.Title).ToList();
    }

    [Test]
    public async Task SearchServices_HiddenListing_IsNotShown()
    {
        // Arrange
        TestDb.AddService(_context, _freelancer, "Logo Design");
        TestDb.AddService(_context, _freelancer, "Poster Layout", active: false);

        // Act
        var titles = await SearchAsync();

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Logo Design" }));
    }

    [Test]
    public async Task SearchServices_SuspendedStudentsListing_IsNotShown()
    {
        // Arrange: FR-11, listings of suspended accounts are hidden.
        var suspended = TestDb.AddStudent(_context, "Suspended Student", suspended: true);
        TestDb.AddService(_context, _freelancer, "Logo Design");
        TestDb.AddService(_context, suspended, "Video Edit");

        // Act
        var titles = await SearchAsync();

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Logo Design" }));
    }

    [Test]
    public async Task SearchServices_Keyword_FindsMatchingTitleOnly()
    {
        // Arrange
        TestDb.AddService(_context, _freelancer, "Logo Design");
        TestDb.AddService(_context, _freelancer, "Video Edit");

        // Act: SQL Server ignores capitals in searches; the in-memory test database doesn't, so the capitals match here.
        var titles = await SearchAsync(keyword: "Logo");

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Logo Design" }));
    }

    [Test]
    public async Task SearchServices_Category_ShowsOnlyThatCategory()
    {
        // Arrange: categories 1 and 2 are the seeded Graphic Design and Video Editing.
        TestDb.AddService(_context, _freelancer, "Logo Design", categoryId: 1);
        TestDb.AddService(_context, _freelancer, "Video Edit", categoryId: 2);

        // Act
        var titles = await SearchAsync(categoryId: 2);

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Video Edit" }));
    }

    [Test]
    public async Task SearchServices_NeedItIn3Days_LeavesOutSlowerListings()
    {
        // Arrange
        TestDb.AddService(_context, _freelancer, "Quick Logo", days: 2);
        TestDb.AddService(_context, _freelancer, "Full Brand Kit", days: 7);

        // Act
        var titles = await SearchAsync(maxDays: 3);

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Quick Logo" }));
    }

    [Test]
    public async Task SearchServices_MaxBudget_LeavesOutPricierListings()
    {
        // Arrange
        TestDb.AddService(_context, _freelancer, "Cheap Logo", price: 300);
        TestDb.AddService(_context, _freelancer, "Big Website", price: 900);

        // Act
        var titles = await SearchAsync(maxPrice: 500);

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Cheap Logo" }));
    }

    [Test]
    public async Task SearchServices_BudgetSliderAtTheEnd_MeansAnyBudget()
    {
        // Arrange: the highest price is ₱900, so the slider ends at ₱1,000.
        TestDb.AddService(_context, _freelancer, "Cheap Logo", price: 300);
        TestDb.AddService(_context, _freelancer, "Big Website", price: 900);

        // Act
        var result = await _controller.SearchServices(null, null, maxPrice: 1000, maxDays: null);
        var model = (ServiceSearchViewModel)((ViewResult)result).Model!;

        // Assert
        Assert.That(model.Results, Has.Count.EqualTo(2));
        Assert.That(model.MaxPrice, Is.Null, "The page should show \"Any budget\".");
    }

    [Test]
    public async Task SearchServices_Results_AreNewestFirst()
    {
        // Arrange: FR-12, newest listings first.
        TestDb.AddService(_context, _freelancer, "Older", createdAt: DateTime.Now.AddDays(-3));
        TestDb.AddService(_context, _freelancer, "Newest", createdAt: DateTime.Now);
        TestDb.AddService(_context, _freelancer, "Middle", createdAt: DateTime.Now.AddDays(-1));

        // Act
        var titles = await SearchAsync();

        // Assert
        Assert.That(titles, Is.EqualTo(new[] { "Newest", "Middle", "Older" }));
    }
}
