# Introduction

This section documents how the runtime systems in `Assets/Scripts` work together.

## Runtime Architecture

The current implementation is centered on these layers:

1. **Camera processing** - `ArCameraProcessor.cs` acquires AR camera CPU frames, converts YUV to RGB, and dispatches frames to detectors.
2. **Detection modules** - classes implementing `IDetector` perform OpenCV analysis and draw overlays directly on the RGB frame.
3. **Alert UI** - `PopupController.cs` shows timed warnings when detectors report first-time presence events.
4. **AR utilities** - `PlaneDetection.cs` and `PlaneDetectionLogger.cs` track and log AR plane updates.
5. **Cloud integration** - `S3Uploader.cs` uploads screenshots using Cognito temporary credentials.

## Script Groups in `Assets/Scripts`

### Camera and Detection Framework

- `ArCameraProcessor.cs`
- `IDetector.cs`
- `HaarCascadeDetectorBase.cs`

### Haar Cascade Detectors

- `CarDetector.cs`
- `CarSpeedDetector.cs`
- `FaceDetector.cs`
- `LicensePlateDetector.cs`
- `PedestrianDetector.cs`
- `TrafficLightDetector.cs`

### Other Detection Experiments

- `FaceDetectorDNN.cs` (SSD face detection)
- `StopSignDetector.cs` (template matching utility)
- `Yolov8licenseplatedetector.cs` (commented prototype)
- `SpeedDetection.cs` (placeholder)

### UX and Integration

- `PopupController.cs`
- `S3Uploader.cs`
- `S3Integration.cs`

### AR Plane Utilities

- `PlaneDetection.cs`
- `PlaneDetectionLogger.cs`

## DocFX Notes

The documentation source is under `DocFX/docs`, and the navigation is defined in `DocFX/docs/toc.yml`.

For a complete per-script index with status labels and targeted links, see [Script Reference Table](script-reference.md).
