# Getting Started

This page provides a minimal setup flow for testing the scripts in `Assets/Scripts`.

## Prerequisites

- Unity project opens successfully with AR Foundation packages installed.
- OpenCV for Unity assets and required model/cascade files are present in `StreamingAssets`.
- `Packages/manifest.json` lists required Unity packages; Unity installs missing packages automatically when the project is opened.
- A Canvas exists in the scene for `PopupController.cs` output.

## Scene Setup Checklist

1. Add `ARCameraManager` to your AR camera.
2. Add `ARCameraProcessor` (`ArCameraProcessor.cs`) to the same GameObject.
3. Assign `m_CameraManager` and optional `m_OutputImage` in the Inspector.
4. Add one or more detector components (for example `CarDetector`, `FaceDetector`, `LicensePlateDetector`) on the same object or child objects.
5. Add a `PopupController` in your UI Canvas and assign each detector's `popupController` field if notifications are desired.
6. If using plane features, add `ARPlaneManager` plus `PlaneDetection` or `PlaneDetectionLogger`.

## First Validation Pass

- Enter Play Mode.
- Confirm `ARCameraProcessor` starts showing frames in the assigned `RawImage`.
- Confirm detector boxes are drawn on the preview when objects are visible.
- Confirm popup messages appear only when detections transition from absent to present.

## Optional: Screenshot Upload Flow

1. Add `S3Uploader.cs` to a GameObject.
2. Set `identityPoolId`, `region`, and `bucketName`.
3. Assign `statusText` to display upload status.
4. Call `UploadScreenshot(path)` from your capture logic.

## Related Docs

- [AR Camera Pipeline](camera-pipeline.md)
- [Detection Modules](detectors.md)
- [Popup System](popup-system.md)
- [S3 Upload and Storage](s3-storage.md)
