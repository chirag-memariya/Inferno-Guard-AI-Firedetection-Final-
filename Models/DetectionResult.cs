namespace FireDetectionWebApp.Models;

/// <summary>
/// Represents a single fire/smoke detection result from a video frame
/// </summary>
public class DetectionResult
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public int FrameNumber { get; set; }
    public double TimeSeconds { get; set; }
    public float Confidence { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public BoundingBox? BoundingBox { get; set; }
    public string DetectedImagePath { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Bounding box coordinates for detected object
/// </summary>
public class BoundingBox
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}
