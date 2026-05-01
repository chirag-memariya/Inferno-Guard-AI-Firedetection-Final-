using FireDetectionWebApp.Models;
using Microsoft.Extensions.Options;
using OpenCvSharp;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Service that orchestrates video processing, frame extraction, and fire detection
/// </summary>
public class VideoProcessingService
{
    private readonly IFireDetectionService _fireDetectionService;
    private readonly ILogger<VideoProcessingService> _logger;
    private readonly DetectionSettings _settings;

    // Event triggered when fire is detected
    public event Action<DetectionResult, string>? OnFireDetected;

    public VideoProcessingService(
        IFireDetectionService fireDetectionService,
        IOptions<DetectionSettings> settings,
        ILogger<VideoProcessingService> logger)
    {
        _fireDetectionService = fireDetectionService;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Processes a video file and detects fire in frames
    /// </summary>
    public async Task<VideoProcessingJob> ProcessVideoAsync(
        VideoProcessingJob job,
        IVideoSourceService videoSource,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting video processing for job: {JobId}, File: {FileName}", 
                job.Id, job.FileName);

            // Open video source
            job.Metadata = await videoSource.OpenAsync(job.FilePath);
            job.Status = ProcessingStatus.Processing;
            job.TotalFrames = job.Metadata.TotalFrames;
            job.FramesAnalyzed = 0;

            int processedFrames = 0;
            int totalFrames = job.Metadata.TotalFrames;
            bool alertSent = false; // Track if we've already sent an alert for this video

            // Process frames
            await foreach (var (frame, frameNumber, timeSeconds) in videoSource.ReadFramesAsync(cancellationToken))
            {
                try
                {
                    // Check every Nth frame as configured
                    if (frameNumber % _settings.CheckEveryNthFrame == 0)
                    {
                        _logger.LogDebug("Analyzing frame {FrameNumber}/{TotalFrames}", frameNumber, totalFrames);

                        // Run fire detection
                        var detection = await _fireDetectionService.DetectAsync(frame, frameNumber, timeSeconds);

                        if (detection != null)
                        {
                            // Save detected frame image
                            string imagePath = await SaveDetectedFrameAsync(frame, job.FileName, frameNumber, timeSeconds);
                            detection.DetectedImagePath = imagePath;

                            // Add to job detections
                            job.Detections.Add(detection);
                            job.DetectionsCount++;

                            // Trigger event for alert service ONLY ONCE per video
                            if (!alertSent)
                            {
                                OnFireDetected?.Invoke(detection, job.FileName);
                                alertSent = true;
                                _logger.LogInformation("🚨 Emergency alert sent for {FileName}", job.FileName);
                            }

                            _logger.LogWarning(
                                "🔥 ALERT: Fire detected in {FileName} at frame {Frame} ({Time:F2}s), Confidence: {Confidence:P2}",
                                job.FileName, frameNumber, timeSeconds, detection.Confidence);
                        }
                    }

                    processedFrames++;
                    job.FramesAnalyzed = processedFrames;

                    // Update progress
                    job.Progress = (double)processedFrames / totalFrames * 100;

                    // Log progress every 10%
                    if (processedFrames % (totalFrames / 10 + 1) == 0)
                    {
                        _logger.LogInformation(
                            "Progress: {Progress:F1}% ({Processed}/{Total} frames), Detections: {Detections}",
                            job.Progress, processedFrames, totalFrames, job.DetectionsCount);
                    }
                }
                finally
                {
                    // Dispose frame to free memory
                    frame?.Dispose();
                }
            }

            // Processing complete
            videoSource.Close();
            job.Status = ProcessingStatus.Completed;
            job.EndTime = DateTime.UtcNow;
            job.Progress = 100;

            _logger.LogInformation(
                "✓ Video processing completed for job: {JobId}. Total detections: {Detections}, Duration: {Duration:F2}s",
                job.Id, job.DetectionsCount, (job.EndTime.Value - job.StartTime).TotalSeconds);

            return job;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing video for job: {JobId}", job.Id);
            job.Status = ProcessingStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.EndTime = DateTime.UtcNow;
            videoSource.Close();
            throw;
        }
    }

    /// <summary>
    /// Saves a detected frame as an image file
    /// </summary>
    private async Task<string> SaveDetectedFrameAsync(Mat frame, string videoFileName, int frameNumber, double timeSeconds)
    {
        try
        {
            // Ensure detection folder exists
            if (!Directory.Exists(_settings.DetectionFolder))
            {
                Directory.CreateDirectory(_settings.DetectionFolder);
            }

            // Generate filename: videoname_frame123_4.5s.jpg
            string videoNameWithoutExt = Path.GetFileNameWithoutExtension(videoFileName);
            string imageName = $"{videoNameWithoutExt}_frame{frameNumber}_{timeSeconds:F1}s.jpg";
            string imagePath = Path.Combine(_settings.DetectionFolder, imageName);

            // Save frame as JPEG
            await Task.Run(() => Cv2.ImWrite(imagePath, frame));

            _logger.LogDebug("Saved detected frame to: {ImagePath}", imagePath);

            return imageName; // Return relative path for serving via API
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save detected frame image");
            return string.Empty;
        }
    }
}
