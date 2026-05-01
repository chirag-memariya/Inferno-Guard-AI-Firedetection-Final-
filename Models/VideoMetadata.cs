namespace FireDetectionWebApp.Models;

/// <summary>
/// Metadata about a video file
/// </summary>
public class VideoMetadata
{
    public int Width { get; set; }
    public int Height { get; set; }
    public double Fps { get; set; }
    public int TotalFrames { get; set; }
    public double DurationSeconds { get; set; }
    public long FileSizeBytes { get; set; }
}
