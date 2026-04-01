# NUnit Test Coverage by Feature

This document explains what each test validates in `Assets/Scripts` and why the check matters.

## AR Tests (`ARScriptTests.cs`)

### `ArCameraProcessor_UsesDetectorLifecycleAndIntervalThrottling`
- **Script:** `Assets/Scripts/ArCameraProcessor.cs`
- **Validated behavior:**
  - Detector discovery via `GetComponentsInChildren<IDetector>`.
  - Proper lifecycle flow: `Initialize(...)`, `ProcessFrame(...)`, and `Dispose()`.
  - Detection throttling via `m_DetectionFPS` and computed interval.
- **Why it matters:** Prevents regressions where detectors run every frame, are not initialized, or leak resources.

### `IDetector_DefinesInitializeProcessAndDisposeContract`
- **Script:** `Assets/Scripts/IDetector.cs`
- **Validated behavior:** Interface contract contains `Initialize`, `ProcessFrame`, and `Dispose`.
- **Why it matters:** Keeps detector implementations interoperable with `ArCameraProcessor`.

### `PlaneDetection_GuardsMissingOrInactiveSubsystem`
- **Script:** `Assets/Scripts/PlaneDetection.cs`
- **Validated behavior:** Null/running guards for `ARPlaneManager` and subsystem before iteration.
- **Why it matters:** Avoids runtime null reference failures when AR subsystems are unavailable.

### `PlaneDetectionLogger_SubscribesAndLogsAddedPlanes`
- **Script:** `Assets/Scripts/PlaneDetectionLogger.cs`
- **Validated behavior:** Event subscription/unsubscription for `planesChanged` and logging of added planes.
- **Why it matters:** Ensures AR event lifecycle is maintained and no duplicate handlers remain.

### `SpeedDetection_DefinesMinimalClassSkeleton`
- **Script:** `Assets/Scripts/SpeedDetection.cs`
- **Validated behavior:** Class presence.
- **Why it matters:** Flags accidental deletion/rename of this script while it is still part of the feature set.

## Detector Tests (`DetectorScriptTests.cs`)

### `CarDetector_HasExpectedCascadeAndLabelConfig`
- **Script:** `Assets/Scripts/CarDetector.cs`
- **Validated behavior:** Uses `cars.xml`, expected label, and `MinNeighbors` tuning.

### `CarSpeedDetector_HasExpectedCascadeAndLabelConfig`
- **Script:** `Assets/Scripts/CarSpeedDetector.cs`
- **Validated behavior:** Uses `myhaar.xml`, expected label, and `MinSize` tuning.

### `FaceDetector_HasExpectedCascadeAndThresholdConfig`
- **Script:** `Assets/Scripts/FaceDetector.cs`
- **Validated behavior:** Correct face cascade file and expected detector parameters.

### `FaceDetectorDNN_AppliesConfidenceAndInvalidBoxFiltering`
- **Script:** `Assets/Scripts/FaceDetectorDNN.cs`
- **Validated behavior:**
  - Confidence threshold gate (`conf < confidenceThreshold`).
  - Invalid rectangle rejection (`w <= 0 || h <= 0`).
  - Popup trigger flow with `ShowIfNotVisible` and presence tracking.

### `HaarCascadeDetectorBase_UsesCascadeAndPopupTransitionLogic`
- **Script:** `Assets/Scripts/HaarCascadeDetectorBase.cs`
- **Validated behavior:**
  - Calls `detectMultiScale`.
  - Shows popup only on transition from no detection to detection.
  - Updates `m_WasPresent` state.

### `HaarCascadeDetectorBase_HasLabelDrawingAndResourceCleanup`
- **Script:** `Assets/Scripts/HaarCascadeDetectorBase.cs`
- **Validated behavior:** Label drawing path (`OnDrawDetection`, `Imgproc.putText`) and disposal of OpenCV resources.

### `LicensePlateDetector_HasExpectedCascadeAndMinimumSize`
- **Script:** `Assets/Scripts/LicensePlateDetector.cs`
- **Validated behavior:** Correct plate cascade file, minimum detection window, and label.

### `PedestrianDetector_HasExpectedCascadeAndLabelConfig`
- **Script:** `Assets/Scripts/PedestrianDetector.cs`
- **Validated behavior:** Full-body cascade and tuned `MinNeighbors` with expected label.

### `StopSignDetector_UsesSlidingWindowAndInverseMseSimilarity`
- **Script:** `Assets/Scripts/StopSignDetector.cs`
- **Validated behavior:** Sliding-window iteration, `CompareImages(...)` usage, and inverse-MSE scoring behavior.

### `TrafficLightDetector_HasExpectedCascadeAndSizeConstraints`
- **Script:** `Assets/Scripts/TrafficLightDetector.cs`
- **Validated behavior:** Traffic-light cascade path, minimum size constraints, and label.

### `Yolov8LicensePlateDetector_RetainsDocumentedNmsAndIouPipeline`
- **Script:** `Assets/Scripts/Yolov8licenseplatedetector.cs`
- **Validated behavior:** Preserves documented YOLO pipeline markers (`DecodeOutput`, `NonMaxSuppression`, `ComputeIoU`, `TARGET_CLASSES`).

## S3 Tests (`S3ScriptTests.cs`)

### `S3Integration_ContainsLifecycleHooksForStartupAndFrameUpdates`
- **Script:** `Assets/Scripts/S3Integration.cs`
- **Validated behavior:** `Start()` and `Update()` lifecycle hooks plus Cognito integration placeholder.
- **Why it matters:** Protects expected integration structure while implementation evolves.

### `S3Uploader_ConstructsSigV4CanonicalRequestAndAuthorizationHeader`
- **Script:** `Assets/Scripts/S3Uploader.cs`
- **Validated behavior:** Canonical request and string-to-sign creation, signing key path, and Authorization header composition.
- **Why it matters:** These are core to AWS SigV4 correctness.

### `S3Uploader_HasHashAndHmacHelpersForSigV4`
- **Script:** `Assets/Scripts/S3Uploader.cs`
- **Validated behavior:** Presence of SHA-256, HMAC-SHA256, and hex encoding helpers used by request signing.
- **Why it matters:** Prevents accidental removal of cryptographic helpers required by upload signing flow.

## UI Tests (`UIScriptTests.cs`)

### `PopupController_ShowIfNotVisible_PreventsSpamWhenVisibleOrAnimating`
- **Script:** `Assets/Scripts/PopupController.cs`
- **Validated behavior:** `ShowIfNotVisible(...)` skips re-show when already visible or animating, then calls `Show(...)` otherwise.
- **Why it matters:** Prevents noisy repeated popups and UI animation conflicts.

## Notes on Test Strategy

- These are **source-contract tests**: they verify the presence of important logic and configuration signatures in script source files.
- This style is resilient when direct runtime testing is hard (Unity/AR/OpenCV dependencies in a plain `net8.0` NUnit project).
- Coverage currently reflects the NUnit project logic and helper paths; it does not execute Unity runtime code paths.

