namespace StudentCommissionsHub.Models;

// How a category looks on listing cards: a soft tint behind a simple line icon.
// Categories are added by the admin, so the icon is picked from words in the name.
public static class CategoryLook
{
    // Four tints (pink, peach, lavender, light blue), chosen by the category's ID.
    public static string TileClass(int categoryId)
    {
        return "tile-" + (categoryId % 4);
    }

    // The name of the icon in Views/Shared/_CategoryIcon.cshtml.
    public static string Icon(string? categoryName)
    {
        var name = (categoryName ?? string.Empty).ToLowerInvariant();
        if (name.Contains("video") || name.Contains("film")) return "video";
        if (name.Contains("program") || name.Contains("code") || name.Contains("web")) return "code";
        if (name.Contains("writ") || name.Contains("essay")) return "pen";
        if (name.Contains("present") || name.Contains("slide")) return "slides";
        if (name.Contains("tutor") || name.Contains("study")) return "book";
        if (name.Contains("design") || name.Contains("graphic") || name.Contains("art") || name.Contains("photo")) return "image";
        return "spark";
    }
}
