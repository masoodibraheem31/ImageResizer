using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.Processing;

namespace ImageResizer.Services;

public record ProcessResult(bool Success, byte[] Bytes, string Format, string? Error);

public class ImageProcessingService
{
    // Resize and compress to fit under maxKb. Keeps aspect ratio, strips metadata, and iteratively lowers quality / downscales.
    public async Task<ProcessResult> ResizeToTargetAsync(
        Stream fileStream,
        int maxKb = 100,
        int maxWidth = 1600,
        int maxHeight = 1600,
        string format = "jpeg",
        int qualityMin = 40,
        int qualityMax = 85,
        int maxDownscaleRounds = 4,
        int minDimension = 320)
    {
        using var image = await Image.LoadAsync(fileStream);

        StripAllMetadata(image.Metadata);

        // Initial constrain by bounding box
        Constrain(image, maxWidth, maxHeight);

        format = NormalizeFormat(format);

        for (int round = 0; round < maxDownscaleRounds; round++)
        {
            // Binary search encoder quality to fit under maxKb
            var bestBytes = await BinarySearchEncodeAsync(image, format, maxKb, qualityMin, qualityMax);
            if (bestBytes != null)
                return new ProcessResult(true, bestBytes, format, null);

            // If not possible at min quality, downscale 90% and retry
            var newWidth = Math.Max(minDimension, (int)(image.Width * 0.9));
            var newHeight = Math.Max(minDimension, (int)(image.Height * 0.9));
            if (newWidth == image.Width && newHeight == image.Height)
                break; // can't downscale further

            image.Mutate(ctx =>
            {
                ctx.Resize(new ResizeOptions
                {
                    Mode = ResizeMode.Max,
                    Size = new Size(newWidth, newHeight),
                    Sampler = KnownResamplers.Lanczos3,
                    Compand = true
                });
            });
        }

        return new ProcessResult(false, Array.Empty<byte>(), format, $"Unable to fit under {maxKb} KB with acceptable quality. Consider smaller dimensions.");
    }

    // Compress only: no resizing. Optionally target maxKb via quality search; otherwise use fixed quality.
    public async Task<ProcessResult> CompressAsync(
        Stream fileStream,
        string format = "jpeg",
        int quality = 75,
        bool stripMetadata = true,
        int? maxKb = null,
        int qualityMin = 40,
        int qualityMax = 95)
    {
        using var image = await Image.LoadAsync(fileStream);

        if (stripMetadata)
            StripAllMetadata(image.Metadata);

        format = NormalizeFormat(format);

        if (maxKb.HasValue)
        {
            var bestBytes = await BinarySearchEncodeAsync(image, format, maxKb.Value, qualityMin, qualityMax);
            if (bestBytes != null)
                return new ProcessResult(true, bestBytes, format, null);

            return new ProcessResult(false, Array.Empty<byte>(), format, $"Unable to compress under {maxKb.Value} KB at minimum quality {qualityMin}.");
        }
        else
        {
            var bytes = await EncodeAsync(image, format, quality);
            return new ProcessResult(true, bytes, format, null);
        }
    }

    // Helpers

    private static void Constrain(Image image, int maxWidth, int maxHeight)
    {
        image.Mutate(ctx =>
        {
            ctx.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(maxWidth, maxHeight),
                Sampler = KnownResamplers.Lanczos3,
                Compand = true
            });
        });
    }

    private static string NormalizeFormat(string format)
    {
        var f = (format ?? "jpeg").Trim().ToLowerInvariant();
        return (f == "webp" || f == "jpeg" || f == "jpg") ? (f == "jpg" ? "jpeg" : f) : "jpeg";
    }

    private static void StripAllMetadata(ImageMetadata metadata)
    {
        // Remove EXIF, ICC, and XMP to save bytes
        metadata.ExifProfile = null;
        metadata.IccProfile = null;
        metadata.XmpProfile = null;
    }

    private static async Task<byte[]?> BinarySearchEncodeAsync(Image image, string format, int maxKb, int qMin, int qMax)
    {
        byte[]? best = null;
        int low = qMin, high = qMax;

        while (low <= high)
        {
            int mid = (low + high) / 2;
            var bytes = await EncodeAsync(image, format, mid);
            if (bytes.Length <= maxKb * 1024)
            {
                best = bytes;      // fits, try higher quality
                low = mid + 1;
            }
            else
            {
                high = mid - 1;    // too big, lower quality
            }
        }
        return best;
    }

    private static async Task<byte[]> EncodeAsync(Image image, string format, int quality)
    {
        using var ms = new MemoryStream();

        switch (format)
        {
            case "webp":
                var webp = new WebpEncoder
                {
                    Quality = quality,
                    FileFormat = WebpFileFormatType.Lossy
                };
                await image.SaveAsWebpAsync(ms, webp);
                break;

            case "jpeg":
            default:
                var jpeg = new JpegEncoder
                {
                    Quality = quality
                    // Optionally: ColorType = JpegEncodingColor.Luminance to reduce color data for some photos
                };
                await image.SaveAsJpegAsync(ms, jpeg);
                break;
        }

        return ms.ToArray();
    }
}

