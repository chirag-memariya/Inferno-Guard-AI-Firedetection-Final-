# ONNX Fire Detection Model

## 📍 Place Your Model Here

Place your `fire_model.onnx` file in this folder.

**Expected location:**
```
d:\HacathonProject\Models\fire_model.onnx
```

## 📋 Model Requirements

### Input Specifications

- **Format:** ONNX (.onnx)
- **Input Name:** Usually `images` or `input`
- **Input Shape:** `[1, 3, 640, 640]`
  - Batch size: 1
  - Channels: 3 (RGB)
  - Height: 640 pixels
  - Width: 640 pixels
- **Input Type:** `float32`
- **Value Range:** [0.0, 1.0] (normalized)

### Output Specifications

#### YOLOv5/v8 Format
- **Output Shape:** `[1, N, 5+C]` or `[1, 25200, 85]`
  - N = number of anchor boxes
  - 5 = [x_center, y_center, width, height, objectness]
  - C = number of classes (2 for fire/smoke)

#### Expected Classes
- Class 0: `fire`
- Class 1: `smoke`

### Preprocessing (Already Implemented)

The application automatically applies:
1. Resize to 640x640
2. BGR → RGB conversion
3. Normalization: pixel_value / 255.0
4. CHW format (Channels, Height, Width)
5. Tensor creation: [1, 3, 640, 640]

## 🔥 Where to Get a Fire Detection Model

### Option 1: Roboflow Universe (Easiest)

1. Visit: https://universe.roboflow.com/
2. Search: "fire detection" or "smoke detection"
3. Popular datasets:
   - Fire Detection Computer Vision Project
   - Fire and Smoke Detection
   - Wildfire Smoke Detection
4. Select a YOLOv8 or YOLOv5 model
5. Click "Export" → "ONNX" → Download
6. Rename to `fire_model.onnx`
7. Place in this folder

**Recommended:**
- https://universe.roboflow.com/fire-safety-uq6yg/fire-detection-feh9q
- https://universe.roboflow.com/dlprojects/fire-and-smoke-detection

### Option 2: Ultralytics YOLOv8 Export

If you have a trained PyTorch model:

```bash
pip install ultralytics
```

```python
from ultralytics import YOLO

# Load your trained fire detection model
model = YOLO('path/to/fire_detection.pt')

# Export to ONNX format
model.export(
    format='onnx',
    imgsz=640,
    dynamic=False,
    simplify=True
)

# This creates fire_detection.onnx
```

### Option 3: Convert PyTorch to ONNX

```python
import torch
import torch.onnx

# Load your PyTorch model
model = YourFireDetectionModel()
model.load_state_dict(torch.load('fire_model.pth'))
model.eval()

# Create dummy input
dummy_input = torch.randn(1, 3, 640, 640)

# Export
torch.onnx.export(
    model,
    dummy_input,
    "fire_model.onnx",
    export_params=True,
    opset_version=11,
    input_names=['images'],
    output_names=['output'],
    dynamic_axes={
        'images': {0: 'batch_size'},
        'output': {0: 'batch_size'}
    }
)
```

### Option 4: Use Pre-trained YOLO Model

Download a general YOLO model and fine-tune:

```bash
# Download YOLOv8n (nano) model
wget https://github.com/ultralytics/assets/releases/download/v0.0.0/yolov8n.pt

# Fine-tune on fire dataset
yolo train data=fire_data.yaml model=yolov8n.pt epochs=100

# Export to ONNX
yolo export model=runs/detect/train/weights/best.pt format=onnx
```

## 🧪 Testing Your Model

### Verify Model Input/Output

Use Netron to visualize your ONNX model:
1. Install: https://netron.app/
2. Open your `fire_model.onnx`
3. Verify input shape: [1, 3, 640, 640]
4. Check output format matches YOLO

### Test Detection

```python
import onnxruntime as ort
import numpy as np

session = ort.InferenceSession("fire_model.onnx")

# Get input/output names
input_name = session.get_inputs()[0].name
output_name = session.get_outputs()[0].name

print(f"Input: {input_name}, Shape: {session.get_inputs()[0].shape}")
print(f"Output: {output_name}, Shape: {session.get_outputs()[0].shape}")

# Test inference
dummy_input = np.random.randn(1, 3, 640, 640).astype(np.float32)
output = session.run([output_name], {input_name: dummy_input})

print(f"Output shape: {output[0].shape}")
```

## 📊 Model Performance Guidelines

### Accuracy vs Speed

| Model Size | Inference Time | Accuracy | Use Case |
|------------|----------------|----------|----------|
| YOLOv8n | ~10ms | Good | Real-time monitoring |
| YOLOv8s | ~20ms | Better | Balanced |
| YOLOv8m | ~40ms | Best | High accuracy |
| YOLOv8l | ~80ms | Excellent | Offline analysis |

### Recommended Settings

**For Real-time RTSP:**
- Model: YOLOv8n or YOLOv8s
- CheckEveryNthFrame: 15-30
- ConfidenceThreshold: 0.75

**For Uploaded Videos:**
- Model: YOLOv8m or YOLOv8l
- CheckEveryNthFrame: 5-10
- ConfidenceThreshold: 0.70

## ⚠️ Common Issues

### Issue: Model Not Loading

**Error:** "Failed to load ONNX model"

**Solutions:**
1. Verify file is actually `.onnx` (not `.pt` or `.pth`)
2. Check file size (should be >1MB for YOLO models)
3. Ensure file is not corrupted (re-download)
4. Try opening in Netron to validate format

### Issue: Wrong Input Shape

**Error:** "Input shape mismatch"

**Solution:**
Update `appsettings.json` to match your model:

```json
"DetectionSettings": {
  "InputImageWidth": 416,  // If your model uses 416x416
  "InputImageHeight": 416
}
```

### Issue: No Detections

**Possible Causes:**
1. Model trained on different dataset (not fire/smoke)
2. Class indices don't match (fire should be 0 or 1)
3. Confidence threshold too high

**Solution:**
Edit `Services/YoloOnnxFireDetectionService.cs` to match your class names:

```csharp
private readonly string[] _classNames = { "fire", "smoke", "flame" };
```

## 🎓 Training Your Own Model

### Quick Training with Ultralytics

1. **Collect Dataset:**
   - 500-1000 images with fire/smoke
   - Annotate using Roboflow, CVAT, or LabelImg

2. **Create `fire_data.yaml`:**
```yaml
path: ../datasets/fire
train: images/train
val: images/val

nc: 2
names: ['fire', 'smoke']
```

3. **Train:**
```bash
yolo train data=fire_data.yaml model=yolov8n.pt epochs=100 imgsz=640
```

4. **Export:**
```bash
yolo export model=runs/detect/train/weights/best.pt format=onnx
```

5. **Copy to Models folder**

## 📚 Additional Resources

- [Ultralytics Docs](https://docs.ultralytics.com/)
- [ONNX Model Zoo](https://github.com/onnx/models)
- [Roboflow Training Guide](https://blog.roboflow.com/how-to-train-yolov8/)
- [Fire Detection Datasets](https://public.roboflow.com/object-detection/fire-and-smoke)

---

**Need Help?** Check the main README.md troubleshooting section.
