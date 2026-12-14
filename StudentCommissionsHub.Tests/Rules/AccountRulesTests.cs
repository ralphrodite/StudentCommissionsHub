using StudentCommissionsHub.Models;
using StudentCommissionsHub.Tests.TestHelpers;

namespace StudentCommissionsHub.Tests.Rules;

// The name and email rules used by Register and Edit Profile (Models/AccountRules.cs).
[TestFixture]
public class AccountRulesTests
{
    [TestCase("juan.delacruz@iskolarngbayan.pup.edu.ph")]
    [TestCase("JUAN@IskolarNgBayan.PUP.edu.ph")]     // capital letters
    [TestCase("  juan@iskolarngbayan.pup.edu.ph  ")] // spaces before and after
    public void IsPupEmail_PupStudentEmail_ReturnsTrue(string email)
    {
        // Arrange: the email comes from the test case above.

        // Act
        bool result = AccountRules.IsPupEmail(email);

        // Assert
        Assert.That(result, Is.True);
    }

    [TestCase("nicasabado@gmail.co")]                       // the address QA testing found
    [TestCase("juan@pup.edu.ph")]                           // PUP, but not the student domain
    [TestCase("juan@iskolarngbayan.pup.edu.ph.example.com")] // the PUP domain is only the start
    [TestCase("juan@fake-iskolarngbayan.pup.edu.ph")]       // a look-alike domain
    [TestCase("iskolarngbayan.pup.edu.ph")]                 // no @ at all
    [TestCase("")]
    [TestCase(null)]
    public void IsPupEmail_OtherEmail_ReturnsFalse(string? email)
    {
        // Arrange: the email comes from the test case above.

        // Act
        bool result = AccountRules.IsPupEmail(email);

        // Assert
        Assert.That(result, Is.False);
    }

    [TestCase("  Juan   Dela  Cruz ", "Juan Dela Cruz")]
    [TestCase("Maria", "Maria")]
    [TestCase("   ", "")]
    [TestCase(null, "")]
    public void CleanName_ExtraSpaces_AreRemoved(string? typed, string expected)
    {
        // Arrange: the typed name comes from the test cases above.

        // Act
        string result = AccountRules.CleanName(typed);

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public async Task IsNameTakenAsync_SameNameWithOtherCapitals_ReturnsTrue()
    {
        // Arrange
        using var context = TestDb.CreateContext();
        TestDb.AddStudent(context, "Test Freelancer");

        // Act
        bool taken = await AccountRules.IsNameTakenAsync(context.Users, "TEST freelancer", exceptUserId: null);

        // Assert
        Assert.That(taken, Is.True);
    }

    [Test]
    public async Task IsNameTakenAsync_OwnNameWhenEditingOwnProfile_ReturnsFalse()
    {
        // Arrange: a student saves Edit Profile without changing their name.
        using var context = TestDb.CreateContext();
        var me = TestDb.AddStudent(context, "Test Freelancer");

        // Act
        bool taken = await AccountRules.IsNameTakenAsync(context.Users, "Test Freelancer", exceptUserId: me.Id);

        // Assert
        Assert.That(taken, Is.False);
    }

    [Test]
    public async Task IsNameTakenAsync_NewName_ReturnsFalse()
    {
        // Arrange
        using var context = TestDb.CreateContext();
        TestDb.AddStudent(context, "Test Freelancer");

        // Act
        bool taken = await AccountRules.IsNameTakenAsync(context.Users, "Test Freelancer Two", exceptUserId: null);

        // Assert
        Assert.That(taken, Is.False);
    }
}
