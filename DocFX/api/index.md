# API Reference

This page is a hand-curated API reference for scripts in `Assets/Scripts`.

_Last reviewed: 2026-04-02_

## How to Use This Page

- **Type**: class, interface, or struct in the script.
- **Member**: method, property override, or constructor-like initializer pattern.
- **Description**: short behavior summary based on current source code.

## `ArCameraProcessor.cs`

### Type: `Unity.XR.XREAL.Samples.ARCameraProcessor` (class)

| Member | Description |
|---|---|
| `void OnEnable()` | Discovers enabled `IDetector` components and subscribes to AR camera frame events. |
| `void OnDisable()` | Unsubscribes from camera events and disposes detector/OpenCV resources and output texture. |
| `void OnCameraFrameReceived(ARCameraFrameEventArgs args)` | Acquires latest CPU camera image and dispatches processing safely with `try/finally` (`args`: AR frame event metadata). |
| `void ProcessCameraImage(XRCpuImage image)` | Converts YUV planes to RGB, runs detectors at configured cadence, and updates preview texture (`image`: latest CPU camera image). |

## `IDetector.cs`

### Type: `Unity.XR.XREAL.Samples.IDetector` (interface)

| Member | Description |
|---|---|
| `void Initialize(int width, int height)` | One-time detector initialization after camera resolution is known (`width`/`height`: frame size in pixels). |
| `void ProcessFrame(Mat rgbMat)` | Runs detection on the current RGB frame and draws overlays in-place. |
| `void Dispose()` | Releases detector resources (Mats, classifiers, networks, buffers). |

## `HaarCascadeDetectorBase.cs`

### Type: `Unity.XR.XREAL.Samples.HaarCascadeDetectorBase` (abstract class)

| Member | Description |
|---|---|
| `protected abstract string CascadeFileName { get; }` | Provides the cascade XML filename in `StreamingAssets`. |
| `protected abstract Scalar BoxColor { get; }` | Provides detection box color. |
| `protected virtual double ScaleFactor { get; }` | Detection pyramid scale factor override point. |
| `protected virtual int MinNeighbors { get; }` | Minimum neighbors override point for cascade stability. |
| `protected virtual Size MinSize { get; }` | Minimum detection window size override point. |
| `protected virtual Size MaxSize { get; }` | Maximum detection window size override point. |
| `public void Initialize(int width, int height)` | Allocates grayscale/detection Mats and loads cascade model (`width`/`height`: incoming frame size). |
| `public void ProcessFrame(Mat rgbMat)` | Converts to grayscale, runs `detectMultiScale`, draws results, and triggers popup on first detection (`rgbMat`: current RGB frame). |
| `public void Dispose()` | Releases cascade and temporary Mats. |
| `private void OnDrawDetection(Mat rgbMat, Rect rect)` | Draws filled label background and text for each detection (`rgbMat`: render target, `rect`: detection bounds). |
| `private void LoadCascade()` | Loads cascade from `StreamingAssets` (with Android copy fallback). |
| `private static byte[] ReadStreamingAsset(string path)` | Reads a streaming asset using `UnityWebRequest` (`path`: asset path to load). |

## `CarDetector.cs`

### Type: `Unity.XR.XREAL.Samples.CarDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `cars.xml` cascade. |
| `BoxColor` (override) | Uses yellow bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes Haar detection parameters for car detection. |

## `CarSpeedDetector.cs`

### Type: `Unity.XR.XREAL.Samples.CarSpeedDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `myhaar.xml` cascade. |
| `BoxColor` (override) | Uses red bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes detector for current speed-related experiment. |

## `FaceDetector.cs`

### Type: `Unity.XR.XREAL.Samples.FaceDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `haarcascade_frontalface_default.xml`. |
| `BoxColor` (override) | Uses red bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes cascade for face detection stability. |

## `LicensePlateDetector.cs`

### Type: `Unity.XR.XREAL.Samples.LicensePlateDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `haarcascade_russian_plate_number.xml`. |
| `BoxColor` (override) | Uses blue bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes detector for larger plate-like regions. |

## `PedestrianDetector.cs`

### Type: `Unity.XR.XREAL.Samples.PedestrianDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `haarcascade_fullbody.xml`. |
| `BoxColor` (override) | Uses purple bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes pedestrian detection parameters. |

## `TrafficLightDetector.cs`

### Type: `Unity.XR.XREAL.Samples.TrafficLightDetector` (class)

| Member | Description |
|---|---|
| `CascadeFileName` (override) | Uses `trafficLightCascade.xml`. |
| `BoxColor` (override) | Uses bright red bounding boxes. |
| `ScaleFactor`, `MinNeighbors`, `MinSize` (overrides) | Tunes detector for small, distant traffic lights. |

## `FaceDetectorDNN.cs`

### Type: `Unity.XR.XREAL.Samples.FaceDetectorDNN` (class)

| Member | Description |
|---|---|
| `struct DetectedFace` | Stores confidence and bounding rectangle for one face detection (`DetectedFace(float confidence, Rect rect)`). |
| `void Initialize(int width, int height)` | Stores source resolution, allocates resize buffer, and loads DNN model (`width`/`height`: original frame dimensions). |
| `void ProcessFrame(Mat rgbMat)` | Resizes frame, runs DNN inference, draws face boxes, and triggers optional popup (`rgbMat`: current RGB frame). |
| `void Dispose()` | Releases DNN network and temporary Mats. |
| `List<DetectedFace> RunDetection(Mat resized300)` | Converts DNN output tensor into face list filtered by confidence threshold (`resized300`: 300x300 detector input). |
| `void DrawFaces(Mat rgb, List<DetectedFace> faces)` | Draws face rectangles and confidence labels onto RGB frame (`rgb`: output frame, `faces`: decoded detections). |
| `void LoadModel()` | Loads Caffe model/prototxt from `StreamingAssets` (with Android fallback copy). |
| `byte[] ReadStreamingAsset(string path)` | Reads a streaming asset into bytes with `UnityWebRequest` (`path`: asset path to read). |

## `StopSignDetector.cs`

### Type: `StopSignDetector` (class)

| Member | Description |
|---|---|
| `Rect FindBestMatch(Texture2D targetImage, Texture2D stopPrototype)` | Uses pyramid + sliding-window matching to return highest-similarity bounding region (`targetImage`: scene input, `stopPrototype`: template image). |
| `double MeanSquareError(Mat img1, Mat img2)` | Computes image MSE between two Mats (`img1`/`img2`: same-sized matrices). |
| `double CompareImages(Mat img1, Mat img2)` | Converts MSE to inverse-similarity score (`1/mse`) using the two input Mats. |

## `PlaneDetection.cs`

### Type: `PlaneDetection` (class)

| Member | Description |
|---|---|
| `void Start()` | Retrieves `ARPlaneManager` from the same GameObject. |
| `void Update()` | Validates subsystem state and logs each detected plane trackable ID. |

## `PlaneDetectionLogger.cs`

### Type: `PlaneDetectionLogger` (class)

| Member | Description |
|---|---|
| `void Awake()` | Caches `ARPlaneManager` reference. |
| `void OnEnable()` | Subscribes to `planesChanged` event. |
| `void OnDisable()` | Unsubscribes from `planesChanged` event. |
| `void OnPlanesChanged(ARPlanesChangedEventArgs args)` | Logs newly added planes from AR Foundation event data (`args`: added/updated/removed plane sets). |

## `PopupController.cs`

### Type: `PopupController` (class)

| Member | Description |
|---|---|
| `void Start()` | Resets popup visibility state and starts optional delayed auto-show coroutine. |
| `IEnumerator AutoShowCoroutine()` | Waits configured delay, then triggers popup once automatically. |
| `void Awake()` | Ensures required components exist, configures anchors, and prepares hidden state. |
| `void Update()` | Allows manual trigger via keyboard space key in supported environments. |
| `void Show()` | Backward-compatible no-argument show method. |
| `void Show(string message)` | Shows popup with optional text, handles sizing, placement, and animation startup (`message`: explicit text or fallback to existing UI text). |
| `void ShowIfNotVisible(string message)` | Prevents repeated triggers when popup is already visible/animating (`message`: text used when show is allowed). |
| `IEnumerator ShowAndAutoHideRoutine()` | Handles animated entrance, visible duration wait, and fade-out. |
| `IEnumerator WatchdogHideRoutine(float timeout)` | Safety timeout that forces hide if popup remains stuck (`timeout`: max wait in seconds). |
| `void SetMessageText(string message)` | Writes message to `UI.Text` or `TMP_Text` via reflection (`message`: content to apply). |
| `Component GetComponentInChildrenByType(Type t, bool includeInactive)` | Utility for type-based child lookup (`t`: component type, `includeInactive`: include disabled children). |
| `void Hide()` | Immediately cancels routines and hides popup. |
| `void TryClampToCanvas()` | Keeps popup inside canvas bounds when layout conditions allow. |
| `void AdjustBackgroundToText()` | Resizes and reflows background/text for message content and screen constraints. |

## `S3Uploader.cs`

### Type: `S3Uploader` (class)

| Member | Description |
|---|---|
| `void UploadScreenshot(string filePath)` | Entry point to upload a screenshot file path to S3 (`filePath`: absolute path to image file). |
| `IEnumerator FetchCredentialsAndUpload(string filePath)` | Requests Cognito identity and temporary credentials, then starts S3 upload routine (`filePath`: image file path). |
| `IEnumerator UploadToS3Routine(string filePath, string accKey, string secKey, string sessToken)` | Builds SigV4 request and uploads image bytes with HTTP `PUT` (`accKey`/`secKey`/`sessToken`: temporary AWS credentials). |
| `UnityWebRequest CreateCognitoRequest(string url, string target, string json)` | Creates Cognito API request with required headers/body (`url`: endpoint, `target`: AWS operation header, `json`: payload). |
| `byte[] GetSignatureKey(string key, string dateStamp, string regionName, string serviceName)` | Derives AWS SigV4 signing key (`key`: secret, `dateStamp`: yyyyMMdd, `regionName`: region, `serviceName`: service). |
| `string HashSHA256(byte[] data)` | Returns SHA-256 hash as lowercase hex string (`data`: bytes to hash). |
| `byte[] HmacSHA256(byte[] key, string data)` | Computes HMAC-SHA256 bytes for signing (`key`: HMAC key, `data`: text payload). |
| `string ToHexString(byte[] data)` | Converts bytes to lowercase hex string (`data`: input bytes). |

### Type: `CognitoIdResponse` (class)

| Member | Description |
|---|---|
| `string IdentityId` | Cognito identity identifier returned by `GetId`. |

### Type: `CredsResponse` (class)

| Member | Description |
|---|---|
| `CredsDetails Credentials` | Wrapper object containing temporary AWS credentials. |

### Type: `CredsDetails` (class)

| Member | Description |
|---|---|
| `string AccessKeyId` | Temporary AWS access key ID. |
| `string SecretKey` | Temporary AWS secret key. |
| `string SessionToken` | Temporary session token for SigV4 requests. |

## `S3Integration.cs`

### Type: `S3Integration` (class)

| Member | Description |
|---|---|
| `void Start()` | Placeholder setup area for Cognito/AWS integration initialization. |
| `void Update()` | Placeholder update loop with no current behavior. |

## `SpeedDetection.cs`

### Type: `SpeedDetection` (class)

| Member | Description |
|---|---|
| _No methods yet_ | Placeholder script reserved for future speed detection logic. |

## `Yolov8licenseplatedetector.cs`

### Type: `YoloV8LicensePlateDetector` (commented prototype)

| Member | Description |
|---|---|
| _Prototype only_ | File currently contains commented-out code and does not compile into runtime API. |

## Related Docs

- [Script Reference Table](../docs/script-reference.md)
- [Detection Modules](../docs/detectors.md)
- [AR Camera Pipeline](../docs/camera-pipeline.md)

