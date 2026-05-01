namespace FireDetectionWebApp.ViewModels;

/// <summary>
/// Response returned after successful video upload
/// </summary>
public class UploadResponseViewModel
{
    public string JobId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
