using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Direct Messaging between students. Basic and refresh-based:
    // new messages appear when the page is opened or refreshed.
    [Authorize(Roles = "Student")]
    public class MessageController : Controller
    {
        private const int MaxLength = 1000;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessageController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Message/Inbox
        public async Task<IActionResult> Inbox()
        {
            var userId = _userManager.GetUserId(User)!;
            return View(await LoadConversationListAsync(userId));
        }

        // GET: /Message/Conversation/{userId}
        public async Task<IActionResult> Conversation(string id)
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null)
            {
                return Challenge();
            }
            var other = await FindOtherStudentAsync(id, me.Id);
            if (other == null)
            {
                return NotFound();
            }

            var messages = await _context.Messages
                .Where(m => (m.SenderId == me.Id && m.ReceiverId == other.Id)
                         || (m.SenderId == other.Id && m.ReceiverId == me.Id))
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            // Opening the conversation marks the messages they sent me as read.
            var unread = messages.Where(m => m.ReceiverId == me.Id && !m.IsRead).ToList();
            if (unread.Any())
            {
                unread.ForEach(m => m.IsRead = true);
                await _context.SaveChangesAsync();
            }

            var model = new ConversationViewModel
            {
                OtherUser = other,
                Messages = messages,
                CurrentUserId = me.Id,
                CannotSendReason = CheckCanSend(me, other),
                Conversations = await LoadConversationListAsync(me.Id) // the list on the left
            };
            return View(model);
        }

        // POST: /Message/SendMessage/{userId}
        // returnUrl is set when the message is sent from another page, such as Commission Details,
        // so the student goes back to that page instead of the conversation.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(string id, string? content, string? returnUrl)
        {
            bool goBack = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl);

            var me = await _userManager.GetUserAsync(User);
            if (me == null)
            {
                return Challenge();
            }
            var other = await FindOtherStudentAsync(id, me.Id);
            if (other == null)
            {
                return NotFound();
            }

            content = content?.Trim();
            var problem = CheckCanSend(me, other);
            if (problem == null && string.IsNullOrEmpty(content))
            {
                problem = "Type a message before sending.";
            }
            if (problem == null && content!.Length > MaxLength)
            {
                problem = $"Messages can be up to {MaxLength} characters.";
            }
            if (problem != null)
            {
                TempData["Error"] = problem;
                return goBack ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Conversation), new { id });
            }

            _context.Messages.Add(new Message
            {
                SenderId = me.Id,
                ReceiverId = other.Id,
                Content = content!
            });
            await _context.SaveChangesAsync();

            if (goBack)
            {
                TempData["Message"] = "Message sent.";
                return LocalRedirect(returnUrl!);
            }
            return RedirectToAction(nameof(Conversation), null, new { id }, "latest");
        }

        // Everyone the student has messaged with, newest conversation first:
        // the other student, the latest message and how many are unread.
        private async Task<List<InboxItemViewModel>> LoadConversationListAsync(string userId)
        {
            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == userId || m.ReceiverId == userId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            // One row per person. The messages are newest first, so the first one in each group is the latest.
            return messages
                .GroupBy(m => m.SenderId == userId ? m.ReceiverId : m.SenderId)
                .Select(g => new InboxItemViewModel
                {
                    LastMessage = g.First(),
                    OtherUser = g.First().SenderId == userId ? g.First().Receiver! : g.First().Sender!,
                    UnreadCount = g.Count(m => m.ReceiverId == userId && !m.IsRead)
                })
                .ToList();
        }

        // The other student in a conversation. Students can't message themselves or administrators.
        private async Task<ApplicationUser?> FindOtherStudentAsync(string? otherId, string myId)
        {
            if (string.IsNullOrEmpty(otherId) || otherId == myId)
            {
                return null;
            }
            var other = await _userManager.FindByIdAsync(otherId);
            if (other == null || !await _userManager.IsInRoleAsync(other, "Student"))
            {
                return null;
            }
            return other;
        }

        // Suspended accounts can't send or receive new messages (business rule 9).
        private static string? CheckCanSend(ApplicationUser me, ApplicationUser other)
        {
            if (me.IsSuspended)
            {
                return "Your account is suspended, so you can't send messages.";
            }
            if (other.IsSuspended)
            {
                return "This account is suspended, so it can't receive messages.";
            }
            return null;
        }
    }
}
