namespace StudentCommissionsHub.Models;

// Data for the My Reviews page: reviews the student received and reviews they wrote.
public class MyReviewsViewModel
{
    public List<Review> Received { get; set; } = new();
    public List<Review> Written { get; set; } = new();
    public double? AverageRating { get; set; }
}

public static class ReviewDisplay
{
    // 4 becomes "★★★★☆".
    public static string Stars(int rating)
    {
        rating = Math.Clamp(rating, 0, 5);
        return new string('★', rating) + new string('☆', 5 - rating);
    }
}
