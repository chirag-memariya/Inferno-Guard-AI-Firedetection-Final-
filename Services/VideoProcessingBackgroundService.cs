using FireDetectionWebApp.Models;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Background service for processing video detection jobs
/// </summary>
public class VideoProcessingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<VideoProcessingBackgroundService> _logger;

    public VideoProcessingBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<VideoProcessingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Video Processing Background Service started");

        // Cleanup old jobs every hour
        var cleanupTimer = new PeriodicTimer(TimeSpan.FromHours(1));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); // Check for new jobs every 5 seconds

                using var scope = _serviceProvider.CreateScope();
                var jobStorage = scope.ServiceProvider.GetRequiredService<JobStorageService>();
                var videoProcessingService = scope.ServiceProvider.GetRequiredService<VideoProcessingService>();
                var alertService = scope.ServiceProvider.GetRequiredService<AlertService>();

                // Get pending jobs
                var pendingJobs = jobStorage.GetPendingJobs().ToList();

                if (pendingJobs.Any())
                {
                    _logger.LogInformation("Found {Count} pending job(s)", pendingJobs.Count);

                    // Process each pending job
                    foreach (var job in pendingJobs)
                    {
                        _ = Task.Run(async () => await ProcessJobAsync(job, stoppingToken), stoppingToken);
                    }
                }

                // Cleanup old jobs periodically
                // Note: PeriodicTimer doesn't have a simple check, so we just continue
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when stopping
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in background service main loop");
            }
        }

        _logger.LogInformation("Video Processing Background Service stopped");
    }

    private async Task ProcessJobAsync(VideoProcessingJob job, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        
        try
        {
            var jobStorage = scope.ServiceProvider.GetRequiredService<JobStorageService>();
            var videoProcessingService = scope.ServiceProvider.GetRequiredService<VideoProcessingService>();
            var alertService = scope.ServiceProvider.GetRequiredService<AlertService>();
            var videoSourceFactory = scope.ServiceProvider.GetRequiredService<ILogger<FileVideoSourceService>>();
            var videoSource = new FileVideoSourceService(videoSourceFactory);

            _logger.LogInformation("Starting processing for job: {JobId}", job.Id);

            // Subscribe to fire detection events
            videoProcessingService.OnFireDetected += async (detection, fileName) =>
            {
                try
                {
                    await alertService.SendAlertAsync(detection, fileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send alert for detection: {DetectionId}", detection.Id);
                }
            };

            // Process the video
            var result = await videoProcessingService.ProcessVideoAsync(job, videoSource, cancellationToken);
            
            // Update job in storage
            jobStorage.UpdateJob(result);

            _logger.LogInformation(
                "Completed processing for job: {JobId}, Status: {Status}, Detections: {Detections}",
                job.Id, result.Status, result.DetectionsCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing job: {JobId}", job.Id);
            
            var jobStorage = scope.ServiceProvider.GetRequiredService<JobStorageService>();
            job.Status = ProcessingStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.EndTime = DateTime.UtcNow;
            jobStorage.UpdateJob(job);
        }
    }
}
