# Introduction

This section documents how the runtime systems in `Assets/Scripts` work together.

## Runtime Architecture

The current implementation is centered on these layers:

1. **Camera processing** - [`ArCameraProcessor.cs`](../api/scripts/ArCameraProcessor.md) acquires AR camera CPU frames, converts YUV to RGB, and dispatches frames to detectors.
2. **Detection modules** - classes implementing [`IDetector.cs`](../api/scripts/IDetector.md) perform OpenCV analysis and draw overlays directly on the RGB frame.
3. **Alert UI** - [`PopupController.cs`](../api/scripts/PopupController.md) shows timed warnings when detectors report first-time presence events.
4. **AR utilities** - [`PlaneDetection.cs`](../api/scripts/PlaneDetection.md) and [`PlaneDetectionLogger.cs`](../api/scripts/PlaneDetectionLogger.md) track and log AR plane updates.
5. **Cloud integration** - [`S3Uploader.cs`](../api/scripts/S3Uploader.md) uploads screenshots using Cognito temporary credentials.

## Script Groups in `Assets/Scripts`

### Camera and Detection Framework

- [`ArCameraProcessor.cs`](../api/scripts/ArCameraProcessor.md)
- [`IDetector.cs`](../api/scripts/IDetector.md)
- [`HaarCascadeDetectorBase.cs`](../api/scripts/HaarCascadeDetectorBase.md)

### Haar Cascade Detectors

- [`CarDetector.cs`](../api/scripts/CarDetector.md)
- [`CarSpeedDetector.cs`](../api/scripts/CarSpeedDetector.md)
- [`FaceDetector.cs`](../api/scripts/FaceDetector.md)
- [`LicensePlateDetector.cs`](../api/scripts/LicensePlateDetector.md)
- [`PedestrianDetector.cs`](../api/scripts/PedestrianDetector.md)
- [`TrafficLightDetector.cs`](../api/scripts/TrafficLightDetector.md)

### Other Detection Experiments

- [`FaceDetectorDNN.cs`](../api/scripts/FaceDetectorDNN.md) (SSD face detection)
- [`StopSignDetector.cs`](../api/scripts/StopSignDetector.md) (template matching utility)
- [`Yolov8licenseplatedetector.cs`](../api/scripts/Yolov8licenseplatedetector.md) (commented prototype)
- [`SpeedDetection.cs`](../api/scripts/SpeedDetection.md) (placeholder)

### UX and Integration

- [`PopupController.cs`](../api/scripts/PopupController.md)
- [`S3Uploader.cs`](../api/scripts/S3Uploader.md)
- [`S3Integration.cs`](../api/scripts/S3Integration.md)

### AR Plane Utilities

- [`PlaneDetection.cs`](../api/scripts/PlaneDetection.md)
- [`PlaneDetectionLogger.cs`](../api/scripts/PlaneDetectionLogger.md)

## DocFX Notes

The documentation source is under `DocFX/docs`, and the navigation is defined in `DocFX/docs/toc.yml`.

For a complete per-script index with status labels and targeted links, see [Script Reference Table](script-reference.md).
