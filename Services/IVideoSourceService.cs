using FireDetectionWebApp.Models;
using OpenCvSharp;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Interface for video source abstraction (file or RTSP stream)
/// </summary>
public interface IVideoSourceService
{
    /// <summary>
    /// Opens a video source and returns metadata
    /// </summary>
    Task<VideoMetadata> OpenAsync(string source);

    /// <summary>
    /// Reads frames from the video source
    /// </summary>
    /// <returns>Enumerable of (frame, frameNumber, timeSeconds)</returns>
    IAsyncEnumerable<(Mat Frame, int FrameNumber, double TimeSeconds)> ReadFramesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Closes the video source and releases resources
    /// </summary>
    void Close();
}
