namespace StudentCommissionsHub.Models;

// One row on the Inbox page: the other student, the latest message, and how many are unread.
public class InboxItemViewModel
{
    public ApplicationUser OtherUser { get; set; } = null!;
    public Message LastMessage { get; set; } = null!;
    public int UnreadCount { get; set; }
}

// Data for the Conversation page.
public class ConversationViewModel
{
    public ApplicationUser OtherUser { get; set; } = null!;
    public List<Message> Messages { get; set; } = new();
    public string CurrentUserId { get; set; } = string.Empty;

    // Why the user can't send a message right now, or null if they can.
    public string? CannotSendReason { get; set; }

    // All of the student's conversations, for the list beside this one.
    public List<InboxItemViewModel> Conversations { get; set; } = new();
}
