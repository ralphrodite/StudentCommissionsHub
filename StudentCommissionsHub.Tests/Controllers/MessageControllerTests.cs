using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Controllers;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Controllers;

// Sending a direct message (MessageController.SendMessage).
[TestFixture]
public class MessageControllerTests
{
    private ApplicationDbContext _context = null!;
    private ApplicationUser _me = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _me = TestDb.AddStudent(_context, "Test Client");
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private MessageController SignedInAsMe()
    {
        return TestDb.SignIn(new MessageController(_context, TestDb.CreateUserManager(_context)), _me);
    }

    [Test]
    public async Task SendMessage_ToAnotherStudent_SavesUnreadMessage()
    {
        // Arrange
        var other = TestDb.AddStudent(_context, "Test Freelancer");
        using var controller = SignedInAsMe();

        // Act
        await controller.SendMessage(other.Id, "  Hi! Is this still available?  ", returnUrl: null);

        // Assert
        var message = await _context.Messages.SingleAsync();
        Assert.That(message.SenderId, Is.EqualTo(_me.Id));
        Assert.That(message.ReceiverId, Is.EqualTo(other.Id));
        Assert.That(message.Content, Is.EqualTo("Hi! Is this still available?"));
        Assert.That(message.IsRead, Is.False);
    }

    [Test]
    public async Task SendMessage_ToSuspendedStudent_IsRefused()
    {
        // Arrange: business rule 9, suspended accounts can't receive new messages.
        var suspended = TestDb.AddStudent(_context, "Suspended Student", suspended: true);
        using var controller = SignedInAsMe();

        // Act
        await controller.SendMessage(suspended.Id, "Hello", returnUrl: null);

        // Assert
        Assert.That(await _context.Messages.CountAsync(), Is.Zero);
        Assert.That(controller.TempData["Error"], Is.EqualTo("This account is suspended, so it can't receive messages."));
    }

    [TestCase("")]
    [TestCase("    ")]
    public async Task SendMessage_EmptyText_IsRefused(string content)
    {
        // Arrange
        var other = TestDb.AddStudent(_context, "Test Freelancer");
        using var controller = SignedInAsMe();

        // Act
        await controller.SendMessage(other.Id, content, returnUrl: null);

        // Assert
        Assert.That(await _context.Messages.CountAsync(), Is.Zero);
        Assert.That(controller.TempData["Error"], Is.EqualTo("Type a message before sending."));
    }

    [Test]
    public async Task SendMessage_LongerThan1000Characters_IsRefused()
    {
        // Arrange: edge case, one character over the limit.
        var other = TestDb.AddStudent(_context, "Test Freelancer");
        using var controller = SignedInAsMe();

        // Act
        await controller.SendMessage(other.Id, new string('a', 1001), returnUrl: null);

        // Assert
        Assert.That(await _context.Messages.CountAsync(), Is.Zero);
    }
}
