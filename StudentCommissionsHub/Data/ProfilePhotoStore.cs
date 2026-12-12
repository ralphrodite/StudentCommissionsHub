namespace StudentCommissionsHub.Data;

// Saves, finds and deletes profile pictures.
// A photo is stored as a file named after the user's ID, for example wwwroot/uploads/profiles/{userId}.jpg,
// so no database column is needed. The uploads folder is ignored by Git.
public class ProfilePhotoStore
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly string[] Extensions = { ".jpg", ".png" };
    private readonly string _folder;

    public ProfilePhotoStore(IWebHostEnvironment environment)
    {
        _folder = Path.Combine(environment.WebRootPath, "uploads", "profiles");
    }

    // The photo's URL, or null when the user has no photo.
    // "?v=" changes whenever the file changes, so the browser doesn't show an old cached photo.
    public string? GetUrl(string userId)
    {
        if (!IsSafeId(userId))
        {
            return null;
        }
        foreach (var extension in Extensions)
        {
            var path = Path.Combine(_folder, userId + extension);
            if (File.Exists(path))
            {
                return $"/uploads/profiles/{userId}{extension}?v={File.GetLastWriteTimeUtc(path).Ticks}";
            }
        }
        return null;
    }

    // Saves the photo and returns null, or returns an error message for the user.
    public async Task<string?> SaveAsync(string userId, IFormFile? file)
    {
        if (!IsSafeId(userId))
        {
            return "Something went wrong. Please try again.";
        }
        if (file == null || file.Length == 0)
        {
            return "Choose a photo to upload.";
        }
        if (file.Length > MaxBytes)
        {
            return "The photo must be 2 MB or smaller.";
        }

        // Check the file's first bytes, not just its name, so a renamed file can't get through.
        var header = new byte[8];
        using (var stream = file.OpenReadStream())
        {
            await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }
        string? extension = IsJpeg(header) ? ".jpg" : IsPng(header) ? ".png" : null;
        if (extension == null)
        {
            return "Only JPG and PNG photos are allowed.";
        }

        Directory.CreateDirectory(_folder);
        Delete(userId); // remove the old photo, which may have the other extension
        using (var output = File.Create(Path.Combine(_folder, userId + extension)))
        {
            await file.CopyToAsync(output);
        }
        return null;
    }

    public void Delete(string userId)
    {
        if (!IsSafeId(userId))
        {
            return;
        }
        foreach (var extension in Extensions)
        {
            var path = Path.Combine(_folder, userId + extension);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    // Identity user IDs are GUIDs. Anything else is refused, so an ID can never point outside the folder.
    private static bool IsSafeId(string? userId)
    {
        return Guid.TryParse(userId, out _);
    }

    private static bool IsJpeg(byte[] b) => b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;

    private static bool IsPng(byte[] b) =>
        b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 &&
        b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
}
