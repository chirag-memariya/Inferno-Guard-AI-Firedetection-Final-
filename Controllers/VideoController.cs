using FireDetectionWebApp.Models;
using FireDetectionWebApp.Services;
using FireDetectionWebApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FireDetectionWebApp.Controllers;

/// <summary>
/// API controller for video upload and fire detection operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class VideoController : ControllerBase
{
    private readonly JobStorageService _jobStorage;
    private readonly DetectionSettings _settings;
    private readonly ILogger<VideoController> _logger;

    private static readonly string[] AllowedExtensions = { ".mp4", ".avi", ".mov" };

    public VideoController(
        JobStorageService jobStorage,
        IOptions<DetectionSettings> settings,
        ILogger<VideoController> logger)
    {
        _jobStorage = jobStorage;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Upload a video file for fire detection analysis
    /// </summary>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(UploadResponseViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadVideo(IFormFile file)
    {
        try
        {
            // Validate file
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            // Check file extension
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return BadRequest(new
                {
                    error = $"Invalid file type. Allowed types: {string.Join(", ", AllowedExtensions)}"
                });
            }

            // Check file size
            var maxSizeBytes = _settings.MaxUploadSizeMB * 1024 * 1024;
            if (file.Length > maxSizeBytes)
            {
                return BadRequest(new
                {
                    error = $"File too large. Maximum size: {_settings.MaxUploadSizeMB}MB"
                });
            }

            // Ensure upload folder exists
            if (!Directory.Exists(_settings.UploadFolder))
            {
                Directory.CreateDirectory(_settings.UploadFolder);
            }

            // Generate unique filename
            var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(_settings.UploadFolder, uniqueFileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("Video uploaded: {FileName} ({Size} bytes)", file.FileName, file.Length);

            // Create processing job
            var job = _jobStorage.CreateJob(file.FileName, filePath);

            return Ok(new UploadResponseViewModel
            {
                JobId = job.Id,
                FileName = file.FileName,
                Message = "Video uploaded successfully. Processing will begin shortly."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading video");
            return StatusCode(500, new { error = "Failed to upload video", detail = ex.Message });
        }
    }

    /// <summary>
    /// Get the status of a video processing job
    /// </summary>
    [HttpGet("status/{jobId}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetStatus(string jobId)
    {
        var job = _jobStorage.GetJob(jobId);

        if (job == null)
        {
            return NotFound(new { error = "Job not found" });
        }

        return Ok(new
        {
            jobId = job.Id,
            fileName = job.FileName,
            status = job.Status.ToString(),
            progress = job.Progress,
            framesAnalyzed = job.FramesAnalyzed,
            totalFrames = job.TotalFrames,
            detectionsCount = job.DetectionsCount,
            startTime = job.StartTime,
            endTime = job.EndTime,
            errorMessage = job.ErrorMessage,
            metadata = job.Metadata
        });
    }

    /// <summary>
    /// Get detection results for a completed job
    /// </summary>
    [HttpGet("results/{jobId}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetResults(string jobId)
    {
        var job = _jobStorage.GetJob(jobId);

        if (job == null)
        {
            return NotFound(new { error = "Job not found" });
        }

        var detectionViewModels = job.Detections.Select(d => new DetectionViewModel
        {
            Id = d.Id,
            FrameNumber = d.FrameNumber,
            TimeSeconds = d.TimeSeconds,
            TimeDisplay = FormatTime(d.TimeSeconds),
            Confidence = d.Confidence,
            ConfidenceDisplay = $"{d.Confidence:P2}",
            ClassName = d.ClassName,
            ImageUrl = $"/api/video/images/{d.DetectedImagePath}",
            DetectedAt = d.DetectedAt.ToString("yyyy-MM-dd HH:mm:ss")
        }).ToList();

        return Ok(new
        {
            jobId = job.Id,
            fileName = job.FileName,
            status = job.Status.ToString(),
            detectionsCount = job.DetectionsCount,
            detections = detectionViewModels,
            processingTime = job.EndTime.HasValue 
                ? (double?)(job.EndTime.Value - job.StartTime).TotalSeconds 
                : null
        });
    }

    /// <summary>
    /// Serve a detected frame image
    /// </summary>
    [HttpGet("images/{imageName}")]
    public IActionResult GetImage(string imageName)
    {
        try
        {
            var imagePath = Path.Combine(_settings.DetectionFolder, imageName);

            if (!System.IO.File.Exists(imagePath))
            {
                return NotFound(new { error = "Image not found" });
            }

            var imageBytes = System.IO.File.ReadAllBytes(imagePath);
            return File(imageBytes, "image/jpeg");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving image: {ImageName}", imageName);
            return StatusCode(500, new { error = "Failed to retrieve image" });
        }
    }

    /// <summary>
    /// Get all jobs (for admin/debugging)
    /// </summary>
    [HttpGet("jobs")]
    public IActionResult GetAllJobs()
    {
        var jobs = _jobStorage.GetAllJobs().Select(j => new
        {
            jobId = j.Id,
            fileName = j.FileName,
            status = j.Status.ToString(),
            progress = j.Progress,
            detectionsCount = j.DetectionsCount,
            startTime = j.StartTime,
            endTime = j.EndTime
        });

        return Ok(jobs);
    }

    private static string FormatTime(double seconds)
    {
        var timeSpan = TimeSpan.FromSeconds(seconds);
        return timeSpan.ToString(@"mm\:ss\.ff");
    }
}
