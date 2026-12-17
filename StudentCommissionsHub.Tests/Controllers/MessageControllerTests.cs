using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Controllers;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Controllers;

// Sending a direct message (MessageController.SendMessage) and loading the latest
// messages of an open conversation (MessageController.MessageList).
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

    [Test]
    public async Task MessageList_ShowsOnlyThisConversation_AndMarksTheirMessagesRead()
    {
        // Arrange: one message each way with the other student, plus a message between two other students.
        var other = TestDb.AddStudent(_context, "Test Freelancer");
        var stranger = TestDb.AddStudent(_context, "Another Student");
        _context.Messages.AddRange(
            new Message { SenderId = _me.Id, ReceiverId = other.Id, Content = "Hi!", SentAt = DateTime.Now.AddMinutes(-2) },
            new Message { SenderId = other.Id, ReceiverId = _me.Id, Content = "Hello, how can I help?", SentAt = DateTime.Now.AddMinutes(-1) },
            new Message { SenderId = stranger.Id, ReceiverId = other.Id, Content = "Not for you" });
        await _context.SaveChangesAsync();
        using var controller = SignedInAsMe();

        // Act
        var result = await controller.MessageList(other.Id);

        // Assert
        var partial = result as PartialViewResult;
        Assert.That(partial, Is.Not.Null);
        Assert.That(partial!.ViewName, Is.EqualTo("_MessageList"));
        var model = (ConversationViewModel)partial.Model!;
        Assert.That(model.Messages.Select(m => m.Content), Is.EqualTo(new[] { "Hi!", "Hello, how can I help?" }));
        var theirs = await _context.Messages.SingleAsync(m => m.SenderId == other.Id && m.ReceiverId == _me.Id);
        var mine = await _context.Messages.SingleAsync(m => m.SenderId == _me.Id);
        Assert.That(theirs.IsRead, Is.True);
        Assert.That(mine.IsRead, Is.False); // only the other student can mark my message as seen
    }

    [Test]
    public async Task MessageList_WithMyOwnId_ReturnsNotFound()
    {
        // Arrange: edge case, students can't have a conversation with themselves.
        using var controller = SignedInAsMe();

        // Act
        var result = await controller.MessageList(_me.Id);

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }
}
