using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;

namespace StudentCommissionsHub.Models;

// A freelancer's average star rating and how many reviews it comes from.
public record RatingSummary(double Average, int Count);

public static class RatingLookup
{
    // The ratings of several freelancers in one query, for listing cards.
    // Freelancers without reviews are left out of the dictionary.
    public static async Task<Dictionary<string, RatingSummary>> ForFreelancersAsync(ApplicationDbContext context, IEnumerable<string> freelancerIds)
    {
        var ids = freelancerIds.Distinct().ToList();
        return await context.Reviews
            .Where(r => ids.Contains(r.RevieweeId))
            .GroupBy(r => r.RevieweeId)
            .Select(g => new { g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => new RatingSummary(x.Average, x.Count));
    }
}
