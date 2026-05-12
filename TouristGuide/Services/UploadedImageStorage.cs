using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace TouristGuide.Services;

public static class UploadedImageStorage
{
    private static readonly HashSet<string> AllowedExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".bmp"
    };

    private const long MaxBytes = 10 * 1024 * 1024;

    public static async Task<string?> SaveAsync(
        IWebHostEnvironment env,
        IFormFile? file,
        string subfolder,
        CancellationToken ct = default)
    {
        if (file == null || file.Length == 0) return null;
        if (file.Length > MaxBytes) return null;
        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExt.Contains(ext)) return null;

        var name = $"{Guid.NewGuid():N}{ext}";
        var relDir = Path.Combine("images", "uploads", subfolder);
        var absDir = Path.Combine(env.WebRootPath, relDir);
        Directory.CreateDirectory(absDir);
        var absPath = Path.Combine(absDir, name);
        await using (var fs = new FileStream(absPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous))
            await file.CopyToAsync(fs, ct);

        return "/" + Path.Combine(relDir, name).Replace('\\', '/');
    }
}
