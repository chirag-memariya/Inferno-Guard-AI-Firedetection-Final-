# 🚀 Quick Start Guide

## Complete Setup in 5 Minutes

### Step 1: Verify Prerequisites ✅

```bash
# Check .NET 8 is installed
dotnet --version
# Should show: 8.0.x or higher
```

If not installed: Download from https://dotnet.microsoft.com/download/dotnet/8.0

### Step 2: Restore NuGet Packages 📦

```bash
cd d:\HacathonProject
dotnet restore
```

Expected output:
```
Restored d:\HacathonProject\FireDetectionWebApp.csproj (in X sec).
```

### Step 3: Get ONNX Fire Detection Model 🔥

**Quick Option - Use a Test Model:**

Download from Roboflow:
1. Go to: https://universe.roboflow.com/fire-safety-uq6yg/fire-detection-feh9q
2. Click "Download" → "ONNX" format
3. Save as: `d:\HacathonProject\Models\fire_model.onnx`

**Or use a pre-trained YOLOv8:**
```bash
pip install ultralytics
python -c "from ultralytics import YOLO; YOLO('yolov8n.pt').export(format='onnx')"
# Rename yolov8n.onnx to fire_model.onnx and move to Models folder
```

### Step 4: Configure Alert API (Optional) 🔔

Get a free webhook URL:
1. Visit: https://webhook.site
2. Copy your unique URL
3. Edit `appsettings.json`:
```json
"AlertApiUrl": "https://webhook.site/your-unique-id"
```

### Step 5: Run the Application 🎯

```bash
dotnet run
```

Expected output:
```
🔥 Fire Detection Web Application Started
📁 Upload folder: d:\HacathonProject\Uploads
📁 Detection folder: d:\HacathonProject\Detections
📁 Models folder: d:\HacathonProject\Models
✓ ONNX model found at: d:\HacathonProject\Models\fire_model.onnx
✓ YOLO ONNX model loaded successfully
🌐 Dashboard: https://localhost:7001
📚 Swagger UI: https://localhost:7001/swagger
```

### Step 6: Test Detection 🧪

1. **Open Browser:** https://localhost:7001
2. **Upload Test Video:**
   - Use any MP4 video with fire/smoke
   - Or download test video from: https://www.pexels.com/search/videos/fire/
3. **Watch Processing:**
   - Progress bar updates in real-time
   - Detection count increases when fire found
4. **View Results:**
   - See detected frames
   - Check confidence scores
   - Click images to enlarge

### Step 7: Test API with Swagger 📚

1. **Open Swagger:** https://localhost:7001/swagger
2. **Test Upload:**
   - Expand `POST /api/video/upload`
   - Click "Try it out"
   - Upload a video file
   - Note the `jobId` in response
3. **Check Status:**
   - Expand `GET /api/video/status/{jobId}`
   - Enter your `jobId`
   - Click "Execute"
4. **Get Results:**
   - Expand `GET /api/video/results/{jobId}`
   - Enter your `jobId`
   - View all detections

## 🎬 Test Videos

### Where to Get Test Videos

**Free Fire Videos:**
- Pexels: https://www.pexels.com/search/videos/fire/
- Pixabay: https://pixabay.com/videos/search/fire/
- YouTube: Search "fire test video" (download with youtube-dl)

**Recommended Test Videos:**
1. Small campfire (10-30 seconds)
2. Building fire footage
3. Wildfire smoke
4. Indoor fireplace

## 🔧 Troubleshooting

### Model Not Found

**Error:**
```
⚠️  ONNX model not found at: Models/fire_model.onnx
```

**Fix:**
1. Check file exists: `dir Models`
2. Verify filename is exactly: `fire_model.onnx`
3. Check it's an ONNX file (not .pt or .pth)

### Port Already in Use

**Error:**
```
Failed to bind to address https://localhost:7001
```

**Fix:**
Edit `Properties/launchSettings.json` and change port:
```json
"applicationUrl": "https://localhost:7002;http://localhost:5001"
```

### No Detections Found

**Issue:** Video processes but no fire detected

**Possible Causes:**
1. Video doesn't actually contain fire
2. Confidence threshold too high - Lower it in appsettings.json:
   ```json
   "ConfidenceThreshold": 0.50
   ```
3. Frame skip too high - Check more frames:
   ```json
   "CheckEveryNthFrame": 5
   ```

### OpenCV Error

**Error:**
```
DllNotFoundException: Unable to load DLL 'OpenCvSharpExtern'
```

**Fix (Windows):**
Install Visual C++ Redistributable:
https://aka.ms/vs/17/release/vc_redist.x64.exe

**Fix (Linux/Mac):**
Replace package in .csproj:
- Linux: `OpenCvSharp4.runtime.ubuntu`
- Mac: `OpenCvSharp4.runtime.osx`

## 📊 Performance Expectations

### Processing Times (Intel i5, 8GB RAM)

| Video Length | Resolution | Expected Time |
|--------------|------------|---------------|
| 10 seconds   | 720p       | ~5 seconds    |
| 30 seconds   | 1080p      | ~15 seconds   |
| 2 minutes    | 1080p      | ~45 seconds   |

**Tip:** For faster processing, increase `CheckEveryNthFrame` to 20 or 30.

## 🎯 What to Expect

### Successful Detection Output

**Console Log:**
```
info: FireDetectionWebApp.Services.VideoProcessingService[0]
      Starting video processing for job: abc-123-def, File: fire_test.mp4
info: FireDetectionWebApp.Services.YoloOnnxFireDetectionService[0]
      🔥 FIRE DETECTED! Frame: 120, Time: 4.00s, Class: fire, Confidence: 93.50%
info: FireDetectionWebApp.Services.AlertService[0]
      ✓ Alert sent successfully to external API. DetectionId: xyz-789
info: FireDetectionWebApp.Services.VideoProcessingService[0]
      ✓ Video processing completed. Total detections: 5
```

**Dashboard:**
- Progress bar reaches 100%
- Detection count shows number of fires found
- Results table displays:
  - Frame numbers
  - Timestamps
  - Confidence percentages
  - Thumbnail images

**Webhook (if configured):**
```json
{
  "status": "Fire Detected",
  "fileName": "fire_test.mp4",
  "frameNumber": 120,
  "timeSeconds": 4.0,
  "confidence": 0.935,
  "className": "fire",
  "detectionId": "xyz-789"
}
```

## 🚀 Next Steps

### After Basic Testing

1. **Integrate with Your System:**
   - Replace `AlertApiUrl` with your actual API
   - Implement custom alert logic in `AlertService.cs`

2. **Optimize Settings:**
   - Tune `ConfidenceThreshold` based on your accuracy needs
   - Adjust `CheckEveryNthFrame` for performance

3. **Add Features:**
   - User authentication
   - Database persistence
   - Email notifications
   - SMS alerts
   - Dashboard analytics

4. **Deploy:**
   - Publish to IIS, Azure App Service, or Docker
   - Configure production appsettings.json
   - Set up HTTPS certificates
   - Add monitoring and logging

### Prepare for RTSP

See README.md "Future: RTSP Camera Stream Integration" section for:
- Creating RTSP video source service
- Continuous monitoring setup
- Reconnection logic
- Real-time alerting

## 📞 Need Help?

1. **Check README.md** - Comprehensive documentation
2. **Check Models/README.md** - Model setup guide
3. **Check Console Logs** - Detailed error messages
4. **Check Swagger** - API endpoint testing
5. **Review Code Comments** - Inline documentation

## ✅ Verification Checklist

Before considering setup complete:

- [ ] `dotnet --version` shows 8.0.x
- [ ] `dotnet restore` succeeds
- [ ] `fire_model.onnx` exists in Models folder
- [ ] `dotnet run` starts without errors
- [ ] Browser opens to dashboard
- [ ] Swagger UI accessible
- [ ] Video upload works
- [ ] Processing starts (progress bar updates)
- [ ] Fire detection works (if test video has fire)
- [ ] Detection images saved in Detections folder
- [ ] Alert API receives POST (if configured)

## 🎉 Success!

If all checks pass, you have a fully functional fire detection system!

**What You Can Do Now:**
- Upload fire videos and see real-time detection
- Monitor processing via dashboard
- Receive external API alerts
- View detected frame images
- Test API endpoints via Swagger
- Start planning RTSP integration

---

**Ready to detect fires? Start at:** https://localhost:7001
