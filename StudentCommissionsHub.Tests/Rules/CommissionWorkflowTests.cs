using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Tests.Rules;

// Which status changes are allowed, and who can make them (Models/CommissionWorkflow.cs).
[TestFixture]
public class CommissionWorkflowTests
{
    [Test]
    public void NextForFreelancer_Pending_CanAcceptOrDecline()
    {
        // Arrange
        var current = CommissionStatus.Pending;

        // Act
        var next = CommissionWorkflow.NextForFreelancer(current);

        // Assert
        Assert.That(next, Is.EquivalentTo(new[] { CommissionStatus.Accepted, CommissionStatus.Declined }));
    }

    [TestCase(CommissionStatus.Accepted, CommissionStatus.InProgress)]
    [TestCase(CommissionStatus.InProgress, CommissionStatus.Completed)]
    public void NextForFreelancer_ActiveCommission_HasOneNextStep(CommissionStatus current, CommissionStatus expected)
    {
        // Arrange: the statuses come from the test cases above.

        // Act
        var next = CommissionWorkflow.NextForFreelancer(current);

        // Assert
        Assert.That(next, Is.EqualTo(new[] { expected }));
    }

    [TestCase(CommissionStatus.Completed)]
    [TestCase(CommissionStatus.Declined)]
    [TestCase(CommissionStatus.Cancelled)]
    public void NextForFreelancer_FinishedCommission_HasNoNextStep(CommissionStatus current)
    {
        // Arrange: the status comes from the test cases above.

        // Act
        var next = CommissionWorkflow.NextForFreelancer(current);

        // Assert
        Assert.That(next, Is.Empty);
    }

    [TestCase(CommissionStatus.Pending, CommissionStatus.Completed)]  // skipping steps
    [TestCase(CommissionStatus.InProgress, CommissionStatus.Pending)] // going back
    [TestCase(CommissionStatus.Pending, CommissionStatus.Cancelled)]  // only the client cancels
    public void CanFreelancerChange_NotInTheWorkflow_ReturnsFalse(CommissionStatus current, CommissionStatus next)
    {
        // Arrange: the statuses come from the test cases above.

        // Act
        bool allowed = CommissionWorkflow.CanFreelancerChange(current, next);

        // Assert
        Assert.That(allowed, Is.False);
    }

    [Test]
    public void CanClientChange_CancelWhilePending_ReturnsTrue()
    {
        // Arrange
        var current = CommissionStatus.Pending;
        var next = CommissionStatus.Cancelled;

        // Act
        bool allowed = CommissionWorkflow.CanClientChange(current, next);

        // Assert
        Assert.That(allowed, Is.True);
    }

    [TestCase(CommissionStatus.Accepted, CommissionStatus.Cancelled)] // business rule 12: too late to cancel
    [TestCase(CommissionStatus.Pending, CommissionStatus.Accepted)]   // only the freelancer accepts
    public void CanClientChange_OtherChanges_ReturnsFalse(CommissionStatus current, CommissionStatus next)
    {
        // Arrange: the statuses come from the test cases above.

        // Act
        bool allowed = CommissionWorkflow.CanClientChange(current, next);

        // Assert
        Assert.That(allowed, Is.False);
    }

    [TestCase(CommissionStatus.Pending, true)]
    [TestCase(CommissionStatus.Accepted, false)]
    [TestCase(CommissionStatus.InProgress, false)]
    [TestCase(CommissionStatus.Completed, false)]
    public void CanClientEdit_OnlyWhilePending(CommissionStatus current, bool expected)
    {
        // Arrange: the status comes from the test cases above.

        // Act
        bool canEdit = CommissionWorkflow.CanClientEdit(current);

        // Assert
        Assert.That(canEdit, Is.EqualTo(expected));
    }

    [Test]
    public void Label_InProgress_HasASpace()
    {
        // Arrange
        var status = CommissionStatus.InProgress;

        // Act
        string label = CommissionWorkflow.Label(status);

        // Assert
        Assert.That(label, Is.EqualTo("In Progress"));
    }
}
