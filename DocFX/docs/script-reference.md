# Script Reference Table

_Last reviewed: 2026-04-02_

This page lists every C# script in `Assets/Scripts`, along with current status and links to the most relevant documentation section.

## Status Legend

- **active**: script contains working runtime logic used in the current architecture.
- **experimental**: prototype or alternative implementation with limited integration.
- **placeholder**: stub/scaffold with little or no active runtime behavior.

## Scripts

| Script | Status | Relevant Docs |
|---|---|---|
| `ArCameraProcessor.cs` | active | [AR Camera Pipeline - Responsibilities](camera-pipeline.md#responsibilities) |
| `IDetector.cs` | active | [AR Camera Pipeline - Lifecycle Contract](camera-pipeline.md#lifecycle-contract) |
| `HaarCascadeDetectorBase.cs` | active | [Detection Modules - Core Interfaces and Base Types](detectors.md#core-interfaces-and-base-types) |
| `CarDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `CarSpeedDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `FaceDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `LicensePlateDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `PedestrianDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `TrafficLightDetector.cs` | active | [Detection Modules - Haar Cascade Detector Implementations](detectors.md#haar-cascade-detector-implementations) |
| `FaceDetectorDNN.cs` | active | [Detection Modules - DNN-Based Detector](detectors.md#dnn-based-detector) |
| `StopSignDetector.cs` | experimental | [Detection Modules - Experimental or Utility Detection Scripts](detectors.md#experimental-or-utility-detection-scripts) |
| `Yolov8licenseplatedetector.cs` | experimental | [Detection Modules - Experimental or Utility Detection Scripts](detectors.md#experimental-or-utility-detection-scripts) |
| `SpeedDetection.cs` | placeholder | [Detection Modules - Experimental or Utility Detection Scripts](detectors.md#experimental-or-utility-detection-scripts) |
| `PlaneDetection.cs` | active | [Plane Detection - PlaneDetection Script](plane-detection.md#planedetection-script) |
| `PlaneDetectionLogger.cs` | active | [Plane Detection - PlaneDetectionLogger Script](plane-detection.md#planedetectionlogger-script) |
| `PopupController.cs` | active | [Popup System - Purpose](popup-system.md#purpose) |
| `S3Uploader.cs` | active | [S3 Upload and Storage - S3Uploader](s3-storage.md#s3uploader) |
| `S3Integration.cs` | placeholder | [S3 Upload and Storage - S3Integration](s3-storage.md#s3integration) |

## Related Pages

- [Introduction](introduction.md)
- [Getting Started](getting-started.md)
- [API Reference](../api/index.md)
