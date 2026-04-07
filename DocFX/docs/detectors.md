# Detection Modules

Detection scripts are primarily located in `Assets/Scripts` and use the [`IDetector`](../api/scripts/IDetector.md) interface.

## Core Interfaces and Base Types

- [`IDetector.cs`](../api/scripts/IDetector.md) - initialize, process frame, and dispose contract.
- [`HaarCascadeDetectorBase.cs`](../api/scripts/HaarCascadeDetectorBase.md) - shared Haar cascade pipeline, box drawing, label drawing, and popup trigger logic.

## Haar Cascade Detector Implementations

The following classes derive from `HaarCascadeDetectorBase`:

- [`CarDetector.cs`](../api/scripts/CarDetector.md)
- [`CarSpeedDetector.cs`](../api/scripts/CarSpeedDetector.md)
- [`FaceDetector.cs`](../api/scripts/FaceDetector.md)
- [`LicensePlateDetector.cs`](../api/scripts/LicensePlateDetector.md)
- [`PedestrianDetector.cs`](../api/scripts/PedestrianDetector.md)
- [`TrafficLightDetector.cs`](../api/scripts/TrafficLightDetector.md)

Each implementation overrides:

- `CascadeFileName`
- `BoxColor`
- optional tuning (`ScaleFactor`, `MinNeighbors`, `MinSize`)
- label style properties

## DNN-Based Detector

[`FaceDetectorDNN.cs`](../api/scripts/FaceDetectorDNN.md) implements `IDetector` directly and uses OpenCV DNN with:

- `deploy.prototxt`
- `res10_300x300_ssd_iter_140000_fp16.caffemodel`

It performs confidence threshold filtering, draws labeled boxes, and can trigger popup alerts.

## Experimental or Utility Detection Scripts

- [`StopSignDetector.cs`](../api/scripts/StopSignDetector.md) - template matching approach using pyramid + sliding window.
- [`Yolov8licenseplatedetector.cs`](../api/scripts/Yolov8licenseplatedetector.md) - commented prototype using Unity AI Inference/Sentis APIs.
- [`SpeedDetection.cs`](../api/scripts/SpeedDetection.md) - placeholder class with no detection logic yet.

## Adding a New Detector

1. Create a `MonoBehaviour` implementing `IDetector`.
2. Allocate OpenCV resources in `Initialize`.
3. Run inference in `ProcessFrame` and draw on the provided RGB mat.
4. Release mats/models in `Dispose`.
5. Attach the component under the same GameObject hierarchy as `ARCameraProcessor`.
