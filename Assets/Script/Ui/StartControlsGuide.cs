using System.Collections;
using UnityEngine;

public class StartControlsGuide : MonoBehaviour
{
    [Header("Guide Reference")]
    [SerializeField] private CanvasGroup guideCanvasGroup;

    [Header("Timing (Seconds)")]
    [SerializeField] private float showDuration = 6f;
    [SerializeField] private float fadeDuration = 1.2f;

    [Header("Optional Auto Hide on Action")]
    [SerializeField] private bool hideEarlyOnInput = false;

    private bool isFadingOrHidden = false;

    private void Awake()
    {
        if (guideCanvasGroup == null)
        {
            guideCanvasGroup = GetComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        if (guideCanvasGroup == null) return;

        guideCanvasGroup.alpha = 1f;
        guideCanvasGroup.gameObject.SetActive(true);
        StartCoroutine(ShowThenFadeRoutine());
    }

    private void Update()
    {
        if (!hideEarlyOnInput || isFadingOrHidden) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) ||
            Input.GetKeyDown(KeyCode.Q))
        {
            isFadingOrHidden = true;
            StopAllCoroutines();
            StartCoroutine(FadeOutRoutine());
        }
    }

    private IEnumerator ShowThenFadeRoutine()
    {
        yield return new WaitForSecondsRealtime(showDuration);
        isFadingOrHidden = true;
        yield return FadeOutRoutine();
    }

    private IEnumerator FadeOutRoutine()
    {
        if (guideCanvasGroup == null) yield break;

        float startAlpha = guideCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            guideCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
            yield return null;
        }

        guideCanvasGroup.alpha = 0f;
        guideCanvasGroup.gameObject.SetActive(false);
    }
}