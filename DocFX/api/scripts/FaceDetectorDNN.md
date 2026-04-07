# FaceDetectorDNN.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-facedetectordnn"></a>
## Type: `Unity.XR.XREAL.Samples.FaceDetectorDNN` (class)

| Member | Description |
|---|---|
| <a id="member-facedetectordnn-detectedface-ctor"></a>`DetectedFace(float confidence, Rect rect)` | Captures confidence and original-frame rectangle into a reusable face result payload. |
| <a id="member-facedetectordnn-initialize"></a>`void Initialize(int width, int height)` | Stores source dimensions, allocates a fixed 300x300 scratch Mat, and loads the DNN model once. |
| <a id="member-facedetectordnn-processframe"></a>`void ProcessFrame(Mat rgbMat)` | Validates model readiness, resizes input, runs detection, draws overlays, and emits first-appearance popup notifications. |
| <a id="member-facedetectordnn-dispose"></a>`void Dispose()` | Frees detector-owned DNN and Mat resources. |
| <a id="member-facedetectordnn-rundetection"></a>`List<DetectedFace> RunDetection(Mat resized300)` | Builds blob input, runs forward inference, decodes/clamps detections by threshold, and disposes temporary tensors. |
| <a id="member-facedetectordnn-drawfaces"></a>`void DrawFaces(Mat rgb, List<DetectedFace> faces)` | Draws face rectangles plus clamped label backgrounds and confidence text annotations. |
| <a id="member-facedetectordnn-loadmodel"></a>`void LoadModel()` | Resolves model paths (including Android fallback copy), loads Caffe net, and configures CPU backend/target. |
| <a id="member-facedetectordnn-readstreamingasset"></a>`byte[] ReadStreamingAsset(string path)` | Reads StreamingAssets bytes through `UnityWebRequest` for runtime model staging. |
