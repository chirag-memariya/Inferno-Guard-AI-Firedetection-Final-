namespace FireDetectionWebApp.Models;

/// <summary>
/// Configuration settings for fire detection loaded from appsettings.json
/// </summary>
public class DetectionSettings
{
    public string ModelPath { get; set; } = "Models/fire_model.onnx";
    public float ConfidenceThreshold { get; set; } = 0.70f;
    public int CheckEveryNthFrame { get; set; } = 10;
    public string AlertApiUrl { get; set; } = string.Empty;
    public int InputImageWidth { get; set; } = 640;
    public int InputImageHeight { get; set; } = 640;
    public string UploadFolder { get; set; } = "Uploads";
    public string DetectionFolder { get; set; } = "Detections";
    public int MaxUploadSizeMB { get; set; } = 500;
    public string AlertApiUsername { get; set; } = string.Empty;
    public string AlertApiPassword { get; set; } = string.Empty;
    public bool ForceDetection { get; set; } = false;
}
