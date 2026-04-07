# HaarCascadeDetectorBase.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-haarcascadedetectorbase"></a>
## Type: `Unity.XR.XREAL.Samples.HaarCascadeDetectorBase` (abstract class)

| Member | Description |
|---|---|
| <a id="member-haarcascadedetectorbase-initialize"></a>`void Initialize(int width, int height)` | Allocates frame-sized grayscale/detection Mats, then loads the selected cascade file. |
| <a id="member-haarcascadedetectorbase-processframe"></a>`void ProcessFrame(Mat rgbMat)` | Skips invalid cascades, normalizes grayscale image, runs `detectMultiScale`, draws boxes/labels, and emits first-detection popup transitions. |
| <a id="member-haarcascadedetectorbase-dispose"></a>`void Dispose()` | Disposes all detector-owned OpenCV resources (`Mat`, `MatOfRect`, `CascadeClassifier`). |
| <a id="member-haarcascadedetectorbase-ondrawdetection"></a>`void OnDrawDetection(Mat rgbMat, Rect rect)` | Measures text bounds, clamps label background inside frame, then draws filled box plus text overlay. |
| <a id="member-haarcascadedetectorbase-loadcascade"></a>`void LoadCascade()` | Resolves StreamingAssets/Android paths, validates file existence, and creates a ready-to-use classifier instance. |
| <a id="member-haarcascadedetectorbase-readstreamingasset"></a>`byte[] ReadStreamingAsset(string path)` | Uses `UnityWebRequest` to synchronously read StreamingAssets bytes for runtime model copy operations. |
