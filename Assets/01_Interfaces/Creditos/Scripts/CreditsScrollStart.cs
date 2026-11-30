using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens the credits at their beginning once the text layout is ready.</summary>
[RequireComponent(typeof(ScrollRect))]
public sealed class CreditsScrollStart : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return null;
        var scroll = GetComponent<ScrollRect>();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
    }
}
