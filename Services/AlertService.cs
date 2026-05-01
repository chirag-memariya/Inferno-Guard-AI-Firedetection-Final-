using FireDetectionWebApp.Models;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Service for sending fire detection alerts to external API and making Twilio calls
/// </summary>
public class AlertService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly DetectionSettings _settings;
    private readonly TwilioCallService _twilioCallService;
    private readonly ILogger<AlertService> _logger;

    public AlertService(
        IHttpClientFactory httpClientFactory,
        IOptions<DetectionSettings> settings,
        TwilioCallService twilioCallService,
        ILogger<AlertService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _twilioCallService = twilioCallService;
        _logger = logger;
    }

    /// <summary>
    /// Sends fire detection alert to configured external API and makes Twilio call
    /// </summary>
    public async Task SendAlertAsync(DetectionResult detection, string videoFileName)
    {


        // // Make Twilio emergency call FIRST
        // _ = Task.Run(async () =>
        // {
        //     try
        //     {
        //         var callSid = await _twilioCallService.MakeEmergencyCallAsync();
        //         if (!string.IsNullOrEmpty(callSid))
        //         {
        //             _logger.LogInformation("📞 Twilio emergency call initiated: {CallSid}", callSid);
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Failed to make Twilio emergency call");
        //     }
        // });

        // Continue with external API alert
        if (string.IsNullOrWhiteSpace(_settings.AlertApiUrl))
        {
            _logger.LogWarning("Alert API URL not configured. Skipping alert notification.");
            return;
        }

        var payload = new
        {
            status = "Fire Detected",
            fileName = videoFileName,
            frameNumber = detection.FrameNumber,
            timeSeconds = detection.TimeSeconds,
            confidence = detection.Confidence,
            className = detection.ClassName,
            detectionId = detection.Id,
            detectedAt = detection.DetectedAt,
            boundingBox = detection.BoundingBox
        };

        int maxRetries = 3;
        int retryCount = 0;

        while (retryCount < maxRetries)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                
                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                _logger.LogInformation(
                    "Sending alert to external API: {Url} (Attempt {Attempt}/{MaxRetries})",
                    _settings.AlertApiUrl, retryCount + 1, maxRetries);

                // Try request without auth first to get digest challenge
                var response = await httpClient.PostAsync(_settings.AlertApiUrl, jsonContent);

                // If 401, handle Digest authentication
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && 
                    !string.IsNullOrEmpty(_settings.AlertApiUsername))
                {
                    var wwwAuthenticate = response.Headers.WwwAuthenticate.FirstOrDefault();
                    if (wwwAuthenticate?.Scheme == "Digest")
                    {
                        _logger.LogDebug("Received Digest authentication challenge");
                        
                        // Create new request with Digest auth
                        var digestHeader = CreateDigestAuthHeader(
                            _settings.AlertApiUsername,
                            _settings.AlertApiPassword,
                            wwwAuthenticate.Parameter ?? "",
                            "POST",
                            new Uri(_settings.AlertApiUrl).PathAndQuery);

                        httpClient.DefaultRequestHeaders.Authorization = 
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Digest", digestHeader);

                        // Retry with Digest auth
                        jsonContent = new StringContent(
                            JsonSerializer.Serialize(payload),
                            Encoding.UTF8,
                            "application/json");
                        
                        response = await httpClient.PostAsync(_settings.AlertApiUrl, jsonContent);
                    }
                }

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "✓ Alert sent successfully to external API. DetectionId: {DetectionId}, Status: {StatusCode}",
                        detection.Id, response.StatusCode);
                    return;
                }
                else
                {
                    _logger.LogWarning(
                        "Alert API returned non-success status: {StatusCode}, Response: {Response}",
                        response.StatusCode, await response.Content.ReadAsStringAsync());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Failed to send alert to external API (Attempt {Attempt}/{MaxRetries})",
                    retryCount + 1, maxRetries);
            }

            retryCount++;

            if (retryCount < maxRetries)
            {
                // Exponential backoff: 1s, 2s, 4s
                int delaySeconds = (int)Math.Pow(2, retryCount - 1);
                _logger.LogInformation("Retrying in {Delay} seconds...", delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }

        _logger.LogError(
            "Failed to send alert after {MaxRetries} attempts. DetectionId: {DetectionId}",
            maxRetries, detection.Id);
    }

    /// <summary>
    /// Creates Digest authentication header
    /// </summary>
    private string CreateDigestAuthHeader(string username, string password, string wwwAuthHeader, 
        string method, string uri)
    {
        // Parse WWW-Authenticate header
        var realm = ExtractValue(wwwAuthHeader, "realm");
        var nonce = ExtractValue(wwwAuthHeader, "nonce");
        var qop = ExtractValue(wwwAuthHeader, "qop");
        var opaque = ExtractValue(wwwAuthHeader, "opaque");
        var algorithm = ExtractValue(wwwAuthHeader, "algorithm") ?? "MD5";

        // Generate cnonce and nc
        var cnonce = Guid.NewGuid().ToString("N").Substring(0, 8);
        var nc = "00000001";

        // Calculate hashes
        string ha1, ha2, response;

        if (algorithm.Contains("SHA-256", StringComparison.OrdinalIgnoreCase))
        {
            ha1 = ComputeSHA256Hash($"{username}:{realm}:{password}");
            ha2 = ComputeSHA256Hash($"{method}:{uri}");
            response = ComputeSHA256Hash($"{ha1}:{nonce}:{nc}:{cnonce}:{qop}:{ha2}");
        }
        else
        {
            ha1 = ComputeMD5Hash($"{username}:{realm}:{password}");
            ha2 = ComputeMD5Hash($"{method}:{uri}");
            response = ComputeMD5Hash($"{ha1}:{nonce}:{nc}:{cnonce}:{qop}:{ha2}");
        }

        // Build auth header
        var authHeader = $"username=\"{username}\", realm=\"{realm}\", nonce=\"{nonce}\", " +
               $"uri=\"{uri}\", algorithm={algorithm}, qop={qop}, nc={nc}, " +
               $"cnonce=\"{cnonce}\", response=\"{response}\"";
        
        // Add opaque if present
        if (!string.IsNullOrEmpty(opaque))
        {
            authHeader += $", opaque=\"{opaque}\"";
        }

        return authHeader;
    }

    private string ExtractValue(string header, string key)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            header, 
            $@"{key}=""?([^"",]+)""?", 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string ComputeMD5Hash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = MD5.HashData(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    private string ComputeSHA256Hash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }
}
