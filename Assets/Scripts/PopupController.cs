using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System;

public class PopupController : MonoBehaviour
{
    [Header("Timings")]
    public float visibleTime = 2f;
    public float fadeDuration = 1f;

    [Header("Optional UI (assign in Inspector for best results)")]
    [Tooltip("Root content RectTransform that will be animated (position + scale). If null, this GameObject's RectTransform is used if present.")]
    public RectTransform content;
    [Tooltip("Background Image (for rounded panel). Optional.")]
    public Image background;
    [Tooltip("Unity UI Text used to show messages. If not present, the script will try to find TextMeshProUGUI via reflection. If neither exists, message text is ignored.")]
    public Text messageText;

    [Header("Animation")]
    public Vector2 hiddenOffset = new Vector2(0f, -60f);
    public float showDuration = 0.35f;
    public float showScaleFrom = 0.85f;
    public AnimationCurve showEasing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    // Placement controls
    public enum AnchorMode { UseExisting = 0, TopLeft = 1, TopRight = 2, BottomLeft = 3, BottomRight = 4, Center = 5, TopCenter = 6 }
    [Header("Placement")]
    [Tooltip("If not UseExisting, the popup will force its content RectTransform anchors to the chosen corner and apply the anchorOffset as anchoredPosition.")]
    public AnchorMode anchorMode = AnchorMode.UseExisting;
    [Tooltip("Position offset from the chosen anchor in local anchoredPosition units. For top anchors, use negative Y to move down." )]
    public Vector2 anchorOffset = new Vector2(10f, -10f);
    [Tooltip("If enabled, the popup will reparent the popup GameObject under the top-level Canvas to avoid nested-transform surprises.")]
    public bool forceToCanvas = false;

    [Header("Debug")]
    [Tooltip("When enabled, prints placement-related info to the console at Awake to help debug incorrect popup placement.")]
    public bool debugPlacement = false;

    [Tooltip("When enabled (and when the content is a direct child of the Canvas), clamp the popup so it stays fully inside the Canvas rect.")]
    public bool clampToCanvas = true;

    [Header("Sizing")]
    [Tooltip("If enabled, automatically resize the background to fit the message text (adds padding).")]
    public bool autoSizeBackground = true;
    [Tooltip("Horizontal padding added to the background (left+right).")]
    public float paddingX = 12f;
    [Tooltip("Vertical padding added to the background (top+bottom).")]
    public float paddingY = 6f;
    [Tooltip("Maximum width for the message before wrapping. Set to 0 to disable.")]
    public float maxTextWidth = 400f;

    // Auto-show trigger: show a notification after the program has been running for a configurable delay
    [Header("Auto-Show")]
    [Tooltip("When enabled the popup will automatically show after the configured delay (seconds) from Start().")]
    public bool autoShowAfterRunning = true;
    [Tooltip("Delay in seconds after Start() before the popup is shown.")]
    public float autoShowDelay = 10f;
    [Tooltip("Optional message to show when auto-triggered. If empty, the assigned messageText/TMP text will be used.")]
    public string autoShowMessage = "";

    // Runtime handles for the auto-show coroutine
    private bool autoShowTriggered = false;
    private Coroutine autoShowRoutine;

    CanvasGroup canvasGroup;
    Coroutine fadeRoutine;
    Coroutine watchdogRoutine;

    /// <summary>
    /// Initializes hidden popup state and starts optional auto-show scheduling.
    /// </summary>
    void Start()
    {
        /* <summary>Snippet: initialize hidden CanvasGroup state and restart optional auto-show coroutine.</summary> */
        // Ensure hidden at startup and cancel any accidental coroutines
        if (canvasGroup == null)
            TryGetComponent(out canvasGroup);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (fadeRoutine != null)
        {
            try { StopCoroutine(fadeRoutine); } catch { }
            fadeRoutine = null;
        }

        if (watchdogRoutine != null)
        {
            try { StopCoroutine(watchdogRoutine); } catch { }
            watchdogRoutine = null;
        }

        // Start auto-show coroutine if requested
        if (autoShowAfterRunning)
        {
            if (autoShowRoutine != null)
            {
                try { StopCoroutine(autoShowRoutine); } catch { }
                autoShowRoutine = null;
            }
            autoShowTriggered = false;
            autoShowRoutine = StartCoroutine(AutoShowCoroutine());
        }
    }

    // Coroutine that waits for the configured delay then triggers Show()
    /// <summary>
    /// Waits for the configured delay and triggers a one-time automatic popup show.
    /// </summary>
    /// <returns>Coroutine enumerator used by Unity.</returns>
    IEnumerator AutoShowCoroutine()
    {
        /* <summary>Snippet: wait configured delay, then trigger popup exactly once.</summary> */
        // Delay from Start()
        yield return new WaitForSeconds(Mathf.Max(0f, autoShowDelay));

        if (!autoShowTriggered)
        {
            autoShowTriggered = true;
            if (debugPlacement) Debug.Log($"[PopupController] AutoShowCoroutine: triggering popup after {autoShowDelay}s message='{autoShowMessage}'");
            Show(string.IsNullOrEmpty(autoShowMessage) ? null : autoShowMessage);
        }

        autoShowRoutine = null;
    }

    /// <summary>
    /// Ensures component references and initial layout state are configured before first use.
    /// </summary>
    void Awake()
    {
        // Force top-center alignment on the display
        anchorMode = AnchorMode.TopCenter;
        anchorOffset = new Vector2(0f, -60f);

        /* <summary>Snippet: resolve component references and normalize anchor/placement settings.</summary> */
        // Ensure we have a CanvasGroup. If missing, add one so visibility and input blocking works predictably.
        if (!TryGetComponent(out canvasGroup))
        {
            if (debugPlacement)
                Debug.Log($"[PopupController] Adding missing CanvasGroup to '{gameObject.name}'");
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        // Start hidden but active and non-interactable
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Try to populate content if null
        if (content == null)
            TryGetComponent(out content);

        // Try to find background and messageText if not assigned
        if (background == null)
            background = GetComponentInChildren<Image>(true);

        if (messageText == null)
            messageText = GetComponentInChildren<Text>(true);

        // If requested, force the content's anchors to a known corner so placement is predictable
        if (content != null && anchorMode != AnchorMode.UseExisting)
        {
            Vector2 anchorPoint = content.anchorMin;
            switch (anchorMode)
            {
                case AnchorMode.TopLeft: anchorPoint = new Vector2(0f, 1f); break;
                case AnchorMode.TopRight: anchorPoint = new Vector2(1f, 1f); break;
                case AnchorMode.BottomLeft: anchorPoint = new Vector2(0f, 0f); break;
                case AnchorMode.BottomRight: anchorPoint = new Vector2(1f, 0f); break;
                case AnchorMode.Center: anchorPoint = new Vector2(0.5f, 0.5f); break;
                case AnchorMode.TopCenter: anchorPoint = new Vector2(0.5f, 1f); break;
            }

            // Force anchors/pivot to that corner/point
            content.anchorMin = anchorPoint;
            content.anchorMax = anchorPoint;
            content.pivot = anchorPoint;

            // Compute a canvas-aware anchoredPosition so placement works for different Canvas render modes
            Canvas parentCanvas = content.GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();

                // Optionally reparent popup under the Canvas root so placement is predictable
                if (forceToCanvas && transform.parent != canvasRect)
                {
                    if (debugPlacement)
                        Debug.Log($"[PopupController] Reparenting popup '{gameObject.name}' under Canvas '{canvasRect.name}' for predictable placement");
                    transform.SetParent(canvasRect, false);
                }

                // Choose a screen-space point for the requested corner
                Vector2 screenPoint;
                switch (anchorMode)
                {
                    case AnchorMode.TopLeft: screenPoint = new Vector2(0f, Screen.height); break;
                    case AnchorMode.TopRight: screenPoint = new Vector2(Screen.width, Screen.height); break;
                    case AnchorMode.BottomLeft: screenPoint = new Vector2(0f, 0f); break;
                    case AnchorMode.BottomRight: screenPoint = new Vector2(Screen.width, 0f); break;
                    case AnchorMode.TopCenter: screenPoint = new Vector2(Screen.width * 0.5f, Screen.height); break;
                    case AnchorMode.Center: default: screenPoint = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); break;
                }

                Camera cam = (parentCanvas.renderMode == RenderMode.ScreenSpaceCamera) ? parentCanvas.worldCamera : null;
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, cam, out localPoint);

                if (content.parent is RectTransform parentRect)
                {
                    Vector2 parentLocalPoint = localPoint;
                    if (parentRect != canvasRect)
                    {
                        Vector3 worldPoint = canvasRect.TransformPoint(localPoint);
                        parentLocalPoint = parentRect.InverseTransformPoint(worldPoint);
                        content.anchoredPosition = parentLocalPoint + anchorOffset;
                    }
                    else
                    {
                        content.anchoredPosition = anchorOffset;
                    }
                }
                else
                {
                    content.anchoredPosition = anchorOffset;
                }
            }
            else
            {
                content.anchoredPosition = anchorOffset;
            }
        }

        if (debugPlacement && content != null)
        {
            var parentCanvas = GetComponentInParent<Canvas>();
            string path = content.name;
            Transform t = content.parent;
            while (t != null)
            {
                path = t.name + "/" + path;
                t = t.parent;
            }
            Debug.Log($"[PopupController] content path={path} anchors: min={content.anchorMin} max={content.anchorMax} pivot={content.pivot} anchoredPosition={content.anchoredPosition} size={content.rect.size} parentCanvasMode={(parentCanvas!=null?parentCanvas.renderMode.ToString():"none")} parent={content.parent}");
        }

        TryClampToCanvas();
    }

    /// <summary>
    /// Handles keyboard test input to manually trigger popup display.
    /// </summary>
    void Update()
    {
        /* <summary>Snippet: provide keyboard shortcut for manual popup trigger during testing.</summary> */
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Show();
        }
    }

    // Backwards-compatible Show()
    /// <summary>
    /// Shows the popup using existing text content when no explicit message is provided.
    /// </summary>
    public void Show()
    {
        /* <summary>Snippet: route no-argument call through message-aware Show overload.</summary> */
        Show(null);
    }

    // New API: show with optional message
    /// <summary>
    /// Shows the popup with an optional message and restarts animation state.
    /// </summary>
    /// <param name="message">Message text to display. If null or empty, existing UI text is used.</param>
    public void Show(string message)
    {
        /* <summary>Snippet: resolve message text, reset visibility state, and launch show/hide animation coroutine.</summary> */
        // If caller didn't pass a message, try to pull the text from the assigned UI Text or a TMP child
        if (string.IsNullOrEmpty(message))
        {
            if (messageText != null && !string.IsNullOrEmpty(messageText.text))
                message = messageText.text;
            else
            {
                var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
                if (tmpType != null)
                {
                    var tmpComp = GetComponentInChildrenByType(tmpType, true);
                    if (tmpComp != null)
                    {
                        var textProp = tmpType.GetProperty("text");
                        if (textProp != null && textProp.CanRead)
                        {
                            var val = textProp.GetValue(tmpComp, null) as string;
                            if (!string.IsNullOrEmpty(val))
                                message = val;
                        }
                    }
                }
            }
        }

        if (debugPlacement)
        {
            string foundText = message ?? "(null)";
            string bgInfo = "(none)";
            if (background != null)
            {
                var c = background.color;
                bgInfo = $"color={c} sprite={(background.sprite!=null?background.sprite.name:"(none)")}";
            }

            string txtInfo = "(none)";
            if (messageText != null)
                txtInfo = $"UI.Text='{messageText.text}' color={messageText.color}";
            else
            {
                var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
                if (tmpType != null)
                {
                    var tmpComp = GetComponentInChildrenByType(tmpType, true);
                    if (tmpComp != null)
                    {
                        var textProp = tmpType.GetProperty("text");
                        var colorProp = tmpType.GetProperty("color");
                        var tval = textProp != null && textProp.CanRead ? textProp.GetValue(tmpComp, null) as string : "(unknown)";
                        var cval = colorProp != null && colorProp.CanRead ? colorProp.GetValue(tmpComp, null).ToString() : "(unknown)";
                        txtInfo = $"TMP.text='{tval}' color={cval}";
                    }
                }
            }

            string contentInfo = "(none)";
            if (content != null)
                contentInfo = $"anchoredPos={content.anchoredPosition} pivot={content.pivot} anchors=({content.anchorMin},{content.anchorMax}) size={content.rect.size} scale={content.localScale} active={content.gameObject.activeInHierarchy}";

            var parentCanvas = GetComponentInParent<Canvas>();
            string canvasInfo = parentCanvas != null ? $"Canvas={parentCanvas.name} mode={parentCanvas.renderMode} camera={(parentCanvas.worldCamera!=null?parentCanvas.worldCamera.name:"null")}" : "(no canvas)";

            Debug.Log($"[PopupController Debug] Show() message='{foundText}' | {bgInfo} | {txtInfo} | {contentInfo} | {canvasInfo}");
        }

        // set message if provided
        if (!string.IsNullOrEmpty(message))
            SetMessageText(message);

        // Ensure canvas group starts from hidden before animating
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        // Cancel any previous show and ensure clean state
        Hide();

        // Auto-resize background to text if requested
        AdjustBackgroundToText();

        // Ensure popup fits on screen before showing
        TryClampToCanvas();

        // Make visible and interactive for input
        if (canvasGroup != null)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        // stop previous routine(s)
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        // Start show/fade coroutine
        fadeRoutine = StartCoroutine(ShowAndAutoHideRoutine());
    }

    // New helper: show only if popup is not currently visible or animating (prevents repeated Show() spam)
    /// <summary>
    /// Shows the popup only when it is currently hidden and not animating.
    /// </summary>
    /// <param name="message">Message text to display when a show is triggered.</param>
    public void ShowIfNotVisible(string message)
    {
        /* <summary>Snippet: suppress duplicate show requests while popup is visible or animating.</summary> */
        // Ensure canvasGroup is present
        if (canvasGroup == null)
            TryGetComponent(out canvasGroup);

        // If already visible (alpha > tiny threshold) or currently animating, skip
        if ((canvasGroup != null && canvasGroup.alpha > 0.01f) || fadeRoutine != null)
            return;

        Show(message);
    }
    
    /// <summary>
    /// Animates popup show, waits for visible duration, and then fades out.
    /// </summary>
    /// <returns>Coroutine enumerator used by Unity.</returns>
    IEnumerator ShowAndAutoHideRoutine()
    {
        /* <summary>Snippet: animate fade-in/slide-in, hold visibility, then fade out with watchdog fallback.</summary> */
        if (debugPlacement) Debug.Log("[PopupController] ShowAndAutoHideRoutine: started");

        // Prepare starting values
        float startAlpha = canvasGroup != null ? canvasGroup.alpha : 0f;
        float elapsed = 0f;

        // Setup transform defaults
        Vector3 originalScale = Vector3.one;
        Vector2 originalAnchored = Vector2.zero;
        bool haveTransform = false;

        if (content != null)
        {
            originalScale = content.localScale;
            originalAnchored = content.anchoredPosition;
            haveTransform = true;

            // move to hidden offset and smaller scale instantly before animating in
            content.anchoredPosition = originalAnchored + hiddenOffset;
            content.localScale = originalScale * showScaleFrom;
        }

        // Start a watchdog to protect against cases where the coroutine never finishes
        if (watchdogRoutine != null)
        {
            try { StopCoroutine(watchdogRoutine); } catch { }
            watchdogRoutine = null;
        }
        watchdogRoutine = StartCoroutine(WatchdogHideRoutine(visibleTime + fadeDuration + 5f));

        // animate in: alpha from current->1, position from offset->original, scale from small->original
        elapsed = 0f;
        while (elapsed < showDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / showDuration);
            float eased = showEasing.Evaluate(t);

            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, eased);

            if (haveTransform)
            {
                content.anchoredPosition = Vector2.Lerp(originalAnchored + hiddenOffset, originalAnchored, eased);
                content.localScale = Vector3.Lerp(originalScale * showScaleFrom, originalScale, eased);
            }

            yield return null;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        if (haveTransform)
        {
            content.anchoredPosition = originalAnchored;
            content.localScale = originalScale;
        }

        // wait visible time
        yield return new WaitForSeconds(visibleTime);

        // if fadeDuration <= 0 do immediate hide
        if (fadeDuration <= 0f)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            fadeRoutine = null;
            if (watchdogRoutine != null) { try { StopCoroutine(watchdogRoutine); } catch { } watchdogRoutine = null; }
            yield break;
        }

        // fade out over fadeDuration
        elapsed = 0f;
        float fromAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.Lerp(fromAlpha, 0f, t);
            yield return null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        fadeRoutine = null;
        if (watchdogRoutine != null) { try { StopCoroutine(watchdogRoutine); } catch { } watchdogRoutine = null; }
        if (debugPlacement) Debug.Log("[PopupController] ShowAndAutoHideRoutine: finished and hidden");
    }

    // Watchdog that forces Hide after a timeout to avoid stuck popups
    /// <summary>
    /// Waits for a timeout and forces <see cref="Hide"/> as a fail-safe.
    /// </summary>
    /// <param name="timeout">Maximum seconds to wait before forcing hide.</param>
    /// <returns>Coroutine enumerator used by Unity.</returns>
    IEnumerator WatchdogHideRoutine(float timeout)
    {
        /* <summary>Snippet: force-hide popup after timeout to recover from interrupted animation paths.</summary> */
        yield return new WaitForSeconds(timeout);
        if (debugPlacement) Debug.Log($"[PopupController] WatchdogHideRoutine: timeout reached ({timeout}s), forcing Hide()");
        Hide();
        watchdogRoutine = null;
    }

    /// <summary>
    /// Writes message text to either legacy UI.Text or TextMeshPro text component.
    /// </summary>
    /// <param name="message">Message content to apply to the active text component.</param>
    void SetMessageText(string message)
    {
        /* <summary>Snippet: update legacy UI.Text first, then fall back to reflected TextMeshPro text property.</summary> */
        if (messageText != null)
        {
            messageText.text = message;
            messageText.alignment = TextAnchor.UpperCenter;
            return;
        }

        var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        if (tmpType != null)
        {
            var tmpComp = GetComponentInChildrenByType(tmpType, true);
            if (tmpComp != null)
            {
                var textProp = tmpType.GetProperty("text");
                if (textProp != null && textProp.CanWrite)
                {
                    textProp.SetValue(tmpComp, message, null);
                    return;
                }
            }
        }
    }

    // Helper to safely call GetComponentInChildren with a Type
    /// <summary>
    /// Finds the first child component that matches the requested runtime type.
    /// </summary>
    /// <param name="t">Concrete component type to search for.</param>
    /// <param name="includeInactive">Whether inactive children are included in the search.</param>
    /// <returns>Matching component instance, or null when none is found.</returns>
    Component GetComponentInChildrenByType(Type t, bool includeInactive)
    {
        /* <summary>Snippet: scan child components and return first exact runtime type match.</summary> */
        var comps = GetComponentsInChildren<Component>(includeInactive);
        foreach (var c in comps)
        {
            if (c != null && c.GetType() == t)
                return c;
        }
        return null;
    }

    // New: public API to hide immediately and cancel existing show coroutine
    /// <summary>
    /// Immediately hides the popup and cancels active animation/watchdog routines.
    /// </summary>
    public void Hide()
    {
        /* <summary>Snippet: cancel active routines and immediately reset CanvasGroup to hidden state.</summary> */
        if (fadeRoutine != null)
        {
            try { StopCoroutine(fadeRoutine); } catch { }
            fadeRoutine = null;
        }

        if (watchdogRoutine != null)
        {
            try { StopCoroutine(watchdogRoutine); } catch { }
            watchdogRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    // Keep the popup inside the canvas rect when possible. Requires content to be a direct child of the canvas for correct mapping.
    /// <summary>
    /// Clamps popup position so the content remains inside the parent canvas rect.
    /// </summary>
    void TryClampToCanvas()
    {
        /* <summary>Snippet: compute content bounds in canvas space and shift anchored position inside limits.</summary> */
        if (!clampToCanvas || content == null) return;

        Canvas parentCanvas = content.GetComponentInParent<Canvas>();
        if (parentCanvas == null) return;

        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        // Clamp only when content is direct child of canvasRect. If not, ask user to enable forceToCanvas for predictable results.
        if (content.parent != canvasRect)
        {
            if (debugPlacement)
                Debug.Log("[PopupController] clampToCanvas skipped: content is not a direct child of the canvas (enable forceToCanvas to allow clamping).");
            return;
        }

        // Get content world corners and convert to canvas-local
        Vector3[] worldCorners = new Vector3[4];
        content.GetWorldCorners(worldCorners);
        Vector2[] localCorners = new Vector2[4];
        for (int i = 0; i < 4; ++i) localCorners[i] = canvasRect.InverseTransformPoint(worldCorners[i]);

        float left = Mathf.Min(localCorners[0].x, localCorners[1].x, localCorners[2].x, localCorners[3].x);
        float right = Mathf.Max(localCorners[0].x, localCorners[1].x, localCorners[2].x, localCorners[3].x);
        float bottom = Mathf.Min(localCorners[0].y, localCorners[1].y, localCorners[2].y, localCorners[3].y);
        float top = Mathf.Max(localCorners[0].y, localCorners[1].y, localCorners[2].y, localCorners[3].y);

        Rect crect = canvasRect.rect;
        float shiftX = 0f, shiftY = 0f;
        if (left < crect.xMin) shiftX = crect.xMin - left;
        if (right > crect.xMax) shiftX = crect.xMax - right;
        if (top > crect.yMax) shiftY = crect.yMax - top;
        if (bottom < crect.yMin) shiftY = crect.yMin - bottom;

        Vector2 shift = new Vector2(shiftX, shiftY);
        if (shift != Vector2.zero)
        {
            content.anchoredPosition += shift;
            if (debugPlacement)
                Debug.Log($"[PopupController] clamped content by {shift} to keep inside canvas");
        }
    }

    // Measure the message text (UI.Text or TMP) and resize the background (and content) RectTransforms to fit, applying padding.
    /// <summary>
    /// Re-measures text and resizes popup background/content to fit message and canvas bounds.
    /// </summary>
    void AdjustBackgroundToText()
    {
        /* <summary>Snippet: measure text, resize background/content, and clamp panel layout to canvas bounds.</summary> */
        if (!autoSizeBackground || content == null) return;

        RectTransform textRect = null;
        Component tmpComp = null;
        bool usingTMP = false;
        string currentText = null;

        if (messageText != null)
        {
            textRect = messageText.rectTransform;
            currentText = messageText.text;
        }
        else
        {
            var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
            if (tmpType != null)
            {
                tmpComp = GetComponentInChildrenByType(tmpType, true);
                if (tmpComp != null)
                {
                    textRect = tmpComp.GetComponent<RectTransform>();
                    usingTMP = true;
                    var textProp = tmpComp.GetType().GetProperty("text");
                    if (textProp != null && textProp.CanRead)
                        currentText = textProp.GetValue(tmpComp, null) as string;
                }
            }
        }

        if (textRect == null) return;

        // If content uses stretch anchors, lock them so sizing operations take effect predictably
        if (content != null)
        {
            bool contentStretched = (content.anchorMin.x != content.anchorMax.x) || (content.anchorMin.y != content.anchorMax.y);
            if (contentStretched)
            {
                if (debugPlacement)
                    Debug.Log($"[PopupController] Locking content anchors from {content.anchorMin}-{content.anchorMax} to {content.anchorMin} to enable sizing.");
                content.anchorMax = content.anchorMin;
                content.pivot = content.anchorMin;
            }
        }

        float prefW = 0f;
        float prefH = 0f;

        if (usingTMP && tmpComp != null)
        {
            try
            {
                var getPref = tmpComp.GetType().GetMethod("GetPreferredValues", new Type[] { typeof(string), typeof(float), typeof(float) });
                if (getPref != null)
                {
                    float widthConstraint = (maxTextWidth > 0f) ? maxTextWidth : (content.GetComponentInParent<Canvas>() != null ? content.GetComponentInParent<Canvas>().GetComponent<RectTransform>().rect.width * 0.6f : 400f);
                    var vec = (Vector2)getPref.Invoke(tmpComp, new object[] { currentText ?? string.Empty, widthConstraint, 0f });
                    prefW = vec.x;
                    prefH = vec.y;
                }
                else
                {
                    var fm = tmpComp.GetType().GetMethod("ForceMeshUpdate", Type.EmptyTypes);
                    if (fm != null) { try { fm.Invoke(tmpComp, null); } catch { } }
                    Canvas.ForceUpdateCanvases();
                    prefW = LayoutUtility.GetPreferredWidth(textRect);
                    prefH = LayoutUtility.GetPreferredHeight(textRect);
                }
            }
            catch
            {
                Canvas.ForceUpdateCanvases();
                prefW = LayoutUtility.GetPreferredWidth(textRect);
                prefH = LayoutUtility.GetPreferredHeight(textRect);
            }
        }
        else
        {
            if (maxTextWidth > 0f)
                textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maxTextWidth);
            Canvas.ForceUpdateCanvases();
            prefW = LayoutUtility.GetPreferredWidth(textRect);
            prefH = LayoutUtility.GetPreferredHeight(textRect);
        }

        if (maxTextWidth > 0f && prefW > maxTextWidth)
        {
            prefW = maxTextWidth;
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, prefW);
            Canvas.ForceUpdateCanvases();
            prefH = LayoutUtility.GetPreferredHeight(textRect);
        }

        // Compute background size and clamp to canvas
        float newW = Mathf.Ceil(prefW + paddingX * 2f);
        float newH = Mathf.Ceil(prefH + paddingY * 2f);

        Canvas parentCanvas = content.GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
            float maxAllowedW = canvasRect.rect.width * 0.95f;
            if (newW > maxAllowedW) newW = maxAllowedW;

            // If we clamped, reflow the text to the available width
            float maxTextAllowed = Mathf.Max(0f, newW - paddingX * 2f);
            if (prefW > maxTextAllowed)
            {
                prefW = maxTextAllowed;
                if (usingTMP && tmpComp != null)
                {
                    try
                    {
                        var getPref2 = tmpComp.GetType().GetMethod("GetPreferredValues", new Type[] { typeof(string), typeof(float), typeof(float) });
                        if (getPref2 != null)
                        {
                            var vec2 = (Vector2)getPref2.Invoke(tmpComp, new object[] { currentText ?? string.Empty, prefW, 0f });
                            prefW = vec2.x;
                            prefH = vec2.y;
                        }
                        else
                        {
                            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, prefW);
                            Canvas.ForceUpdateCanvases();
                            prefH = LayoutUtility.GetPreferredHeight(textRect);
                        }
                    }
                    catch
                    {
                        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, prefW);
                        Canvas.ForceUpdateCanvases();
                        prefH = LayoutUtility.GetPreferredHeight(textRect);
                    }
                }
                else
                {
                    textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, prefW);
                    Canvas.ForceUpdateCanvases();
                    prefH = LayoutUtility.GetPreferredHeight(textRect);
                }

                newH = Mathf.Ceil(prefH + paddingY * 2f);
            }
        }

        // Apply final text sizing
        float appliedTextW = Mathf.Ceil(prefW);
        float appliedTextH = Mathf.Ceil(prefH);
        if (textRect != null)
        {
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, appliedTextW);
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, appliedTextH);
            Canvas.ForceUpdateCanvases();

            var textLayout = textRect.GetComponent<LayoutElement>();
            if (textLayout == null) textLayout = textRect.gameObject.AddComponent<LayoutElement>();
            textLayout.preferredWidth = appliedTextW;
            textLayout.preferredHeight = appliedTextH;
            textLayout.minWidth = appliedTextW;
            textLayout.minHeight = appliedTextH;
            textLayout.flexibleWidth = 0f;
            textLayout.flexibleHeight = 0f;
            textLayout.ignoreLayout = true;
        }

        // Apply to the background image rect if present
        RectTransform bgRect = null;
        if (background != null)
            bgRect = background.rectTransform;
        else
        {
            var img = GetComponentInChildren<Image>(true);
            if (img != null) bgRect = img.rectTransform;
        }

        if (bgRect != null)
        {
            if (content != null && bgRect.parent != content)
            {
                if (debugPlacement) Debug.Log($"[PopupController] Reparenting background '{bgRect.name}' under content '{content.name}' for stable sizing");
                bgRect.SetParent(content, false);
            }

            // Always sync background anchors and pivot to match content so it scales symmetrically from center
            Vector2 targetAnchor = (content != null) ? content.anchorMin : new Vector2(0.5f, 0.5f);
            bgRect.anchorMin = targetAnchor;
            bgRect.anchorMax = targetAnchor;
            bgRect.pivot = (content != null) ? content.pivot : targetAnchor;
            bgRect.anchoredPosition = Vector2.zero;

            bgRect.localScale = Vector3.one;
            bgRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, newW);
            bgRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newH);

            LayoutRebuilder.ForceRebuildLayoutImmediate(bgRect);

            var layout = bgRect.GetComponent<LayoutElement>();
            if (layout == null) layout = bgRect.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = newW;
            layout.preferredHeight = newH;
            layout.minWidth = newW;
            layout.minHeight = newH;
            layout.flexibleWidth = 0f;
            layout.flexibleHeight = 0f;
            layout.ignoreLayout = true;

            LayoutRebuilder.ForceRebuildLayoutImmediate(bgRect);

            var parentLayout = bgRect.GetComponentInParent<HorizontalOrVerticalLayoutGroup>();
            if (parentLayout != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)parentLayout.transform);

            if (debugPlacement)
            {
                var lay = bgRect.GetComponent<LayoutElement>();
                Debug.Log($"[PopupController] AdjustBackground: computed newW={newW} newH={newH} bgRect.rect={bgRect.rect} anchoredPos={bgRect.anchoredPosition} anchors=({bgRect.anchorMin},{bgRect.anchorMax}) pivot={bgRect.pivot} layoutElement={(lay!=null?"present":"none")} ignoreLayout={(lay!=null?lay.ignoreLayout.ToString():"N/A")} ");
            }

            // Ensure the text sits inside the background with padding: parent it under the bg and place at padding offset (top-left origin)
            if (textRect != null)
            {
                // Reparent text under background so positioning is local to the panel
                if (textRect.parent != bgRect)
                {
                    if (debugPlacement) Debug.Log($"[PopupController] Reparenting text '{textRect.name}' under background '{bgRect.name}'");
                    textRect.SetParent(bgRect, false);
                }

                // Lock anchors/pivot for the text to top-center so we can apply padding easily
                textRect.anchorMin = new Vector2(0.5f, 1f);
                textRect.anchorMax = new Vector2(0.5f, 1f);
                textRect.pivot = new Vector2(0.5f, 1f);

                // Place text inside the bg at padding offset
                textRect.anchoredPosition = new Vector2(0f, -paddingY);

                // Ensure local scale is sane
                textRect.localScale = Vector3.one;
            }

            // Rebuild once more after the text reposition
            LayoutRebuilder.ForceRebuildLayoutImmediate(bgRect);

            // Now ensure the background is fully inside the canvas by clamping left/top with a small margin
            var pc = content.GetComponentInParent<Canvas>();
            if (pc != null)
            {
                var crect = pc.GetComponent<RectTransform>();

                // We only perform the world->canvas clamp if content is direct child of the canvas; otherwise we attempt a best-effort shift on the content
                Vector3[] bWorld = new Vector3[4];
                bgRect.GetWorldCorners(bWorld);
                // Convert bg corners to canvas local space
                Vector2[] bLocal = new Vector2[4];
                for (int i = 0; i < 4; ++i) bLocal[i] = crect.InverseTransformPoint(bWorld[i]);

                float bLeft = Mathf.Min(bLocal[0].x, bLocal[1].x, bLocal[2].x, bLocal[3].x);
                float bRight = Mathf.Max(bLocal[0].x, bLocal[1].x, bLocal[2].x, bLocal[3].x);
                float margin = paddingX + 4f; // keep a small gap from the edge

                float shiftX = 0f;
                if (bLeft < crect.rect.xMin + margin)
                    shiftX = (crect.rect.xMin + margin) - bLeft;
                // Optionally also clamp right edge (in case panel is too wide)
                if (bRight > crect.rect.xMax - margin)
                    shiftX = Mathf.Min(shiftX, (crect.rect.xMax - margin) - bRight);

                if (Mathf.Abs(shiftX) > 0.01f)
                {
                    // If content is direct child of canvas, anchoredPosition is already in canvas-local space
                    if (content.parent == crect)
                    {
                        content.anchoredPosition += new Vector2(shiftX, 0f);
                        if (debugPlacement) Debug.Log($"[PopupController] shifted content by {shiftX} to keep bg inside canvas");
                    }
                    else
                    {
                        // Otherwise convert canvas-local shift into world and then to the content parent's local space
                        Vector3 worldDelta = crect.TransformVector(new Vector3(shiftX, 0f, 0f));
                        Transform parent = content.parent;
                        if (parent != null)
                        {
                            Vector3 parentDelta = parent.InverseTransformVector(worldDelta);
                            content.anchoredPosition += new Vector2(parentDelta.x, 0f);
                            if (debugPlacement) Debug.Log($"[PopupController] shifted content (non-direct) by {parentDelta.x} to keep bg inside canvas");
                        }
                    }

                    // After shifting, rebuild to ensure nothing else reflows unexpectedly
                    LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                }
            }
        }
    }
}
