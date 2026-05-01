# 🌐 Using Roboflow API (No Local Model Required!)

## ✅ Perfect Solution - No Model Download Needed!

Since you can't download the ONNX model, I've created a **Roboflow API integration** that uses cloud-based fire detection. Your API key is already configured!

## 🚀 How to Use

### Your Configuration is Already Set!

Your `appsettings.json` is configured with:
```json
"RoboflowSettings": {
  "ApiKey": "X9OqnWtDVjZ4LFJUVedq",
  "ModelId": "fire-5ocge/2",
  "UseRoboflowApi": true
}
```

### Run the Application

```bash
dotnet restore
dotnet run
```

That's it! The application will now use Roboflow's hosted API for fire detection instead of a local model.

## 🔄 How It Works

**Previous (Local ONNX):**
```
Video Frame → Local ONNX Model → Detection
```

**Now (Roboflow API):**
```
Video Frame → Convert to JPEG → POST to Roboflow API → Get Detection → Return Result
```

## ✨ Benefits

✅ **No model download needed**  
✅ **No local storage required**  
✅ **Always uses latest model**  
✅ **Same application flow**  
✅ **Real fire detection (not mock!)**  
✅ **Cloud-hosted inference**  

## 📊 What Changed

### New Service Created
- `RoboflowApiFireDetectionService.cs` - Calls Roboflow API instead of local ONNX
- Implements same `IFireDetectionService` interface
- Rest of application works identically

### Configuration Added
- `RoboflowSettings:ApiKey` - Your API key (already set)
- `RoboflowSettings:ModelId` - Fire detection model ID
- `RoboflowSettings:UseRoboflowApi` - Switch between local/API (set to `true`)

### Smart Switching
Program.cs now automatically chooses:
- If `UseRoboflowApi = true` → Uses Roboflow API (cloud)
- If `UseRoboflowApi = false` → Uses local ONNX model

## 🎯 Testing

### 1. Start Application
```bash
dotnet run
```

Look for:
```
✓ Roboflow API Fire Detection Service initialized
🌐 Using Roboflow API for fire detection (cloud-based inference)
🌐 Dashboard: https://localhost:7001
```

### 2. Upload Test Video
1. Open: https://localhost:7001
2. Upload a fire video
3. Watch processing - detection happens via API!

### 3. Check Results
- Dashboard shows detected fires
- Images saved to `Detections/` folder
- External API receives alerts
- Same experience as local model!

## 💰 API Limits

Roboflow free tier includes:
- **1,000 API calls/month**
- Good for testing and demos
- Upgrade for production use

**Frame optimization:**
Your app checks every 10th frame, so:
- 30-second video @ 30fps = 900 frames
- Only checks 90 frames (every 10th)
- = 90 API calls per video

## 🔧 Switching Between Local and API

### To Use Roboflow API (Current):
```json
"RoboflowSettings": {
  "UseRoboflowApi": true
}
```

### To Use Local ONNX Model (If you get one):
```json
"RoboflowSettings": {
  "UseRoboflowApi": false
}
```
And place `fire_model.onnx` in `Models/` folder.

## 🌐 Get Your Own API Key (Optional)

Your API key is already set, but if you want your own:

1. **Sign up:** https://app.roboflow.com/
2. **Get API Key:** Settings → Roboflow API → Copy key
3. **Update appsettings.json:**
```json
"ApiKey": "YOUR_NEW_API_KEY"
```

## 🎯 Choose Your Model

From Roboflow Universe, you can use different models:

### Current (fire-5ocge/2)
- Good general fire detection

### Alternative Models:
```json
"ModelId": "fire-detection-feh9q/1"   // Different fire model
"ModelId": "wildfire-smoke/4"          // Wildfire focused
```

Visit https://universe.roboflow.com/ to browse models.

## 📝 API Response Format

Roboflow returns:
```json
{
  "predictions": [
    {
      "x": 320,
      "y": 240,
      "width": 100,
      "height": 150,
      "confidence": 0.93,
      "class": "fire"
    }
  ]
}
```

The service automatically:
1. Parses this response
2. Converts to `DetectionResult`
3. Returns to your processing pipeline
4. Everything else works the same!

## ✅ What You Get

Same features as local model:
- ✅ Real fire detection
- ✅ Frame image saving
- ✅ External API alerts
- ✅ Dashboard display
- ✅ Progress tracking
- ✅ Confidence scores
- ✅ Bounding boxes

**Bonus:** No model management headaches!

## 🚀 Ready to Test!

```bash
# Install dependencies
dotnet restore

# Run application
dotnet run

# Open browser
https://localhost:7001

# Upload fire video
# Watch real API-based detection!
```

## 🔥 Summary

**Problem:** Can't download ONNX model  
**Solution:** Use Roboflow API instead  
**Result:** Same functionality, zero model management!  

Your application now uses **real cloud-based fire detection** via Roboflow's API. No local model needed!

---

**Everything is configured and ready to run!** 🎉
