using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Service for making emergency phone calls using Twilio
/// </summary>
public class TwilioCallService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<TwilioCallService> _logger;
    private readonly string _accountSid;
    private readonly string _authToken;
    private readonly string _fromNumber;
    private readonly string _toNumber;
    private readonly string _emergencyMessage;

    public TwilioCallService(
        IConfiguration configuration,
        ILogger<TwilioCallService> logger)
    {
        _configuration = configuration;
        _logger = logger;

        _accountSid = configuration["TwilioSettings:AccountSid"] ?? string.Empty;
        _authToken = configuration["TwilioSettings:AuthToken"] ?? string.Empty;
        _fromNumber = configuration["TwilioSettings:FromPhoneNumber"] ?? string.Empty;
        _toNumber = configuration["TwilioSettings:ToPhoneNumber"] ?? string.Empty;
        _emergencyMessage = configuration["TwilioSettings:EmergencyMessage"] 
            ?? "Fire emergency detected. Immediate assistance required.";

        if (string.IsNullOrEmpty(_accountSid) || string.IsNullOrEmpty(_authToken))
        {
            _logger.LogWarning("⚠️  Twilio credentials not configured. Emergency calls will not be made.");
        }
        else
        {
            // Initialize Twilio client
            TwilioClient.Init(_accountSid, _authToken);
            _logger.LogInformation("✓ Twilio Call Service initialized. From: {From}, To: {To}", 
                _fromNumber, _toNumber);
        }
    }

    /// <summary>
    /// Make an emergency phone call
    /// </summary>
    public async Task<string?> MakeEmergencyCallAsync()
    {
        if (string.IsNullOrEmpty(_accountSid) || string.IsNullOrEmpty(_authToken))
        {
            _logger.LogWarning("Twilio not configured. Skipping emergency call.");
            return null;
        }

        try
        {
            _logger.LogInformation("📞 Making emergency call to {ToNumber}...", _toNumber);

            // Create TwiML for voice message
            var twiml = $@"
                <Response>
                    <Say voice='alice' language='en-IN'>
                        {_emergencyMessage}
                    </Say>
                    <Pause length='1'/>
                    <Say voice='alice' language='en-IN'>
                        This is an automated emergency notification. Please respond immediately.
                    </Say>
                </Response>";

            var call = await CallResource.CreateAsync(
                twiml: new Twilio.Types.Twiml(twiml),
                to: new PhoneNumber(_toNumber),
                from: new PhoneNumber(_fromNumber)
            );

            _logger.LogInformation("✓ Emergency call initiated successfully! Call SID: {CallSid}, Status: {Status}", 
                call.Sid, call.Status);

            return call.Sid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to make emergency call to {ToNumber}", _toNumber);
            return null;
        }
    }

    /// <summary>
    /// Make emergency call with custom message
    /// </summary>
    public async Task<string?> MakeEmergencyCallAsync(string customMessage)
    {
        if (string.IsNullOrEmpty(_accountSid) || string.IsNullOrEmpty(_authToken))
        {
            _logger.LogWarning("Twilio not configured. Skipping emergency call.");
            return null;
        }

        try
        {
            _logger.LogInformation("📞 Making emergency call to {ToNumber} with custom message...", _toNumber);

            var twiml = $@"
                <Response>
                    <Say voice='alice' language='en-IN'>
                        {customMessage}
                    </Say>
                    <Pause length='1'/>
                    <Say voice='alice' language='en-IN'>
                        This is an automated emergency notification. Please respond immediately.
                    </Say>
                </Response>";

            var call = await CallResource.CreateAsync(
                twiml: new Twilio.Types.Twiml(twiml),
                to: new PhoneNumber(_toNumber),
                from: new PhoneNumber(_fromNumber)
            );

            _logger.LogInformation("✓ Emergency call initiated! Call SID: {CallSid}, Status: {Status}", 
                call.Sid, call.Status);

            return call.Sid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to make emergency call");
            return null;
        }
    }
}
