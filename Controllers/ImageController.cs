using FireDetectionWebApp.Models;
using FireDetectionWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OpenCvSharp;

namespace FireDetectionWebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImageController : ControllerBase
{
    private readonly IFireDetectionService _fireDetectionService;
    private readonly AlertService _alertService;
    private readonly DetectionSettings _settings;
    private readonly ILogger<ImageController> _logger;

    public ImageController(
        IFireDetectionService fireDetectionService,
        AlertService alertService,
        IOptions<DetectionSettings> settings,
        ILogger<ImageController> logger)
    {
        _fireDetectionService = fireDetectionService;
        _alertService = alertService;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Detect fire in an uploaded image
    /// </summary>
    [HttpPost("detect")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DetectFire(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No image file provided" });
        }

        // Validate file type
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".bmp" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
        {
            return BadRequest(new { error = "Invalid file format. Please upload JPG, PNG, or BMP images." });
        }

        try
        {
            _logger.LogInformation("Processing image: {FileName}", file.FileName);

            // Load image from stream
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            // Decode image using OpenCvSharp
            var imageData = stream.ToArray();
            using var mat = Mat.FromImageData(imageData);

            if (mat.Empty())
            {
                return BadRequest(new { error = "Failed to load image. The file may be corrupted." });
            }

            _logger.LogInformation("Image loaded: {Width}x{Height}", mat.Width, mat.Height);

            // Run fire detection
            var detection = await _fireDetectionService.DetectAsync(mat, 0, 0);

            bool fireDetected = detection != null;
            float confidence = detection?.Confidence ?? 0f;

            if (fireDetected)
            {
                _logger.LogWarning("🔥 FIRE DETECTED in image {FileName}! Confidence: {Confidence:P2}", 
                    file.FileName, confidence);

                // Save detected image
                var detectionFolder = _settings.DetectionFolder;
                Directory.CreateDirectory(detectionFolder);
                var imagePath = Path.Combine(detectionFolder, 
                    $"Image_{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}.jpg");
                mat.SaveImage(imagePath);

                _logger.LogInformation("Detected image saved to: {ImagePath}", imagePath);

                // Trigger alert service
                try
                {
                    await _alertService.SendAlertAsync(detection, file.FileName);
                    _logger.LogInformation("✓ Alert sent successfully for image: {FileName}", file.FileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send alert for image: {FileName}", file.FileName);
                }

                return Ok(new
                {
                    fireDetected = true,
                    confidence = confidence,
                    className = detection.ClassName,
                    message = "Fire detected in the image! Emergency services have been notified.",
                    imagePath = imagePath,
                    boundingBox = detection.BoundingBox
                });
            }
            else
            {
                _logger.LogInformation("No fire detected in image: {FileName}", file.FileName);

                return Ok(new
                {
                    fireDetected = false,
                    confidence = 0f,
                    message = "No fire detected in the image."
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image: {FileName}", file.FileName);
            return StatusCode(500, new { error = $"Error processing image: {ex.Message}" });
        }
    }
}
