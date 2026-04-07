# API Reference

This page is a hand-curated API reference for scripts in `Assets/Scripts`.

_Last reviewed: 2026-04-02_

## How to Use This Page

- **Type**: class, interface, or struct in the script.
- **Member**: method, property override, or constructor-like initializer pattern.
- **Description**: short behavior summary based on current source code.

## Script Quick Links

Hover script names to see function counts.

| Script | Functions |
|---|---:|
| [`ArCameraProcessor.cs`](scripts/ArCameraProcessor.md "Functions: 4") | 4 |
| [`IDetector.cs`](scripts/IDetector.md "Functions: 3") | 3 |
| [`HaarCascadeDetectorBase.cs`](scripts/HaarCascadeDetectorBase.md "Functions: 6") | 6 |
| [`CarDetector.cs`](scripts/CarDetector.md "Functions: 0") | 0 |
| [`CarSpeedDetector.cs`](scripts/CarSpeedDetector.md "Functions: 0") | 0 |
| [`FaceDetector.cs`](scripts/FaceDetector.md "Functions: 0") | 0 |
| [`LicensePlateDetector.cs`](scripts/LicensePlateDetector.md "Functions: 0") | 0 |
| [`PedestrianDetector.cs`](scripts/PedestrianDetector.md "Functions: 0") | 0 |
| [`TrafficLightDetector.cs`](scripts/TrafficLightDetector.md "Functions: 0") | 0 |
| [`FaceDetectorDNN.cs`](scripts/FaceDetectorDNN.md "Functions: 8") | 8 |
| [`StopSignDetector.cs`](scripts/StopSignDetector.md "Functions: 3") | 3 |
| [`PlaneDetection.cs`](scripts/PlaneDetection.md "Functions: 2") | 2 |
| [`PlaneDetectionLogger.cs`](scripts/PlaneDetectionLogger.md "Functions: 4") | 4 |
| [`PopupController.cs`](scripts/PopupController.md "Functions: 14") | 14 |
| [`S3Uploader.cs`](scripts/S3Uploader.md "Functions: 9") | 9 |
| [`S3Integration.cs`](scripts/S3Integration.md "Functions: 2") | 2 |
| [`SpeedDetection.cs`](scripts/SpeedDetection.md "Functions: 0") | 0 |
| [`Yolov8licenseplatedetector.cs`](scripts/Yolov8licenseplatedetector.md "Functions: 0") | 0 |

## Class and Member Detail Links

Hover and click any class/member below to open its detail section.

- [`ARCameraProcessor`](scripts/ArCameraProcessor.md#class-arcameraprocessor "Open class details")
  - [`OnEnable`](scripts/ArCameraProcessor.md#member-arcameraprocessor-onenable "Open member details")
  - [`OnDisable`](scripts/ArCameraProcessor.md#member-arcameraprocessor-ondisable "Open member details")
  - [`OnCameraFrameReceived`](scripts/ArCameraProcessor.md#member-arcameraprocessor-oncameraframereceived "Open member details")
  - [`ProcessCameraImage`](scripts/ArCameraProcessor.md#member-arcameraprocessor-processcameraimage "Open member details")
- [`IDetector`](scripts/IDetector.md#class-idetector "Open class details")
  - [`Initialize`](scripts/IDetector.md#member-idetector-initialize "Open member details")
  - [`ProcessFrame`](scripts/IDetector.md#member-idetector-processframe "Open member details")
  - [`Dispose`](scripts/IDetector.md#member-idetector-dispose "Open member details")
- [`HaarCascadeDetectorBase`](scripts/HaarCascadeDetectorBase.md#class-haarcascadedetectorbase "Open class details")
  - [`Initialize`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-initialize "Open member details")
  - [`ProcessFrame`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-processframe "Open member details")
  - [`Dispose`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-dispose "Open member details")
  - [`OnDrawDetection`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-ondrawdetection "Open member details")
  - [`LoadCascade`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-loadcascade "Open member details")
  - [`ReadStreamingAsset`](scripts/HaarCascadeDetectorBase.md#member-haarcascadedetectorbase-readstreamingasset "Open member details")
- [`FaceDetectorDNN`](scripts/FaceDetectorDNN.md#class-facedetectordnn "Open class details")
  - [`DetectedFace(...)`](scripts/FaceDetectorDNN.md#member-facedetectordnn-detectedface-ctor "Open member details")
  - [`Initialize`](scripts/FaceDetectorDNN.md#member-facedetectordnn-initialize "Open member details")
  - [`ProcessFrame`](scripts/FaceDetectorDNN.md#member-facedetectordnn-processframe "Open member details")
  - [`Dispose`](scripts/FaceDetectorDNN.md#member-facedetectordnn-dispose "Open member details")
  - [`RunDetection`](scripts/FaceDetectorDNN.md#member-facedetectordnn-rundetection "Open member details")
  - [`DrawFaces`](scripts/FaceDetectorDNN.md#member-facedetectordnn-drawfaces "Open member details")
  - [`LoadModel`](scripts/FaceDetectorDNN.md#member-facedetectordnn-loadmodel "Open member details")
  - [`ReadStreamingAsset`](scripts/FaceDetectorDNN.md#member-facedetectordnn-readstreamingasset "Open member details")
- [`StopSignDetector`](scripts/StopSignDetector.md#class-stopsigndetector "Open class details")
  - [`FindBestMatch`](scripts/StopSignDetector.md#member-stopsigndetector-findbestmatch "Open member details")
  - [`MeanSquareError`](scripts/StopSignDetector.md#member-stopsigndetector-meansquareerror "Open member details")
  - [`CompareImages`](scripts/StopSignDetector.md#member-stopsigndetector-compareimages "Open member details")
- [`PlaneDetection`](scripts/PlaneDetection.md#class-planedetection "Open class details")
  - [`Start`](scripts/PlaneDetection.md#member-planedetection-start "Open member details")
  - [`Update`](scripts/PlaneDetection.md#member-planedetection-update "Open member details")
- [`PlaneDetectionLogger`](scripts/PlaneDetectionLogger.md#class-planedetectionlogger "Open class details")
  - [`Awake`](scripts/PlaneDetectionLogger.md#member-planedetectionlogger-awake "Open member details")
  - [`OnEnable`](scripts/PlaneDetectionLogger.md#member-planedetectionlogger-onenable "Open member details")
  - [`OnDisable`](scripts/PlaneDetectionLogger.md#member-planedetectionlogger-ondisable "Open member details")
  - [`OnPlanesChanged`](scripts/PlaneDetectionLogger.md#member-planedetectionlogger-onplaneschanged "Open member details")
- [`PopupController`](scripts/PopupController.md#class-popupcontroller "Open class details")
  - [`Start`](scripts/PopupController.md#member-popupcontroller-start "Open member details")
  - [`AutoShowCoroutine`](scripts/PopupController.md#member-popupcontroller-autoshowcoroutine "Open member details")
  - [`Awake`](scripts/PopupController.md#member-popupcontroller-awake "Open member details")
  - [`Update`](scripts/PopupController.md#member-popupcontroller-update "Open member details")
  - [`Show()`](scripts/PopupController.md#member-popupcontroller-show-noargs "Open member details")
  - [`Show(string)`](scripts/PopupController.md#member-popupcontroller-show-message "Open member details")
  - [`ShowIfNotVisible`](scripts/PopupController.md#member-popupcontroller-showifnotvisible "Open member details")
  - [`ShowAndAutoHideRoutine`](scripts/PopupController.md#member-popupcontroller-showandautohideroutine "Open member details")
  - [`WatchdogHideRoutine`](scripts/PopupController.md#member-popupcontroller-watchdoghideroutine "Open member details")
  - [`SetMessageText`](scripts/PopupController.md#member-popupcontroller-setmessagetext "Open member details")
  - [`GetComponentInChildrenByType`](scripts/PopupController.md#member-popupcontroller-getcomponentinchildrenbytype "Open member details")
  - [`Hide`](scripts/PopupController.md#member-popupcontroller-hide "Open member details")
  - [`TryClampToCanvas`](scripts/PopupController.md#member-popupcontroller-tryclamptocanvas "Open member details")
  - [`AdjustBackgroundToText`](scripts/PopupController.md#member-popupcontroller-adjustbackgroundtotext "Open member details")
- [`S3Uploader`](scripts/S3Uploader.md#class-s3uploader "Open class details")
  - [`UpdateStatus`](scripts/S3Uploader.md#member-s3uploader-updatestatus "Open member details")
  - [`UploadScreenshot`](scripts/S3Uploader.md#member-s3uploader-uploadscreenshot "Open member details")
  - [`FetchCredentialsAndUpload`](scripts/S3Uploader.md#member-s3uploader-fetchcredentialsandupload "Open member details")
  - [`UploadToS3Routine`](scripts/S3Uploader.md#member-s3uploader-uploadtos3routine "Open member details")
  - [`CreateCognitoRequest`](scripts/S3Uploader.md#member-s3uploader-createcognitorequest "Open member details")
  - [`GetSignatureKey`](scripts/S3Uploader.md#member-s3uploader-getsignaturekey "Open member details")
  - [`HashSHA256`](scripts/S3Uploader.md#member-s3uploader-hashsha256 "Open member details")
  - [`HmacSHA256`](scripts/S3Uploader.md#member-s3uploader-hmacsha256 "Open member details")
  - [`ToHexString`](scripts/S3Uploader.md#member-s3uploader-tohexstring "Open member details")
- [`S3Integration`](scripts/S3Integration.md#class-s3integration "Open class details")
  - [`Start`](scripts/S3Integration.md#member-s3integration-start "Open member details")
  - [`Update`](scripts/S3Integration.md#member-s3integration-update "Open member details")
- [`SpeedDetection`](scripts/SpeedDetection.md#class-speeddetection "Open class details")
- [`Yolov8licenseplatedetector`](scripts/Yolov8licenseplatedetector.md#class-yolov8licenseplatedetector "Open class details")

## Related Docs

- [Script Detail Pages](scripts/index.md)
- [Script Reference Table](../docs/script-reference.md)

