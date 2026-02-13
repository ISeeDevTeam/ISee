using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class PopupController : MonoBehaviour
{
    public float visibleTime = 2f;
    public float fadeDuration = 1f;

    CanvasGroup canvasGroup;
    Coroutine fadeRoutine;

    void Awake()
    {
        if (!TryGetComponent(out canvasGroup))
        {
            Debug.LogError($"CanvasGroup missing on {gameObject.name}");
            enabled = false;
            return;
        }

        // Start hidden but active and non-interactable
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Show();
        }
    }

    public void Show()
    {
        // Make visible and interactive
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        fadeRoutine = StartCoroutine(FadeOutRoutine());
    }

    IEnumerator FadeOutRoutine()
    {
        yield return new WaitForSeconds(visibleTime);

        if (fadeDuration <= 0f)
        {
            // Immediate hide
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        fadeRoutine = null;
    }
}
