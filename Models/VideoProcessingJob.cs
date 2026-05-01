namespace FireDetectionWebApp.Models;

/// <summary>
/// Represents a video processing job with status tracking
/// </summary>
public class VideoProcessingJob
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;
    public double Progress { get; set; } = 0.0;
    public int FramesAnalyzed { get; set; } = 0;
    public int TotalFrames { get; set; } = 0;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int DetectionsCount { get; set; } = 0;
    public List<DetectionResult> Detections { get; set; } = new();
    public string? ErrorMessage { get; set; }
    public VideoMetadata? Metadata { get; set; }
}

/// <summary>
/// Status of video processing
/// </summary>
public enum ProcessingStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}
