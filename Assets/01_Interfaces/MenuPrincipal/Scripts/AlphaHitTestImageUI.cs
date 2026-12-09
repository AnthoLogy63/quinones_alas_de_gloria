using UnityEngine;
using UnityEngine.UI;

/// <summary>Ignores transparent pixels on a UI Image when raycasting for hover and clicks.</summary>
[RequireComponent(typeof(Image))]
public sealed class AlphaHitTestImageUI : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float alphaThreshold = 0.1f;

    private void Awake()
    {
        var image = GetComponent<Image>();
        if (image != null)
        {
            image.alphaHitTestMinimumThreshold = alphaThreshold;
        }
    }
}
