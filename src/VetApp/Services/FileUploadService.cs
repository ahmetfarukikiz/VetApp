namespace VetApp.Services;

public class FileUploadService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxFileSizeBytes = 2 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;

    public FileUploadService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<ServiceResult<string>> UploadImageAsync(IFormFile file, string subfolder)
    {
        if (file.Length == 0)
            return ServiceResult<string>.Fail("Yüklenen dosya boş.");

        if (file.Length > MaxFileSizeBytes)
            return ServiceResult<string>.Fail("Fotoğraf boyutu en fazla 2 MB olabilir.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return ServiceResult<string>.Fail("Yalnızca JPG, JPEG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");

        var safeFolder = subfolder.Trim('/', '\\');
        var uploadDirectory = Path.Combine(_environment.WebRootPath, "uploads", safeFolder);
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadDirectory, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ServiceResult<string>.Ok($"/uploads/{safeFolder}/{fileName}");
    }

    public void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, trimmed);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
