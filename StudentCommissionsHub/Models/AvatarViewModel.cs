namespace StudentCommissionsHub.Models;

// What the _Avatar partial needs: whose photo, their name (for initials and alt text) and the size in pixels.
public record AvatarViewModel(string UserId, string? Name, int Size);
