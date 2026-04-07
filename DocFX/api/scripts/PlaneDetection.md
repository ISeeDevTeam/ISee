# PlaneDetection.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-planedetection"></a>
## Type: `PlaneDetection` (class)

| Member | Description |
|---|---|
| <a id="member-planedetection-start"></a>`void Start()` | Caches `ARPlaneManager` dependency and logs initialization error when missing. |
| <a id="member-planedetection-update"></a>`void Update()` | Guards inactive subsystems, then iterates active trackables and logs each detected plane ID. |
