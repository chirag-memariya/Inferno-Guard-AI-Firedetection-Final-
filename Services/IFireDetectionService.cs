using FireDetectionWebApp.Models;
using OpenCvSharp;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Interface for fire detection service
/// </summary>
public interface IFireDetectionService
{
    /// <summary>
    /// Detects fire or smoke in a video frame
    /// </summary>
    /// <param name="frame">The video frame to analyze</param>
    /// <param name="frameNumber">Frame number in the video</param>
    /// <param name="timeSeconds">Timestamp in seconds</param>
    /// <returns>Detection result if fire/smoke found, null otherwise</returns>
    Task<DetectionResult?> DetectAsync(Mat frame, int frameNumber, double timeSeconds);
    
    /// <summary>
    /// Checks if the detection model is loaded and ready
    /// </summary>
    bool IsModelLoaded { get; }
}
