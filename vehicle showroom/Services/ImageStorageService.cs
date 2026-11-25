namespace vehicle_showroom.Services
{
    public interface IImageStorageService
    {
        /// <summary>Validates and stores an uploaded vehicle image. Returns the public URL, or an error message.</summary>
        Task<(string? Url, string? Error)> SaveVehicleImageAsync(IFormFile file);

        void DeleteVehicleImage(string? url);
    }

    public class ImageStorageService : IImageStorageService
    {
        private const string FolderName = "vehicle-img";
        private const long MaxBytes = 5 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".avif" };

        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImageStorageService> _logger;

        public ImageStorageService(IWebHostEnvironment environment, ILogger<ImageStorageService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<(string? Url, string? Error)> SaveVehicleImageAsync(IFormFile file)
        {
            if (file.Length == 0)
            {
                return (null, "The uploaded image is empty.");
            }

            if (file.Length > MaxBytes)
            {
                return (null, "Images must be 5 MB or smaller.");
            }

            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension) ||
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return (null, "Only JPG, PNG, WEBP or AVIF images are allowed.");
            }

            var folder = Path.Combine(_environment.WebRootPath, FolderName);
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
            var path = Path.Combine(folder, fileName);

            await using (var stream = new FileStream(path, FileMode.CreateNew))
            {
                await file.CopyToAsync(stream);
            }

            return ($"/{FolderName}/{fileName}", null);
        }

        public void DeleteVehicleImage(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) ||
                !url.StartsWith($"/{FolderName}/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Only the file name is trusted, so a crafted URL cannot escape the folder.
            var fileName = Path.GetFileName(url);
            var path = Path.Combine(_environment.WebRootPath, FolderName, fileName);

            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Could not delete vehicle image {Path}", path);
            }
        }
    }
}
