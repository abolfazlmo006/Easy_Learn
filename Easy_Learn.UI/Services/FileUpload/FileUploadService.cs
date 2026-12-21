using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.Services.FileUpload
{
    /// <summary>Outcome of a validated upload. <see cref="FileName"/> is the stored name, never the client's.</summary>
    public sealed record UploadResult(bool Success, string? FileName, string? ErrorMessage)
    {
        public static UploadResult Ok(string fileName) => new(true, fileName, null);
        public static UploadResult Fail(string errorMessage) => new(false, null, errorMessage);
    }

    /// <summary>
    /// Single place for every uploaded course image / video file. A file is accepted only when
    /// its client name is a plain file name, its extension and content type are allow-listed,
    /// it is within the size limit and its magic bytes agree with the declared type. The stored
    /// name is always generated on the server, and every resolved path must stay under its root.
    /// </summary>
    public sealed class FileUploadService
    {
        private readonly IWebHostEnvironment _environment;

        public const long MaxImageSizeBytes = 5 * 1024 * 1024;
        public const long MaxVideoSizeBytes = 1024L * 1024 * 1024;

        // Enough for a WebP header (RIFF....WEBP) and for the EBML DocType of mkv/webm.
        private const int SniffLength = 64;

        private const string EmptyFileMessage = "فایلی انتخاب نشده است";
        private const string InvalidNameMessage = "نام فایل معتبر نیست";
        private const string ContentMismatchMessage = "محتوای فایل با فرمت آن مطابقت ندارد";
        private const string InvalidPathMessage = "مسیر ذخیره فایل معتبر نیست";
        private const string SaveFailedMessage = "ذخیره فایل با خطا مواجه شد";
        private const string ImageFormatsMessage = "فرمت تصویر مجاز نیست؛ فقط jpg، jpeg، png و webp پذیرفته می‌شود";
        private const string VideoFormatsMessage = "فرمت ویدیو مجاز نیست؛ فقط mp4، mkv، webm و ogg پذیرفته می‌شود";
        private const string ImageSizeMessage = "حجم تصویر نباید بیشتر از ۵ مگابایت باشد";
        private const string VideoSizeMessage = "حجم ویدیو نباید بیشتر از ۱ گیگابایت باشد";

        private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        private static readonly byte[] EbmlMagic = [0x1A, 0x45, 0xDF, 0xA3];

        private static readonly FileKind Jpeg = new("jpeg", ".jpg");
        private static readonly FileKind Png = new("png", ".png");
        private static readonly FileKind Webp = new("webp", ".webp");
        private static readonly FileKind Mp4 = new("mp4", ".mp4");
        private static readonly FileKind WebM = new("matroska", ".webm");
        private static readonly FileKind Mkv = new("matroska", ".mkv");
        private static readonly FileKind Ogg = new("ogg", ".ogg");

        private static readonly UploadPolicy ImagePolicy = new()
        {
            FormatsMessage = ImageFormatsMessage,
            SizeMessage = ImageSizeMessage,
            MaxSizeBytes = MaxImageSizeBytes,
            KindsByExtension = new Dictionary<string, FileKind>(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = Jpeg,
                [".jpeg"] = Jpeg,
                [".png"] = Png,
                [".webp"] = Webp
            },
            KindsByContentType = new Dictionary<string, FileKind>(StringComparer.OrdinalIgnoreCase)
            {
                ["image/jpeg"] = Jpeg,
                ["image/jpg"] = Jpeg,
                ["image/png"] = Png,
                ["image/webp"] = Webp
            },
            Detect = DetectImage
        };

        private static readonly UploadPolicy VideoPolicy = new()
        {
            FormatsMessage = VideoFormatsMessage,
            SizeMessage = VideoSizeMessage,
            MaxSizeBytes = MaxVideoSizeBytes,
            KindsByExtension = new Dictionary<string, FileKind>(StringComparer.OrdinalIgnoreCase)
            {
                [".mp4"] = Mp4,
                [".mkv"] = Mkv,
                [".webm"] = WebM,
                [".ogg"] = Ogg
            },
            KindsByContentType = new Dictionary<string, FileKind>(StringComparer.OrdinalIgnoreCase)
            {
                ["video/mp4"] = Mp4,
                ["application/mp4"] = Mp4,
                ["video/x-matroska"] = Mkv,
                ["application/x-matroska"] = Mkv,
                ["video/webm"] = WebM,
                ["application/webm"] = WebM,
                ["video/ogg"] = Ogg,
                ["application/ogg"] = Ogg,
                ["audio/ogg"] = Ogg
            },
            Detect = DetectVideo
        };

        public FileUploadService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        /// <summary>
        /// The app's wwwroot, resolved by the host - never the process working
        /// directory, which is unrelated to the deployed content root.
        /// </summary>
        private string WebRoot =>
            string.IsNullOrEmpty(_environment.WebRootPath)
                ? Path.Combine(_environment.ContentRootPath, "wwwroot")
                : _environment.WebRootPath;

        public string CourseImageDirectory => Path.Combine(WebRoot, "Images", "course");

        public string AvatarImageDirectory => Path.Combine(WebRoot, "Images", "avatars");

        public string VideoDirectory => Path.Combine(WebRoot, "Videos");

        public Task<UploadResult> SaveCourseImageAsync(IFormFile? file, CancellationToken cancellationToken = default) =>
            SaveImageAsync(file, CourseImageDirectory, cancellationToken);

        public Task<UploadResult> SaveAvatarAsync(IFormFile? file, CancellationToken cancellationToken = default) =>
            SaveImageAsync(file, AvatarImageDirectory, cancellationToken);

        public Task<UploadResult> SaveVideoAsync(IFormFile? file, CancellationToken cancellationToken = default) =>
            SaveVideoAsync(file, VideoDirectory, cancellationToken);

        public static Task<UploadResult> SaveImageAsync(IFormFile? file, string rootDirectory, CancellationToken cancellationToken = default) =>
            SaveAsync(file, rootDirectory, ImagePolicy, cancellationToken);

        public static Task<UploadResult> SaveVideoAsync(IFormFile? file, string rootDirectory, CancellationToken cancellationToken = default) =>
            SaveAsync(file, rootDirectory, VideoPolicy, cancellationToken);

        // Test hook: lets a test exercise the streaming size guard with a small limit.
        internal static Task<UploadResult> SaveVideoAsync(IFormFile? file, string rootDirectory, long maxSizeBytes, CancellationToken cancellationToken = default) =>
            SaveAsync(file, rootDirectory, VideoPolicy, cancellationToken, maxSizeBytes);

        public void DeleteCourseImage(string? fileName) => DeleteFile(CourseImageDirectory, fileName);

        public void DeleteAvatar(string? fileName) => DeleteFile(AvatarImageDirectory, fileName);

        public void DeleteVideo(string? fileName) => DeleteFile(VideoDirectory, fileName);

        /// <summary>
        /// Deletes a stored file only when the name is a plain file name and the resolved path
        /// stays under <paramref name="rootDirectory"/>. Old names come from hidden form fields,
        /// so they are untrusted exactly like uploads.
        /// </summary>
        public static bool DeleteFile(string rootDirectory, string? fileName)
        {
            if (!IsSafeFileName(fileName) || !TryResolveUnderRoot(rootDirectory, fileName!, out var fullPath))
            {
                return false;
            }

            try
            {
                if (!System.IO.File.Exists(fullPath))
                {
                    return false;
                }

                System.IO.File.Delete(fullPath);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Old-file cleanup is best effort; it must not fail the request.
                return false;
            }
        }

        private static async Task<UploadResult> SaveAsync(
            IFormFile? file,
            string rootDirectory,
            UploadPolicy policy,
            CancellationToken cancellationToken,
            long? maxSizeBytes = null)
        {
            var sizeLimit = maxSizeBytes ?? policy.MaxSizeBytes;
            if (file is null || file.Length == 0)
            {
                return UploadResult.Fail(EmptyFileMessage);
            }

            if (!IsSafeFileName(file.FileName))
            {
                return UploadResult.Fail(InvalidNameMessage);
            }

            var extension = Path.GetExtension(file.FileName);
            if (!policy.KindsByExtension.TryGetValue(extension, out var declaredKind))
            {
                return UploadResult.Fail(policy.FormatsMessage);
            }

            FileKind? contentTypeKind = null;
            var contentType = NormalizeContentType(file.ContentType);
            if (contentType is not null && contentType != "application/octet-stream")
            {
                if (!policy.KindsByContentType.TryGetValue(contentType, out contentTypeKind))
                {
                    return UploadResult.Fail(policy.FormatsMessage);
                }
            }

            if (file.Length > sizeLimit)
            {
                return UploadResult.Fail(policy.SizeMessage);
            }

            await using var input = file.OpenReadStream();
            var header = new byte[SniffLength];
            var headerLength = await ReadAtMostAsync(input, header, cancellationToken);
            if (headerLength == 0)
            {
                return UploadResult.Fail(EmptyFileMessage);
            }

            if (headerLength > sizeLimit)
            {
                return UploadResult.Fail(policy.SizeMessage);
            }

            var detectedKind = policy.Detect(header.AsSpan(0, headerLength));
            if (detectedKind is null ||
                detectedKind.Family != declaredKind.Family ||
                (contentTypeKind is not null && contentTypeKind.Family != detectedKind.Family))
            {
                return UploadResult.Fail(ContentMismatchMessage);
            }

            var generatedName = Guid.NewGuid().ToString("N") + detectedKind.CanonicalExtension;
            if (!TryResolveUnderRoot(rootDirectory, generatedName, out var fullPath))
            {
                return UploadResult.Fail(InvalidPathMessage);
            }

            var exceededLimit = false;
            try
            {
                Directory.CreateDirectory(Path.GetFullPath(rootDirectory));
                await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await output.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
                var total = (long)headerLength;
                var buffer = new byte[81920];
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    total += read;
                    if (total > sizeLimit)
                    {
                        exceededLimit = true;
                        break;
                    }

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // The client aborted: remove the partial file, then let the request unwind.
                TryDelete(fullPath);
                throw;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                TryDelete(fullPath);
                return UploadResult.Fail(SaveFailedMessage);
            }

            if (exceededLimit)
            {
                TryDelete(fullPath);
                return UploadResult.Fail(policy.SizeMessage);
            }

            return UploadResult.Ok(generatedName);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Best effort: the caller is already reporting the upload failure.
            }
        }

        private static async Task<int> ReadAtMostAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
        {
            var total = 0;
            while (total < buffer.Length)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), cancellationToken);
                if (read == 0)
                {
                    break;
                }

                total += read;
            }

            return total;
        }

        /// <summary>A client name is usable only as a name: no directory part, no root, no dot entries.</summary>
        private static bool IsSafeFileName(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains('\0'))
            {
                return false;
            }

            if (fileName.IndexOfAny(['/', '\\']) >= 0 || Path.IsPathRooted(fileName))
            {
                return false;
            }

            return fileName is not "." and not ".." && Path.GetFileName(fileName) == fileName;
        }

        private static bool TryResolveUnderRoot(string rootDirectory, string fileName, out string fullPath)
        {
            fullPath = string.Empty;
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                return false;
            }

            var fullRoot = Path.GetFullPath(rootDirectory);
            var rootPrefix = fullRoot.EndsWith(Path.DirectorySeparatorChar)
                ? fullRoot
                : fullRoot + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(Path.Combine(fullRoot, fileName));
            if (!candidate.StartsWith(rootPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            fullPath = candidate;
            return true;
        }

        private static string? NormalizeContentType(string? contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return null;
            }

            var separator = contentType.IndexOf(';');
            var value = separator >= 0 ? contentType[..separator] : contentType;
            return value.Trim().ToLowerInvariant();
        }

        private static FileKind? DetectImage(ReadOnlySpan<byte> header)
        {
            if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return Jpeg;
            }

            if (header.Length >= 8 && header[..8].SequenceEqual(PngSignature))
            {
                return Png;
            }

            if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8))
            {
                return Webp;
            }

            return null;
        }

        private static FileKind? DetectVideo(ReadOnlySpan<byte> header)
        {
            if (header.Length >= 12 && header.Slice(4, 4).SequenceEqual("ftyp"u8))
            {
                return Mp4;
            }

            if (header.Length >= 4 && header[..4].SequenceEqual(EbmlMagic))
            {
                if (header.IndexOf("webm"u8) >= 0)
                {
                    return WebM;
                }

                return Mkv;
            }

            if (header.Length >= 4 && header[..4].SequenceEqual("OggS"u8))
            {
                return Ogg;
            }

            return null;
        }

        private delegate FileKind? FileKindDetector(ReadOnlySpan<byte> header);

        private sealed record FileKind(string Family, string CanonicalExtension);

        private sealed class UploadPolicy
        {
            public required string FormatsMessage { get; init; }
            public required string SizeMessage { get; init; }
            public required long MaxSizeBytes { get; init; }
            public required IReadOnlyDictionary<string, FileKind> KindsByExtension { get; init; }
            public required IReadOnlyDictionary<string, FileKind> KindsByContentType { get; init; }
            public required FileKindDetector Detect { get; init; }
        }
    }
}
