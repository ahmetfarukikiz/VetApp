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

        if (!await HasValidImageSignatureAsync(file, extension))
            return ServiceResult<string>.Fail("Dosya içeriği geçerli bir JPG, PNG veya WEBP görseli değil.");

        var safeFolder = subfolder.Trim('/', '\\');
        if (string.IsNullOrWhiteSpace(safeFolder) || safeFolder.Contains(".."))
            return ServiceResult<string>.Fail("Geçersiz yükleme klasörü.");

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

        var uploadsRoot = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "uploads"));
        var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_environment.WebRootPath, trimmed));

        if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string extension)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));

        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => bytesRead >= 12 &&
                       header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                       header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}
