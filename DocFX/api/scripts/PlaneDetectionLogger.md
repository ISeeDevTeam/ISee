# PlaneDetectionLogger.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-planedetectionlogger"></a>
## Type: `PlaneDetectionLogger` (class)

| Member | Description |
|---|---|
| <a id="member-planedetectionlogger-awake"></a>`void Awake()` | Caches the local `ARPlaneManager` reference during initialization. |
| <a id="member-planedetectionlogger-onenable"></a>`void OnEnable()` | Subscribes `OnPlanesChanged` to ARFoundation plane events when component is active. |
| <a id="member-planedetectionlogger-ondisable"></a>`void OnDisable()` | Removes plane-event subscription to prevent callbacks on disabled instances. |
| <a id="member-planedetectionlogger-onplaneschanged"></a>`void OnPlanesChanged(ARPlanesChangedEventArgs args)` | Iterates newly added planes and logs trackable IDs for detection verification. |
