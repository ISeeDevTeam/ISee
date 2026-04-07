# AR Camera Pipeline

This pipeline is implemented by [`Assets/Scripts/ArCameraProcessor.cs`](../api/scripts/ArCameraProcessor.md).

## Responsibilities

- Subscribes to `ARCameraManager.frameReceived` in `OnEnable`.
- Acquires latest `XRCpuImage` per frame.
- Converts YUV planes to RGB using OpenCV (`Imgproc.COLOR_YUV2RGB_I420`).
- Flips the frame vertically to correct orientation.
- Runs detector modules on an interval (`m_DetectionFPS`).
- Pushes the processed frame to a `Texture2D` bound to `RawImage`.

## Detector Discovery

`ARCameraProcessor` discovers active detector components with:

- `GetComponentsInChildren<IDetector>(includeInactive: true)`
- filtering for enabled `Behaviour`

This allows adding detectors without changing processor code, as long as they implement `IDetector`.

## Lifecycle Contract

The processor calls detectors in this order:

1. `Initialize(width, height)` once after first frame dimensions are known.
2. `ProcessFrame(Mat rgbMat)` on each detection tick.
3. `Dispose()` when the processor is disabled.

That contract is defined in [`Assets/Scripts/IDetector.cs`](../api/scripts/IDetector.md).

## Performance Control

`m_DetectionFPS` controls detector cadence independently from camera frame rate.

- Lower values reduce compute load.
- Higher values improve responsiveness but can increase CPU usage.

## Troubleshooting

- No preview image: verify `m_OutputImage` assignment.
- No detections: verify detector component is enabled and attached under the same hierarchy.
- Camera callback not firing: verify `m_CameraManager` assignment and AR session state.
