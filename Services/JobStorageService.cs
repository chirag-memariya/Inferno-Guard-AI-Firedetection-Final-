using FireDetectionWebApp.Models;
using System.Collections.Concurrent;

namespace FireDetectionWebApp.Services;

/// <summary>
/// In-memory storage for video processing jobs
/// In production, this would be a database
/// </summary>
public class JobStorageService
{
    private readonly ConcurrentDictionary<string, VideoProcessingJob> _jobs = new();
    private readonly ILogger<JobStorageService> _logger;

    public JobStorageService(ILogger<JobStorageService> logger)
    {
        _logger = logger;
    }

    public VideoProcessingJob CreateJob(string fileName, string filePath)
    {
        var job = new VideoProcessingJob
        {
            Id = Guid.NewGuid().ToString(),
            FileName = fileName,
            FilePath = filePath,
            Status = ProcessingStatus.Pending,
            StartTime = DateTime.UtcNow
        };

        _jobs[job.Id] = job;
        _logger.LogInformation("Created new job: {JobId} for file: {FileName}", job.Id, fileName);

        return job;
    }

    public VideoProcessingJob? GetJob(string jobId)
    {
        _jobs.TryGetValue(jobId, out var job);
        return job;
    }

    public IEnumerable<VideoProcessingJob> GetAllJobs()
    {
        return _jobs.Values.OrderByDescending(j => j.StartTime);
    }

    public IEnumerable<VideoProcessingJob> GetPendingJobs()
    {
        return _jobs.Values.Where(j => j.Status == ProcessingStatus.Pending);
    }

    public void UpdateJob(VideoProcessingJob job)
    {
        _jobs[job.Id] = job;
    }

    public void CleanupOldJobs(TimeSpan maxAge)
    {
        var cutoffTime = DateTime.UtcNow - maxAge;
        var oldJobs = _jobs.Values
            .Where(j => j.EndTime.HasValue && j.EndTime.Value < cutoffTime)
            .ToList();

        foreach (var job in oldJobs)
        {
            _jobs.TryRemove(job.Id, out _);
            _logger.LogDebug("Cleaned up old job: {JobId}", job.Id);
        }

        if (oldJobs.Any())
        {
            _logger.LogInformation("Cleaned up {Count} old jobs", oldJobs.Count);
        }
    }
}
