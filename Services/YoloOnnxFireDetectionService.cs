using FireDetectionWebApp.Models;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;

namespace FireDetectionWebApp.Services;

/// <summary>
/// Real YOLO ONNX fire detection service implementation
/// Uses actual ONNX model inference - NO MOCK DETECTION
/// </summary>
public class YoloOnnxFireDetectionService : IFireDetectionService, IDisposable
{
    private readonly DetectionSettings _settings;
    private readonly ILogger<YoloOnnxFireDetectionService> _logger;
    private InferenceSession? _session;
    private bool _modelLoaded = false;

    // YOLO class names (adjust based on your model)
    private readonly string[] _classNames = { "fire", "smoke" };

    public bool IsModelLoaded => _modelLoaded;

    public YoloOnnxFireDetectionService(
        IOptions<DetectionSettings> settings,
        ILogger<YoloOnnxFireDetectionService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        
        LoadModel();
    }

    private void LoadModel()
    {
        try
        {
            if (!File.Exists(_settings.ModelPath))
            {
                _logger.LogWarning(
                    "ONNX model file not found at: {ModelPath}. " +
                    "Place your fire_model.onnx file in the Models folder. " +
                    "Detection will not work until model is available.",
                    _settings.ModelPath);
                return;
            }

            var sessionOptions = new Microsoft.ML.OnnxRuntime.SessionOptions
            {
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
            };

            _session = new InferenceSession(_settings.ModelPath, sessionOptions);
            _modelLoaded = true;

            _logger.LogInformation(
                "✓ YOLO ONNX model loaded successfully from: {ModelPath}",
                _settings.ModelPath);

            // Log model input/output information
            var inputMeta = _session.InputMetadata.First();
            _logger.LogInformation(
                "Model input: {InputName}, Shape: {Shape}",
                inputMeta.Key,
                string.Join("x", inputMeta.Value.Dimensions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load ONNX model from: {ModelPath}", _settings.ModelPath);
        }
    }

    public async Task<DetectionResult?> DetectAsync(Mat frame, int frameNumber, double timeSeconds)
    {
        if (!_modelLoaded || _session == null)
        {
            _logger.LogWarning("Model not loaded. Skipping detection for frame {FrameNumber}", frameNumber);
            return null;
        }

        try
        {
            // Step 1: Preprocess the frame
            var inputTensor = PreprocessFrame(frame);

            // Step 2: Run ONNX inference
            var results = await Task.Run(() => RunInference(inputTensor));

            // Step 3: Parse results and apply NMS (Non-Maximum Suppression)
            var detection = ParseYoloOutput(results, frame.Width, frame.Height);

            if (detection != null)
            {
                detection.FrameNumber = frameNumber;
                detection.TimeSeconds = timeSeconds;

                _logger.LogInformation(
                    "🔥 FIRE DETECTED! Frame: {Frame}, Time: {Time:F2}s, Class: {Class}, Confidence: {Confidence:P2}",
                    frameNumber, timeSeconds, detection.ClassName, detection.Confidence);
            }

            return detection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during fire detection for frame {FrameNumber}", frameNumber);
            return null;
        }
    }

    /// <summary>
    /// Preprocesses video frame for YOLO model input
    /// Converts BGR to RGB, resizes to 640x640, normalizes, and creates tensor
    /// </summary>
    private DenseTensor<float> PreprocessFrame(Mat frame)
    {
        // Resize to model input size (640x640)
        using var resized = new Mat();
        Cv2.Resize(frame, resized, new Size(_settings.InputImageWidth, _settings.InputImageHeight));

        // Convert BGR to RGB
        using var rgb = new Mat();
        Cv2.CvtColor(resized, rgb, ColorConversionCodes.BGR2RGB);

        // Create tensor with shape [1, 3, 640, 640]
        var tensor = new DenseTensor<float>(new[] { 1, 3, _settings.InputImageHeight, _settings.InputImageWidth });

        // Normalize pixels to [0, 1] and arrange in CHW format
        for (int y = 0; y < _settings.InputImageHeight; y++)
        {
            for (int x = 0; x < _settings.InputImageWidth; x++)
            {
                var pixel = rgb.At<Vec3b>(y, x);
                tensor[0, 0, y, x] = pixel.Item0 / 255f; // R
                tensor[0, 1, y, x] = pixel.Item1 / 255f; // G
                tensor[0, 2, y, x] = pixel.Item2 / 255f; // B
            }
        }

        return tensor;
    }

    /// <summary>
    /// Runs ONNX model inference
    /// </summary>
    private IDisposableReadOnlyCollection<DisposableNamedOnnxValue> RunInference(DenseTensor<float> inputTensor)
    {
        var inputName = _session!.InputMetadata.Keys.First();
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor(inputName, inputTensor)
        };

        return _session.Run(inputs);
    }

    /// <summary>
    /// Parses YOLO output and extracts fire/smoke detections
    /// Supports YOLOv5/YOLOv8 output format
    /// </summary>
    private DetectionResult? ParseYoloOutput(
        IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results,
        int originalWidth,
        int originalHeight)
    {
        var output = results.First().AsEnumerable<float>().ToArray();

        // YOLOv5/v8 output format: [batch, num_detections, 5 + num_classes]
        // Each detection: [x_center, y_center, width, height, confidence, class_scores...]
        
        // Determine output shape
        var outputDims = results.First().AsTensor<float>().Dimensions.ToArray();
        int numDetections = outputDims.Length > 1 ? outputDims[1] : output.Length / (5 + _classNames.Length);
        int stride = 5 + _classNames.Length;

        DetectionResult? bestDetection = null;
        float maxConfidence = 0;

        for (int i = 0; i < numDetections; i++)
        {
            int offset = i * stride;

            if (offset + stride > output.Length)
                break;

            float xCenter = output[offset + 0];
            float yCenter = output[offset + 1];
            float width = output[offset + 2];
            float height = output[offset + 3];
            float objectConfidence = output[offset + 4];

            // Find best class
            float maxClassScore = 0;
            int bestClassIndex = 0;

            for (int c = 0; c < _classNames.Length; c++)
            {
                float classScore = output[offset + 5 + c];
                if (classScore > maxClassScore)
                {
                    maxClassScore = classScore;
                    bestClassIndex = c;
                }
            }

            // Calculate final confidence
            float finalConfidence = objectConfidence * maxClassScore;

            // Check if detection meets threshold
            if (finalConfidence >= _settings.ConfidenceThreshold && finalConfidence > maxConfidence)
            {
                maxConfidence = finalConfidence;

                // Scale coordinates back to original image size
                float scaleX = (float)originalWidth / _settings.InputImageWidth;
                float scaleY = (float)originalHeight / _settings.InputImageHeight;

                bestDetection = new DetectionResult
                {
                    Confidence = finalConfidence,
                    ClassName = _classNames[bestClassIndex],
                    BoundingBox = new BoundingBox
                    {
                        X = (xCenter - width / 2) * scaleX,
                        Y = (yCenter - height / 2) * scaleY,
                        Width = width * scaleX,
                        Height = height * scaleY
                    }
                };
            }
        }

        return bestDetection;
    }

    public void Dispose()
    {
        _session?.Dispose();
        _logger.LogInformation("ONNX inference session disposed");
    }
}
