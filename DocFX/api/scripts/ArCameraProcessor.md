# ArCameraProcessor.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-arcameraprocessor"></a>
## Type: `Unity.XR.XREAL.Samples.ARCameraProcessor` (class)

| Member | Description |
|---|---|
| <a id="member-arcameraprocessor-onenable"></a>`void OnEnable()` | Collects enabled detectors, resets stale cache entries, and subscribes frame events only when `ARCameraManager` is assigned. |
| <a id="member-arcameraprocessor-ondisable"></a>`void OnDisable()` | Unsubscribes camera callbacks, disposes detector/OpenCV resources, and clears preview texture initialization state. |
| <a id="member-arcameraprocessor-oncameraframereceived"></a>`void OnCameraFrameReceived(ARCameraFrameEventArgs args)` | Acquires latest CPU image, skips on acquisition failure, and guarantees disposal via `try/finally`. |
| <a id="member-arcameraprocessor-processcameraimage"></a>`void ProcessCameraImage(XRCpuImage image)` | Guards unsupported plane formats, lazily allocates Mats/textures, converts I420 YUV to RGB, throttles detector FPS, and uploads annotated output. |
