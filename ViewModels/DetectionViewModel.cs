namespace FireDetectionWebApp.ViewModels;

/// <summary>
/// View model for displaying detection results on dashboard
/// </summary>
public class DetectionViewModel
{
    public string Id { get; set; } = string.Empty;
    public int FrameNumber { get; set; }
    public string TimeDisplay { get; set; } = string.Empty;
    public double TimeSeconds { get; set; }
    public float Confidence { get; set; }
    public string ConfidenceDisplay { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string DetectedAt { get; set; } = string.Empty;
}
