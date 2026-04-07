# IDetector.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-idetector"></a>
## Type: `Unity.XR.XREAL.Samples.IDetector` (interface)

| Member | Description |
|---|---|
| <a id="member-idetector-initialize"></a>`void Initialize(int width, int height)` | Called once when the camera resolution is known. |
| <a id="member-idetector-processframe"></a>`void ProcessFrame(Mat rgbMat)` | Runs detection on the provided RGB frame and draws results in place. |
| <a id="member-idetector-dispose"></a>`void Dispose()` | Frees detector resources. |
