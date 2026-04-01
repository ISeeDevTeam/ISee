# Detection Modules

Detection scripts are primarily located in `Assets/Scripts` and use the `IDetector` interface.

## Core Interfaces and Base Types

- `IDetector.cs` - initialize, process frame, and dispose contract.
- `HaarCascadeDetectorBase.cs` - shared Haar cascade pipeline, box drawing, label drawing, and popup trigger logic.

## Haar Cascade Detector Implementations

The following classes derive from `HaarCascadeDetectorBase`:

- `CarDetector.cs`
- `CarSpeedDetector.cs`
- `FaceDetector.cs`
- `LicensePlateDetector.cs`
- `PedestrianDetector.cs`
- `TrafficLightDetector.cs`

Each implementation overrides:

- `CascadeFileName`
- `BoxColor`
- optional tuning (`ScaleFactor`, `MinNeighbors`, `MinSize`)
- label style properties

## DNN-Based Detector

`FaceDetectorDNN.cs` implements `IDetector` directly and uses OpenCV DNN with:

- `deploy.prototxt`
- `res10_300x300_ssd_iter_140000_fp16.caffemodel`

It performs confidence threshold filtering, draws labeled boxes, and can trigger popup alerts.

## Experimental or Utility Detection Scripts

- `StopSignDetector.cs` - template matching approach using pyramid + sliding window.
- `Yolov8licenseplatedetector.cs` - commented prototype using Unity AI Inference/Sentis APIs.
- `SpeedDetection.cs` - placeholder class with no detection logic yet.

## Adding a New Detector

1. Create a `MonoBehaviour` implementing `IDetector`.
2. Allocate OpenCV resources in `Initialize`.
3. Run inference in `ProcessFrame` and draw on the provided RGB mat.
4. Release mats/models in `Dispose`.
5. Attach the component under the same GameObject hierarchy as `ARCameraProcessor`.

