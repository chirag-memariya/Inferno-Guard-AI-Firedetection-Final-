using FireDetectionWebApp.Models;
using OpenCvSharp;

namespace FireDetectionWebApp.Services;

/// <summary>
/// File-based video source implementation using OpenCvSharp
/// </summary>
public class FileVideoSourceService : IVideoSourceService
{
    private VideoCapture? _capture;
    private VideoMetadata? _metadata;
    private readonly ILogger<FileVideoSourceService> _logger;

    public FileVideoSourceService(ILogger<FileVideoSourceService> logger)
    {
        _logger = logger;
    }

    public Task<VideoMetadata> OpenAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Video file not found: {filePath}");
        }

        _capture = new VideoCapture(filePath);

        if (!_capture.IsOpened())
        {
            throw new InvalidOperationException($"Failed to open video file: {filePath}");
        }

        var fps = _capture.Fps;
        var totalFrames = (int)_capture.FrameCount;
        var width = (int)_capture.FrameWidth;
        var height = (int)_capture.FrameHeight;
        var duration = totalFrames / fps;

        _metadata = new VideoMetadata
        {
            Fps = fps,
            TotalFrames = totalFrames,
            Width = width,
            Height = height,
            DurationSeconds = duration,
            FileSizeBytes = new FileInfo(filePath).Length
        };

        _logger.LogInformation(
            "Video opened: {Width}x{Height}, {Fps} FPS, {Frames} frames, {Duration:F2}s",
            width, height, fps, totalFrames, duration);

        return Task.FromResult(_metadata);
    }

    public async IAsyncEnumerable<(Mat Frame, int FrameNumber, double TimeSeconds)> ReadFramesAsync(
        CancellationToken cancellationToken = default)
    {
        if (_capture == null || _metadata == null)
        {
            throw new InvalidOperationException("Video source not opened. Call OpenAsync first.");
        }

        int frameNumber = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            var frame = new Mat();
            
            // Read frame from video
            bool success = await Task.Run(() => _capture.Read(frame), cancellationToken);

            if (!success || frame.Empty())
            {
                frame.Dispose();
                break; // End of video
            }

            double timeSeconds = frameNumber / _metadata.Fps;

            yield return (frame, frameNumber, timeSeconds);

            frameNumber++;

            // Allow other tasks to run
            await Task.Yield();
        }
    }

    public void Close()
    {
        if (_capture != null)
        {
            _capture.Release();
            _capture.Dispose();
            _capture = null;
            _logger.LogInformation("Video source closed");
        }
    }
}
