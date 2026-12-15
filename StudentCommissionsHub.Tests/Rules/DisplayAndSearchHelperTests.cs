using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Tests.Rules;

// Prices, day counts and the Browse budget slider (Models/DisplayFormat.cs, Models/ServiceSearchViewModel.cs).
[TestFixture]
public class DisplayAndSearchHelperTests
{
    [TestCase(500, "₱500")]
    [TestCase(1500, "₱1,500")]     // thousands separator
    [TestCase(499.5, "₱499.50")]   // centavos show two digits
    [TestCase(0, "₱0")]
    public void Peso_FormatsAmount(double amount, string expected)
    {
        // Arrange
        decimal price = (decimal)amount;

        // Act
        string text = DisplayFormat.Peso(price);

        // Assert
        Assert.That(text, Is.EqualTo(expected));
    }

    [TestCase(1, "1 day")]
    [TestCase(5, "5 days")]
    public void Days_UsesSingularForOneDay(int days, string expected)
    {
        // Arrange: the day count comes from the test cases above.

        // Act
        string text = DisplayFormat.Days(days);

        // Assert
        Assert.That(text, Is.EqualTo(expected));
    }

    [TestCase(null, 1000)]   // no listings yet
    [TestCase(300, 1000)]    // the slider always goes up to at least ₱1,000
    [TestCase(1000, 1000)]
    [TestCase(1200, 1500)]   // rounded up to the next ₱500
    [TestCase(2600, 3000)]
    public void BudgetCapFor_RoundsUpToNext500(double? highestPrice, double expected)
    {
        // Arrange
        decimal? highest = highestPrice.HasValue ? (decimal)highestPrice.Value : null;

        // Act
        decimal cap = ServiceSearchViewModel.BudgetCapFor(highest);

        // Assert
        Assert.That(cap, Is.EqualTo((decimal)expected));
    }
}
