using FireDetectionWebApp.Models;
using Microsoft.Extensions.Options;
using OpenCvSharp;
using System.Net.Http.Headers;
using System.Text.Json;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Fire detection service using Roboflow Cloud Detection API
/// Uses cloud-based inference for real-time fire and smoke detection
/// </summary>
public class RoboflowApiFireDetectionService : IFireDetectionService
{
    private readonly DetectionSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RoboflowApiFireDetectionService> _logger;
    
    // Roboflow API configuration
    private const string RoboflowApiUrl = "https://detect.roboflow.com";
    private readonly string _apiKey;
    private readonly string _modelId;

    public bool IsModelLoaded => !string.IsNullOrEmpty(_apiKey);

    public RoboflowApiFireDetectionService(
        IOptions<DetectionSettings> settings,
        IHttpClientFactory httpClientFactory,
        ILogger<RoboflowApiFireDetectionService> logger,
        IConfiguration configuration)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        
        // Get Roboflow configuration from appsettings.json
        _apiKey = configuration["RoboflowSettings:ApiKey"] ?? string.Empty;
        _modelId = configuration["RoboflowSettings:ModelId"] ?? "fire-detection/2";
        
        if (string.IsNullOrEmpty(_apiKey))
        {
            _logger.LogWarning(
                "⚠️  Roboflow API Key not configured. " +
                "Add 'RoboflowSettings:ApiKey' to appsettings.json. " +
                "Get your API key from: https://app.roboflow.com/");
        }
        else
        {
            _logger.LogInformation(
                "✓ Roboflow Fire Detection Service initialized. Model: {ModelId}",
                _modelId);
        }
    }

    public async Task<DetectionResult?> DetectAsync(Mat frame, int frameNumber, double timeSeconds)
    {
        // Force detection mode for testing
        if (_settings.ForceDetection)
        {
            _logger.LogInformation(
                "🔥 FORCED FIRE DETECTION! Frame: {Frame}, Time: {Time:F2}s (Testing Mode)",
                frameNumber, timeSeconds);

            return new DetectionResult
            {
                FrameNumber = frameNumber,
                TimeSeconds = timeSeconds,
                Confidence = 0.95f,
                ClassName = "fire",
                BoundingBox = new BoundingBox
                {
                    X = frame.Width * 0.3f,
                    Y = frame.Height * 0.3f,
                    Width = frame.Width * 0.4f,
                    Height = frame.Height * 0.4f
                }
            };
        }

        if (string.IsNullOrEmpty(_apiKey))
        {
            _logger.LogWarning("Roboflow API key not configured. Skipping detection.");
            return null;
        }

        try
        {
            // Convert frame to JPEG bytes
            var imageBytes = await Task.Run(() => EncodeFrameToJpeg(frame));

            // Call Roboflow Detection API
            var detections = await CallRoboflowApiAsync(imageBytes);

            // Parse response and find best detection
            var bestDetection = ParseRoboflowResponse(detections, frame.Width, frame.Height);

            if (bestDetection != null)
            {
                bestDetection.FrameNumber = frameNumber;
                bestDetection.TimeSeconds = timeSeconds;

                _logger.LogInformation(
                    "🔥 FIRE DETECTED via Roboflow API! Frame: {Frame}, Time: {Time:F2}s, Class: {Class}, Confidence: {Confidence:P2}",
                    frameNumber, timeSeconds, bestDetection.ClassName, bestDetection.Confidence);
            }

            return bestDetection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Roboflow API for frame {FrameNumber}", frameNumber);
            return null;
        }
    }

    /// <summary>
    /// Encodes OpenCV Mat frame to JPEG bytes
    /// </summary>
    private byte[] EncodeFrameToJpeg(Mat frame)
    {
        // Resize if frame is too large (Roboflow has size limits)
        var maxSize = 1500;
        if (frame.Width > maxSize || frame.Height > maxSize)
        {
            var scale = Math.Min((double)maxSize / frame.Width, (double)maxSize / frame.Height);
            var newSize = new Size((int)(frame.Width * scale), (int)(frame.Height * scale));
            using var resized = new Mat();
            Cv2.Resize(frame, resized, newSize);
            return resized.ToBytes(".jpg");
        }

        return frame.ToBytes(".jpg");
    }

    /// <summary>
    /// Calls Roboflow Detection API with image (with automatic retry for transient failures)
    /// </summary>
    private async Task<RoboflowApiResponse> CallRoboflowApiAsync(byte[] imageBytes)
    {
        const int maxRetries = 3;
        var retryDelays = new[] { 500, 1000, 2000 }; // milliseconds

        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromSeconds(15); // Set reasonable timeout

                // Build API URL: https://detect.roboflow.com/{model-id}?api_key={key}&confidence={threshold}
                var apiUrl = $"{RoboflowApiUrl}/{_modelId}?api_key={_apiKey}&confidence={_settings.ConfidenceThreshold * 100}";

                // Create multipart form content
                using var content = new MultipartFormDataContent();
                var imageContent = new ByteArrayContent(imageBytes);
                imageContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
                content.Add(imageContent, "file", "frame.jpg");

                // Call API
                _logger.LogDebug("Calling Roboflow API (Attempt {Attempt}/{MaxRetries})", attempt + 1, maxRetries);
                var response = await httpClient.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    var apiResponse = JsonSerializer.Deserialize<RoboflowApiResponse>(jsonResponse, 
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    return apiResponse ?? new RoboflowApiResponse();
                }

                // Handle error responses
                var errorContent = await response.Content.ReadAsStringAsync();
                var statusCode = (int)response.StatusCode;

                // Retry on 5xx errors (server errors) or 429 (rate limit)
                if (statusCode >= 500 || statusCode == 429)
                {
                    _logger.LogWarning(
                        "Roboflow API returned {StatusCode} (Attempt {Attempt}/{MaxRetries}). Body: {Error}",
                        response.StatusCode, attempt + 1, maxRetries, errorContent);

                    // If not the last attempt, wait and retry
                    if (attempt < maxRetries - 1)
                    {
                        await Task.Delay(retryDelays[attempt]);
                        continue;
                    }
                }

                // Non-retryable error (4xx client errors except 429)
                _logger.LogError(
                    "Roboflow API returned error: {StatusCode}, Body: {Error}",
                    response.StatusCode, errorContent);
                throw new HttpRequestException($"Roboflow API error: {response.StatusCode}");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning(ex, "Roboflow API request timed out (Attempt {Attempt}/{MaxRetries})", attempt + 1, maxRetries);
                
                if (attempt < maxRetries - 1)
                {
                    await Task.Delay(retryDelays[attempt]);
                    continue;
                }
                
                throw new HttpRequestException("Roboflow API request timed out after all retries", ex);
            }
            catch (HttpRequestException) when (attempt < maxRetries - 1)
            {
                // Network errors - retry
                _logger.LogWarning("Network error calling Roboflow API (Attempt {Attempt}/{MaxRetries})", attempt + 1, maxRetries);
                await Task.Delay(retryDelays[attempt]);
            }
        }

        throw new HttpRequestException("Roboflow API failed after all retry attempts");
    }

    /// <summary>
    /// Parses Roboflow API response and extracts best fire/smoke detection
    /// </summary>
    private DetectionResult? ParseRoboflowResponse(RoboflowApiResponse response, int imageWidth, int imageHeight)
    {
        if (response.Predictions == null || response.Predictions.Count == 0)
        {
            _logger.LogDebug("No predictions returned from Roboflow API");
            return null;
        }

        _logger.LogInformation(
            "Roboflow API returned {Count} predictions: {Classes}",
            response.Predictions.Count,
            string.Join(", ", response.Predictions.Select(p => $"{p.Class}({p.Confidence:P0})"))
        );

        // Find best detection (highest confidence) that contains fire or smoke
        var bestPrediction = response.Predictions
            .Where(p => 
            {
                var className = p.Class?.ToLower() ?? "";
                return className.Contains("fire") || className.Contains("smoke");
            })
            .OrderByDescending(p => p.Confidence)
            .FirstOrDefault();

        if (bestPrediction == null)
        {
            _logger.LogDebug("No fire/smoke predictions found in Roboflow response");
            return null;
        }

        return new DetectionResult
        {
            Confidence = bestPrediction.Confidence,
            ClassName = bestPrediction.Class ?? "unknown",
            BoundingBox = new BoundingBox
            {
                X = bestPrediction.X - bestPrediction.Width / 2,
                Y = bestPrediction.Y - bestPrediction.Height / 2,
                Width = bestPrediction.Width,
                Height = bestPrediction.Height
            }
        };
    }
}

/// <summary>
/// Roboflow API response structure
/// </summary>
public class RoboflowApiResponse
{
    public List<RoboflowPrediction> Predictions { get; set; } = new();
    public RoboflowImageInfo? Image { get; set; }
}

public class RoboflowPrediction
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float Confidence { get; set; }
    public string? Class { get; set; }
    public int? ClassId { get; set; }
}

public class RoboflowImageInfo
{
    public int Width { get; set; }
    public int Height { get; set; }
}
