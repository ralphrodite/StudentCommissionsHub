namespace StudentCommissionsHub.Models;

// The commission workflow in one place: which status changes are allowed and who can make them.
//   Freelancer: Pending -> Accepted or Declined, Accepted -> InProgress, InProgress -> Completed (business rule 7)
//   Client:     Pending -> Cancelled (business rule 12)
public static class CommissionWorkflow
{
    public static List<CommissionStatus> NextForFreelancer(CommissionStatus current)
    {
        return current switch
        {
            CommissionStatus.Pending => new List<CommissionStatus> { CommissionStatus.Accepted, CommissionStatus.Declined },
            CommissionStatus.Accepted => new List<CommissionStatus> { CommissionStatus.InProgress },
            CommissionStatus.InProgress => new List<CommissionStatus> { CommissionStatus.Completed },
            _ => new List<CommissionStatus>()
        };
    }

    public static bool CanFreelancerChange(CommissionStatus current, CommissionStatus next)
    {
        return NextForFreelancer(current).Contains(next);
    }

    public static bool CanClientChange(CommissionStatus current, CommissionStatus next)
    {
        return current == CommissionStatus.Pending && next == CommissionStatus.Cancelled;
    }

    // A client can only edit or cancel a request while it is still Pending (FR-09).
    public static bool CanClientEdit(CommissionStatus current)
    {
        return current == CommissionStatus.Pending;
    }

    public static string Label(CommissionStatus status)
    {
        return status == CommissionStatus.InProgress ? "In Progress" : status.ToString();
    }

    // Text on the button that moves a commission to this status.
    public static string ActionLabel(CommissionStatus next)
    {
        return next switch
        {
            CommissionStatus.Accepted => "Accept",
            CommissionStatus.Declined => "Decline",
            CommissionStatus.InProgress => "Start work",
            CommissionStatus.Completed => "Mark as completed",
            CommissionStatus.Cancelled => "Cancel request",
            _ => next.ToString()
        };
    }

    // Bootstrap classes for the status badge: a light fill with dark text in the status colour.
    public static string BadgeClass(CommissionStatus status)
    {
        return status switch
        {
            CommissionStatus.Pending => "bg-warning-subtle text-warning-emphasis",
            CommissionStatus.Accepted => "bg-info-subtle text-info-emphasis",
            CommissionStatus.InProgress => "bg-primary-subtle text-primary-emphasis",
            CommissionStatus.Completed => "bg-success-subtle text-success-emphasis",
            _ => "bg-secondary-subtle text-secondary-emphasis" // Declined, Cancelled
        };
    }
}