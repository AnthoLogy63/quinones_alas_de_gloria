using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Swaps a UI Image sprite while the pointer hovers over it.</summary>
[RequireComponent(typeof(Image))]
public sealed class SpriteHoverSwapUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;

    private Image targetImage;

    private void Awake()
    {
        targetImage = GetComponent<Image>();
        if (targetImage != null && normalSprite == null)
        {
            normalSprite = targetImage.sprite;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (targetImage != null && hoverSprite != null)
        {
            targetImage.sprite = hoverSprite;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (targetImage != null && normalSprite != null)
        {
            targetImage.sprite = normalSprite;
        }
    }

    private void OnDisable()
    {
        if (targetImage != null && normalSprite != null)
        {
            targetImage.sprite = normalSprite;
        }
    }
}
