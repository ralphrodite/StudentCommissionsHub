using Microsoft.EntityFrameworkCore;

namespace StudentCommissionsHub.Models;

// Rules for a student's name and email, shared by the Register and Edit Profile pages.
public static class AccountRules
{
    // The site is only for PUP students, so new accounts must use a PUP student email.
    public const string PupEmailDomain = "iskolarngbayan.pup.edu.ph";

    public const string PupEmailError = "Use your PUP student email, the one ending in @" + PupEmailDomain + ".";

    public const string NameTakenError = "Another account already uses this name. Add your middle initial or second name so people can tell you apart.";

    // True for "juan.delacruz@iskolarngbayan.pup.edu.ph", false for "juan@gmail.co".
    public static bool IsPupEmail(string? email)
    {
        return email != null
            && email.Trim().EndsWith("@" + PupEmailDomain, StringComparison.OrdinalIgnoreCase);
    }

    // "  juan   dela cruz " is saved as "juan dela cruz", so extra spaces can't get around the name check.
    public static string CleanName(string? name)
    {
        var words = (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words);
    }

    // True when another account already has this full name. Capital letters don't matter,
    // so "Juan Dela Cruz" and "juan dela cruz" count as the same name.
    // exceptUserId is the student's own ID when they edit their profile, so their current name doesn't count.
    public static Task<bool> IsNameTakenAsync(IQueryable<ApplicationUser> users, string name, string? exceptUserId)
    {
        var upperName = name.ToUpper();
        return users.AnyAsync(u => u.FullName.ToUpper() == upperName && u.Id != exceptUserId);
    }
}
