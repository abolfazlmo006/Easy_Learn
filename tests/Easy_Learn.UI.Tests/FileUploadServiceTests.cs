using Easy_Learn.UI.Services.FileUpload;
using Microsoft.AspNetCore.Http;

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

    private static FormFile CreateFile(byte[] content, string fileName, string contentType)
    {
        return new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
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
}
