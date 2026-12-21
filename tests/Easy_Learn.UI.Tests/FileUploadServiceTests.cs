using Easy_Learn.UI.Services.FileUpload;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Easy_Learn.UI.Tests;

public sealed class FileUploadServiceTests : IDisposable
{
    // 1x1 transparent PNG.
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "easylearn-uploads", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static FormFile CreateFile(
        byte[] content,
        string fileName,
        string contentType,
        long? declaredLength = null)
    {
        return new FormFile(new MemoryStream(content), 0, declaredLength ?? content.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static byte[] Mp4Header(int length = 24)
    {
        var header = new byte[length];
        "ftyp"u8.CopyTo(header.AsSpan(4));
        "isom"u8.CopyTo(header.AsSpan(8));
        return header;
    }

    private static byte[] WebmHeader()
    {
        var header = new byte[16];
        new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }.CopyTo(header, 0);
        "webm"u8.CopyTo(header.AsSpan(8));
        return header;
    }

    private static byte[] MkvHeader()
    {
        var header = new byte[20];
        new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }.CopyTo(header, 0);
        "matroska"u8.CopyTo(header.AsSpan(8));
        return header;
    }

    private static byte[] OggHeader()
    {
        var header = new byte[16];
        "OggS"u8.CopyTo(header);
        return header;
    }

    public static IEnumerable<object[]> AcceptedVideos()
    {
        yield return new object[] { Mp4Header(), "clip.mp4", "video/mp4", ".mp4" };
        yield return new object[] { WebmHeader(), "clip.webm", "video/webm", ".webm" };
        yield return new object[] { MkvHeader(), "clip.mkv", "video/x-matroska", ".mkv" };
        yield return new object[] { OggHeader(), "clip.ogg", "video/ogg", ".ogg" };
    }

    [Fact]
    public void UploadDirectories_ComeFromTheHostWebRoot_NotTheWorkingDirectory()
    {
        var webRoot = Path.Combine(_root, "wwwroot");
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(webRoot);
        var service = new FileUploadService(environment.Object);

        Assert.Equal(Path.Combine(webRoot, "Images", "course"), service.CourseImageDirectory);
        Assert.Equal(Path.Combine(webRoot, "Videos"), service.VideoDirectory);
    }

    [Fact]
    public void UploadDirectories_FallBackToContentRoot_WhenWebRootIsMissing()
    {
        var contentRoot = Path.Combine(_root, "content");
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(string.Empty);
        environment.SetupGet(e => e.ContentRootPath).Returns(contentRoot);
        var service = new FileUploadService(environment.Object);

        Assert.Equal(Path.Combine(contentRoot, "wwwroot", "Videos"), service.VideoDirectory);
    }

    [Fact]
    public async Task SaveImageAsync_WithValidPng_StoresServerGeneratedName()
    {
        var result = await FileUploadService.SaveImageAsync(
            CreateFile(OnePixelPng, "course.png", "image/png"), _root);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.FileName);
        Assert.Matches("^[0-9a-f]{32}\\.png$", result.FileName!);
        Assert.NotEqual("course.png", result.FileName);
        Assert.Equal(OnePixelPng, await File.ReadAllBytesAsync(Path.Combine(_root, result.FileName!)));
    }

    [Theory]
    [InlineData("../evil.png")]
    [InlineData("..\\evil.png")]
    [InlineData("/tmp/evil.png")]
    public async Task SaveImageAsync_WithPathTraversalName_IsRejected(string fileName)
    {
        var result = await FileUploadService.SaveImageAsync(
            CreateFile(OnePixelPng, fileName, "image/png"), _root);

        Assert.False(result.Success);
        Assert.Null(result.FileName);
        Assert.Contains("نام فایل", result.ErrorMessage);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task SaveImageAsync_WithDisallowedExtension_IsRejected()
    {
        var result = await FileUploadService.SaveImageAsync(
            CreateFile([0x4D, 0x5A, 0x00, 0x00], "malware.exe", "application/octet-stream"), _root);

        Assert.False(result.Success);
        Assert.Contains("فرمت تصویر", result.ErrorMessage);
    }

    [Fact]
    public async Task SaveImageAsync_WithWrongMagicBytes_IsRejected()
    {
        var result = await FileUploadService.SaveImageAsync(
            CreateFile("not a png"u8.ToArray(), "fake.png", "image/png"), _root);

        Assert.False(result.Success);
        Assert.Contains("مطابقت ندارد", result.ErrorMessage);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task SaveImageAsync_WithMismatchedContentType_IsRejected()
    {
        var result = await FileUploadService.SaveImageAsync(
            CreateFile(OnePixelPng, "course.png", "image/jpeg"), _root);

        Assert.False(result.Success);
        Assert.Contains("مطابقت ندارد", result.ErrorMessage);
    }

    [Fact]
    public async Task SaveImageAsync_WithOversizedFile_IsRejected()
    {
        var oversized = new byte[(int)FileUploadService.MaxImageSizeBytes + 1];
        OnePixelPng.CopyTo(oversized, 0);

        var result = await FileUploadService.SaveImageAsync(
            CreateFile(oversized, "big.png", "image/png"), _root);

        Assert.False(result.Success);
        Assert.Contains("حجم", result.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(AcceptedVideos))]
    public async Task SaveVideoAsync_WithValidVideo_StoresServerGeneratedName(
        byte[] content,
        string fileName,
        string contentType,
        string expectedExtension)
    {
        var result = await FileUploadService.SaveVideoAsync(
            CreateFile(content, fileName, contentType), _root);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.FileName);
        Assert.Matches("^[0-9a-f]{32}$", Path.GetFileNameWithoutExtension(result.FileName!));
        Assert.Equal(expectedExtension, Path.GetExtension(result.FileName));
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_root, result.FileName!)));
    }

    [Fact]
    public async Task SaveVideoAsync_WithWrongMagicBytes_IsRejected()
    {
        var result = await FileUploadService.SaveVideoAsync(
            CreateFile("not an mp4"u8.ToArray(), "clip.mp4", "video/mp4"), _root);

        Assert.False(result.Success);
        Assert.Contains("مطابقت ندارد", result.ErrorMessage);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task SaveVideoAsync_WithMismatchedContentType_IsRejected()
    {
        var result = await FileUploadService.SaveVideoAsync(
            CreateFile(Mp4Header(), "clip.mp4", "video/webm"), _root);

        Assert.False(result.Success);
        Assert.Contains("مطابقت ندارد", result.ErrorMessage);
    }

    [Fact]
    public async Task SaveVideoAsync_WithOversizedFile_IsRejected()
    {
        // The declared length passes the pre-check; the stream is bigger than the limit,
        // so the streaming guard has to reject it and remove the partial file.
        var content = new byte[96];
        Mp4Header(64).CopyTo(content, 0);
        // A form file whose declared length lies: OpenReadStream still yields all 96 bytes.
        var file = new StubFormFile(new MemoryStream(content), length: 16, "clip.mp4", "video/mp4");

        var result = await FileUploadService.SaveVideoAsync(file, _root, maxSizeBytes: 80);

        Assert.False(result.Success);
        Assert.Contains("حجم", result.ErrorMessage);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task SaveVideoAsync_WhenCancelledMidStream_DeletesPartialFile()
    {
        var file = new FormFile(new CancellingStream(Mp4Header(64)), 0, 100, "file", "clip.mp4")
        {
            Headers = new HeaderDictionary(),
            ContentType = "video/mp4"
        };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => FileUploadService.SaveVideoAsync(file, _root));

        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task SaveAvatarAsync_AcceptsValidPng_AndRejectsSpoofedExtensionOrTraversal()
    {
        var webRoot = Path.Combine(_root, "wwwroot");
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(webRoot);
        var service = new FileUploadService(environment.Object);

        Assert.Equal(Path.Combine(webRoot, "Images", "avatars"), service.AvatarImageDirectory);

        var ok = await service.SaveAvatarAsync(CreateFile(OnePixelPng, "avatar.png", "image/png"));
        Assert.True(ok.Success, ok.ErrorMessage);
        Assert.NotNull(ok.FileName);
        Assert.Matches("^[0-9a-f]{32}\\.png$", ok.FileName!);
        Assert.True(File.Exists(Path.Combine(service.AvatarImageDirectory, ok.FileName!)));

        var spoofed = await service.SaveAvatarAsync(CreateFile("not a jpeg"u8.ToArray(), "avatar.jpg", "image/jpeg"));
        Assert.False(spoofed.Success);
        Assert.Null(spoofed.FileName);

        var traversal = await service.SaveAvatarAsync(CreateFile(OnePixelPng, "../evil.png", "image/png"));
        Assert.False(traversal.Success);
        Assert.Null(traversal.FileName);

        // Only the valid PNG should exist in the avatars directory.
        Assert.Single(Directory.EnumerateFiles(service.AvatarImageDirectory));

        service.DeleteAvatar(ok.FileName);
        Assert.False(File.Exists(Path.Combine(service.AvatarImageDirectory, ok.FileName!)));
    }

    [Fact]
    public void DeleteFile_WithPathTraversalName_DoesNotDeleteOutsideRoot()
    {
        Directory.CreateDirectory(_root);
        var outside = Path.Combine(
            Path.GetTempPath(), $"easylearn-outside-{Guid.NewGuid():N}.txt");
        File.WriteAllText(outside, "keep");
        try
        {
            var deleted = FileUploadService.DeleteFile(_root, "../" + Path.GetFileName(outside));

            Assert.False(deleted);
            Assert.True(File.Exists(outside));
        }
        finally
        {
            File.Delete(outside);
        }
    }

    /// <summary>A form file whose declared length can differ from what its stream returns.</summary>
    private sealed class StubFormFile : IFormFile
    {
        private readonly Stream _stream;

        public StubFormFile(Stream stream, long length, string fileName, string contentType)
        {
            _stream = stream;
            Length = length;
            FileName = fileName;
            ContentType = contentType;
        }

        public string ContentType { get; }
        public string ContentDisposition => $"form-data; name=\"file\"; filename=\"{FileName}\"";
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public long Length { get; }
        public string Name => "file";
        public string FileName { get; }

        public void CopyTo(Stream target) => throw new NotSupportedException();

        public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Stream OpenReadStream() => _stream;
    }

    /// <summary>Yields a prefix, then behaves like a client abort.</summary>
    private sealed class CancellingStream : Stream
    {
        private readonly byte[] _prefix;
        private int _position;

        public CancellingStream(byte[] prefix) => _prefix = prefix;

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => _prefix.Length;
        public override long Position
        {
            get => _position;
            set => _position = checked((int)value);
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_position >= _prefix.Length)
            {
                return ValueTask.FromException<int>(new OperationCanceledException());
            }

            var count = Math.Min(buffer.Length, _prefix.Length - _position);
            _prefix.AsSpan(_position, count).CopyTo(buffer.Span);
            _position += count;
            return ValueTask.FromResult(count);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            _position = origin switch
            {
                SeekOrigin.Begin => checked((int)offset),
                SeekOrigin.Current => checked((int)(_position + offset)),
                SeekOrigin.End => checked((int)(_prefix.Length + offset)),
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            };
            return _position;
        }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
