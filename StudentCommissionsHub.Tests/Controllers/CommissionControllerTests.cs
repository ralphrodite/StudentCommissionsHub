using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Controllers;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Controllers;

// Sending commission requests and changing their status (CommissionController).
[TestFixture]
public class CommissionControllerTests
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
        _service = TestDb.AddService(_context, _freelancer, "Logo Design", price: 500);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    // A CommissionController where this user is signed in.
    private CommissionController SignedInAs(ApplicationUser user)
    {
        return TestDb.SignIn(new CommissionController(_context, TestDb.CreateUserManager(_context)), user);
    }

    private CommissionFormViewModel RequestForm(int serviceId, int daysUntilDeadline = 7)
    {
        return new CommissionFormViewModel
        {
            ServiceId = serviceId,
            Scope = "  A logo for our org, PNG and SVG.  ",
            Budget = 600,
            Deadline = DateTime.Today.AddDays(daysUntilDeadline)
        };
    }

    // ---------- Sending a request ----------

    [Test]
    public async Task CreateCommission_ValidRequest_SavesPendingRequestWithFirstLog()
    {
        // Arrange
        using var controller = SignedInAs(_client);

        // Act
        var result = await controller.CreateCommission(RequestForm(_service.ServiceId));

        // Assert: the client is sent to the new request's details page (Post/Redirect/Get).
        Assert.That(result, Is.TypeOf<RedirectToActionResult>());
        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("CommissionDetails"));

        var saved = await _context.CommissionRequests.Include(c => c.StatusLogs).SingleAsync();
        Assert.That(saved.ClientId, Is.EqualTo(_client.Id));
        Assert.That(saved.Status, Is.EqualTo(CommissionStatus.Pending));
        Assert.That(saved.Scope, Is.EqualTo("A logo for our org, PNG and SVG."), "Spaces around the scope are trimmed.");
        Assert.That(saved.StatusLogs, Has.Count.EqualTo(1));
        Assert.That(saved.StatusLogs.Single().NewStatus, Is.EqualTo(CommissionStatus.Pending));
    }

    [Test]
    public async Task CreateCommission_OwnListing_IsForbidden()
    {
        // Arrange: business rule 5, no requests to your own listing.
        using var controller = SignedInAs(_freelancer);

        // Act
        var result = await controller.CreateCommission(RequestForm(_service.ServiceId));

        // Assert
        Assert.That(result, Is.TypeOf<ForbidResult>());
        Assert.That(await _context.CommissionRequests.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task CreateCommission_SuspendedClient_IsForbidden()
    {
        // Arrange: business rule 9, suspended students can't send requests.
        var suspended = TestDb.AddStudent(_context, "Suspended Client", suspended: true);
        using var controller = SignedInAs(suspended);

        // Act
        var result = await controller.CreateCommission(RequestForm(_service.ServiceId));

        // Assert
        Assert.That(result, Is.TypeOf<ForbidResult>());
        Assert.That(await _context.CommissionRequests.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task CreateCommission_HiddenListing_ReturnsNotFound()
    {
        // Arrange
        var hidden = TestDb.AddService(_context, _freelancer, "Hidden Listing", active: false);
        using var controller = SignedInAs(_client);

        // Act
        var result = await controller.CreateCommission(RequestForm(hidden.ServiceId));

        // Assert
        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [TestCase(0)]  // today
    [TestCase(-1)] // yesterday
    public async Task CreateCommission_DeadlineNotAfterToday_ShowsTheFormAgain(int daysUntilDeadline)
    {
        // Arrange
        using var controller = SignedInAs(_client);

        // Act
        var result = await controller.CreateCommission(RequestForm(_service.ServiceId, daysUntilDeadline));

        // Assert: the form comes back with an error on the deadline, and nothing is saved.
        Assert.That(result, Is.TypeOf<ViewResult>());
        Assert.That(controller.ModelState[nameof(CommissionFormViewModel.Deadline)]!.Errors, Is.Not.Empty);
        Assert.That(await _context.CommissionRequests.CountAsync(), Is.Zero);
    }

    // ---------- Changing the status ----------

    [Test]
    public async Task UpdateCommissionStatus_FreelancerAccepts_StatusChangesAndIsLogged()
    {
        // Arrange
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        using var controller = SignedInAs(_freelancer);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Accepted, "  Sure, I can do this.  ");

        // Assert
        var log = await _context.StatusLogs.SingleAsync();
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Accepted));
        Assert.That(log.OldStatus, Is.EqualTo(CommissionStatus.Pending));
        Assert.That(log.NewStatus, Is.EqualTo(CommissionStatus.Accepted));
        Assert.That(log.ChangedById, Is.EqualTo(_freelancer.Id));
        Assert.That(log.Note, Is.EqualTo("Sure, I can do this."));
    }

    [Test]
    public async Task UpdateCommissionStatus_ClientTriesToAccept_IsRefused()
    {
        // Arrange: business rule 7, only the freelancer moves the work forward.
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        using var controller = SignedInAs(_client);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Accepted, null);

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Pending));
        Assert.That(controller.TempData["Error"], Is.EqualTo("That status change is not allowed."));
        Assert.That(await _context.StatusLogs.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task UpdateCommissionStatus_FreelancerSkipsToCompleted_IsRefused()
    {
        // Arrange
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        using var controller = SignedInAs(_freelancer);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Completed, null);

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Pending));
        Assert.That(await _context.StatusLogs.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task UpdateCommissionStatus_SomeoneElse_IsRefused()
    {
        // Arrange: a student who is neither the client nor the freelancer.
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        var stranger = TestDb.AddStudent(_context, "Other Student");
        using var controller = SignedInAs(stranger);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Cancelled, "Not mine");

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Pending));
    }

    [Test]
    public async Task UpdateCommissionStatus_ClientCancelsWithReason_IsCancelled()
    {
        // Arrange
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        using var controller = SignedInAs(_client);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Cancelled, "Found another freelancer.");

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Cancelled));
    }

    [TestCase(null)]
    [TestCase("   ")]
    public async Task UpdateCommissionStatus_ClientCancelsWithoutReason_IsRefused(string? reason)
    {
        // Arrange
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Pending);
        using var controller = SignedInAs(_client);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Cancelled, reason);

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Pending));
        Assert.That(controller.TempData["Error"], Is.EqualTo("Please give a reason for cancelling."));
    }

    [Test]
    public async Task UpdateCommissionStatus_ClientCancelsAfterAccepted_IsRefused()
    {
        // Arrange: business rule 12, cancelling is only allowed while Pending.
        var request = TestDb.AddCommission(_context, _service, _client, CommissionStatus.Accepted);
        using var controller = SignedInAs(_client);

        // Act
        await controller.UpdateCommissionStatus(request.CommissionRequestId, CommissionStatus.Cancelled, "Changed my mind.");

        // Assert
        Assert.That(request.Status, Is.EqualTo(CommissionStatus.Accepted));
    }
}
