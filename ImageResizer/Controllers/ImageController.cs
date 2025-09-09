using ImageResizer.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageResizer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImageController : ControllerBase
{
    private readonly ImageProcessingService _service;
    public ImageController(ImageProcessingService service) => _service = service;

    [HttpPost("resize")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Resize(
        IFormFile file,
        [FromQuery] int maxKb = 100,
        [FromQuery] int maxWidth = 1600,
        [FromQuery] int maxHeight = 1600,
        [FromQuery] string format = "jpeg")
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        var allowed = new[] { "image/jpeg", "image/png", "image/webp", "image/gif", "image/bmp", "image/tiff" };
        if (!allowed.Contains(file.ContentType))
            return BadRequest("Unsupported content type.");

        using var stream = file.OpenReadStream();
        var result = await _service.ResizeToTargetAsync(stream, maxKb, maxWidth, maxHeight, format);

        if (!result.Success)
            return BadRequest(result.Error);

        var contentType = result.Format == "webp" ? "image/webp" : "image/jpeg";
        return File(result.Bytes, contentType, fileDownloadName: $"resized.{result.Format}");
    }

    [HttpPost("compress")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Compress(
        IFormFile file,
        [FromQuery] string format = "jpeg",
        [FromQuery] int quality = 75,          // used when maxKb is null
        [FromQuery] bool stripMetadata = true,
        [FromQuery] int? maxKb = null,         // if set, we fit under this cap by binary-searching quality
        [FromQuery] int minQuality = 40,
        [FromQuery] int maxQuality = 95)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        var allowed = new[] { "image/jpeg", "image/png", "image/webp", "image/gif", "image/bmp", "image/tiff" };
        if (!allowed.Contains(file.ContentType))
            return BadRequest("Unsupported content type.");

        using var stream = file.OpenReadStream();
        var result = await _service.CompressAsync(stream, format, quality, stripMetadata, maxKb, minQuality, maxQuality);

        if (!result.Success)
            return BadRequest(result.Error);

        var contentType = result.Format == "webp" ? "image/webp" : "image/jpeg";
        return File(result.Bytes, contentType, fileDownloadName: $"compressed.{result.Format}");
    }
}
