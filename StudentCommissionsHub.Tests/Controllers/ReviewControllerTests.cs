using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Controllers;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Controllers;

// Posting a review after a commission (ReviewController.CreateReview).
[TestFixture]
public class ReviewControllerTests
{
    private ApplicationDbContext _context = null!;
    private ApplicationUser _freelancer = null!;
    private ApplicationUser _client = null!;
    private Service _service = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _freelancer = TestDb.AddStudent(_context, "Test Freelancer");
        _client = TestDb.AddStudent(_context, "Test Client");
        _service = TestDb.AddService(_context, _freelancer, "Logo Design");
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private ReviewController SignedInAs(ApplicationUser user)
    {
        return TestDb.SignIn(new ReviewController(_context, TestDb.CreateUserManager(_context)), user);
    }

    [Test]
    public async Task CreateReview_CompletedCommission_SavesReviewOfTheFreelancer()
    {
        // Arrange
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Completed);
        using var controller = SignedInAs(_client);
        var form = new ReviewFormViewModel { CommissionRequestId = request.CommissionRequestId, Rating = 5, Comment = "Great work!" };

        // Act
        var result = await controller.CreateReview(form);

        // Assert
        Assert.That(result, Is.TypeOf<RedirectToActionResult>());
        var review = await _context.Reviews.SingleAsync();
        Assert.That(review.ReviewerId, Is.EqualTo(_client.Id));
        Assert.That(review.RevieweeId, Is.EqualTo(_freelancer.Id));
        Assert.That(review.Rating, Is.EqualTo(5));
    }

    [Test]
    public async Task CreateReview_SecondReviewOfSameCommission_IsRefused()
    {
        // Arrange: FR-09 and business rule 8, one review per commission.
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Completed);
        using var controller = SignedInAs(_client);
        await controller.CreateReview(new ReviewFormViewModel { CommissionRequestId = request.CommissionRequestId, Rating = 5 });

        // Act
        await controller.CreateReview(new ReviewFormViewModel { CommissionRequestId = request.CommissionRequestId, Rating = 1 });

        // Assert
        Assert.That(await _context.Reviews.CountAsync(), Is.EqualTo(1));
        Assert.That((await _context.Reviews.SingleAsync()).Rating, Is.EqualTo(5), "The first review stays.");
    }

    [TestCase(CommissionStatus.Pending)]
    [TestCase(CommissionStatus.InProgress)]
    [TestCase(CommissionStatus.Cancelled)]
    public async Task CreateReview_CommissionNotCompleted_IsRefused(CommissionStatus status)
    {
        // Arrange: business rule 3, reviews only after Completed.
        var request = TestDb.AddCommission(_context, _service, _client, status);
        using var controller = SignedInAs(_client);

        // Act
        await controller.CreateReview(new ReviewFormViewModel { CommissionRequestId = request.CommissionRequestId, Rating = 4 });

        // Assert
        Assert.That(await _context.Reviews.CountAsync(), Is.Zero);
        Assert.That(controller.TempData["Error"], Is.EqualTo("You can only review a commission after it is completed."));
    }

    [Test]
    public async Task CreateReview_SomeoneElsesCommission_ReturnsNotFound()
    {
        // Arrange: only the client of the commission can review it.
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Completed);
        var stranger = TestDb.AddStudent(_context, "Other Student");
        using var controller = SignedInAs(stranger);

        // Act
        var result = await controller.CreateReview(new ReviewFormViewModel { CommissionRequestId = request.CommissionRequestId, Rating = 1 });

        // Assert
        Assert.That(result, Is.TypeOf<NotFoundResult>());
        Assert.That(await _context.Reviews.CountAsync(), Is.Zero);
    }
}
