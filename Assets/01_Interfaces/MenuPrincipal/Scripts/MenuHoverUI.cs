using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Displays the matching hover artwork and a smoothly fading bottom subtitle while the pointer rests on an item.</summary>
public sealed class MenuHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private GameObject hoverVisual;
    [SerializeField] private AudioDeMenu audioMenu;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private CanvasGroup subtitleCanvasGroup;
    [SerializeField] private HangarDoorTransition hangarTransition;
    [SerializeField] private float fadeDuration = 0.2f;
    [TextArea]
    [SerializeField] private string hoverSubtitle;

    private static MenuHoverUI activeSubtitleOwner;
    private static MonoBehaviour activeFadeRunner;
    private static Coroutine activeFadeCoroutine;

    public void SetHoverVisual(GameObject visual) { hoverVisual = visual; if (hoverVisual != null) hoverVisual.SetActive(false); }
    public void SetAudio(AudioDeMenu audio) { audioMenu = audio; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hangarTransition != null && !hangarTransition.IsReady) return;
        if (hoverVisual != null) hoverVisual.SetActive(true);
        if (audioMenu != null) audioMenu.Hover();
        if (subtitleText != null && !string.IsNullOrEmpty(hoverSubtitle))
        {
            activeSubtitleOwner = this;
            subtitleText.text = hoverSubtitle;
            FadeSubtitle(1f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hoverVisual != null) hoverVisual.SetActive(false);
        if (activeSubtitleOwner != this) return;
        activeSubtitleOwner = null;
        if (subtitleCanvasGroup != null)
        {
            FadeSubtitle(0f);
        }
        else if (subtitleText != null)
        {
            subtitleText.text = string.Empty;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (hangarTransition != null && !hangarTransition.IsReady) return;
        if (eventData.button == PointerEventData.InputButton.Left && audioMenu != null) audioMenu.Click();
    }

    private void FadeSubtitle(float targetAlpha)
    {
        if (subtitleCanvasGroup == null) return;
        if (!subtitleCanvasGroup.gameObject.activeSelf) subtitleCanvasGroup.gameObject.SetActive(true);
        if (activeFadeCoroutine != null && activeFadeRunner != null)
        {
            activeFadeRunner.StopCoroutine(activeFadeCoroutine);
        }
        activeFadeRunner = this;
        activeFadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = subtitleCanvasGroup.alpha;
        float duration = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            subtitleCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }
        subtitleCanvasGroup.alpha = targetAlpha;
        if (Mathf.Approximately(targetAlpha, 0f) && activeSubtitleOwner == null && subtitleText != null)
        {
            subtitleText.text = string.Empty;
        }
        activeFadeCoroutine = null;
        activeFadeRunner = null;
    }
}
