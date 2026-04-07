# StopSignDetector.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-stopsigndetector"></a>
## Type: `StopSignDetector` (class)

| Member | Description |
|---|---|
| <a id="member-stopsigndetector-initialize"></a>`void Initialize(int width, int height)` | Validates prototype texture assignment, rebuilds prototype Mat, and prepares detector state. |
| <a id="member-stopsigndetector-processframe"></a>`void ProcessFrame(Mat rgbMat)` | Runs template matching per frame, thresholds similarity, draws best-match rectangle, and triggers one-shot popup notifications. |
| <a id="member-stopsigndetector-dispose"></a>`void Dispose()` | Releases prototype Mat resources owned by the detector. |
| <a id="member-stopsigndetector-findbestmatch"></a>`Rect FindBestMatch(Texture2D targetImage, Texture2D stopPrototype)` | Converts texture inputs to Mats, runs matching, and disposes conversion buffers. |
| <a id="member-stopsigndetector-findbestmatch-mat"></a>`Rect FindBestMatch(Mat targetImage, Mat stopPrototype, out double bestSimilarity)` | Downscales target image, slides multi-scale template windows, keeps best similarity, and maps ROI back to source coordinates. |
| <a id="member-stopsigndetector-meansquareerror"></a>`double MeanSquareError(Mat img1, Mat img2)` | Computes average squared per-channel error between same-sized Mats. |
| <a id="member-stopsigndetector-compareimages"></a>`double CompareImages(Mat img1, Mat img2)` | Converts MSE to inverse-similarity score where larger values indicate closer matches. |
