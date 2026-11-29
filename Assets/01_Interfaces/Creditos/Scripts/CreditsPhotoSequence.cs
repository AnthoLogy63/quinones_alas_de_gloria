using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class CreditsPhotoSequence : MonoBehaviour, IPointerClickHandler
{
    public Image[] photos;
    public float fadeSeconds = 0.55f;

    private int currentIndex;
    private bool isFading;

    private void Start()
    {
        currentIndex = 0;
        isFading = false;

        if (photos == null || photos.Length == 0)
        {
            Debug.LogError("CreditsPhotoSequence necesita al menos una foto.", this);
            return;
        }

        for (int i = 0; i < photos.Length; i++)
        {
            if (photos[i] == null) continue;

            photos[i].gameObject.SetActive(true);
            Color color = photos[i].color;
            color.a = 1f;
            photos[i].color = color;
            photos[i].raycastTarget = false;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            isFading ||
            photos == null ||
            photos.Length < 2 ||
            currentIndex >= photos.Length ||
            photos[currentIndex] == null)
            return;

        if (currentIndex == photos.Length - 1)
            StartCoroutine(RestorePhotoStack());
        else
            StartCoroutine(FadeCurrentPhoto());
    }

    private IEnumerator RestorePhotoStack()
    {
        isFading = true;

        // Keep the last portrait visible beneath the returning photographs.
        for (int i = 0; i < photos.Length - 1; i++)
        {
            if (photos[i] == null) continue;

            Color color = photos[i].color;
            color.a = 0f;
            photos[i].color = color;
            photos[i].gameObject.SetActive(true);
        }

        // Restore from the back of the stack toward the sepia portrait on top.
        for (int i = photos.Length - 2; i >= 0; i--)
        {
            Image photo = photos[i];
            if (photo == null) continue;

            Color color = photo.color;
            float duration = Mathf.Max(0.01f, fadeSeconds);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Clamp01(elapsed / duration);
                photo.color = color;
                yield return null;
            }

            color.a = 1f;
            photo.color = color;
        }

        currentIndex = 0;
        isFading = false;
    }

    private IEnumerator FadeCurrentPhoto()
    {
        isFading = true;
        Image currentPhoto = photos[currentIndex];
        Color startColor = currentPhoto.color;
        float duration = Mathf.Max(0.01f, fadeSeconds);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Color color = startColor;
            color.a = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / duration));
            currentPhoto.color = color;
            yield return null;
        }

        Color hiddenColor = currentPhoto.color;
        hiddenColor.a = 0f;
        currentPhoto.color = hiddenColor;
        currentPhoto.gameObject.SetActive(false);
        currentIndex++;
        isFading = false;
    }
}
