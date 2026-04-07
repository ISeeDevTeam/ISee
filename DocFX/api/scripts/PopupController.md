# PopupController.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-popupcontroller"></a>
## Type: `PopupController` (class)

| Member | Description |
|---|---|
| <a id="member-popupcontroller-start"></a>`void Start()` | Resets popup to hidden state, cancels stale routines, and schedules optional delayed auto-show. |
| <a id="member-popupcontroller-autoshowcoroutine"></a>`IEnumerator AutoShowCoroutine()` | Waits configured delay, then triggers `Show` exactly once with optional override message. |
| <a id="member-popupcontroller-awake"></a>`void Awake()` | Resolves required UI references, configures anchors/placement, and applies initial canvas clamping. |
| <a id="member-popupcontroller-update"></a>`void Update()` | Handles keyboard test input to manually trigger popup display. |
| <a id="member-popupcontroller-show-noargs"></a>`void Show()` | Routes to message-aware overload while preserving existing text content behavior. |
| <a id="member-popupcontroller-show-message"></a>`void Show(string message)` | Resolves message source, updates text/layout, clamps placement, and restarts animation/watchdog routines. |
| <a id="member-popupcontroller-showifnotvisible"></a>`void ShowIfNotVisible(string message)` | Shows popup only when currently hidden and not animating. |
| <a id="member-popupcontroller-showandautohideroutine"></a>`IEnumerator ShowAndAutoHideRoutine()` | Performs animated show transition, visible hold, timed fade-out, and watchdog-backed cleanup. |
| <a id="member-popupcontroller-watchdoghideroutine"></a>`IEnumerator WatchdogHideRoutine(float timeout)` | Forces `Hide` after timeout to recover from interrupted animation states. |
| <a id="member-popupcontroller-setmessagetext"></a>`void SetMessageText(string message)` | Writes message to `UI.Text` or reflected TextMeshPro `text` property. |
| <a id="member-popupcontroller-getcomponentinchildrenbytype"></a>`Component GetComponentInChildrenByType(Type t, bool includeInactive)` | Scans child components and returns the first exact runtime-type match. |
| <a id="member-popupcontroller-hide"></a>`void Hide()` | Stops active coroutines and immediately resets `CanvasGroup` visibility/interactivity. |
| <a id="member-popupcontroller-tryclamptocanvas"></a>`void TryClampToCanvas()` | Computes content world corners in canvas space and applies corrective anchored-position shift. |
| <a id="member-popupcontroller-adjustbackgroundtotext"></a>`void AdjustBackgroundToText()` | Measures text, resizes background/text rects, rebuilds layout, and clamps panel inside canvas bounds. |
