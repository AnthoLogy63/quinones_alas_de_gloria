using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Lets an options-panel needle be dragged with the mouse through its allowed arc.
/// Audio/configuration code can subscribe to the value later; this component only moves the visual.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Image))]
public sealed class OptionsNeedleMouseUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private float minAngle = -90f;
    [SerializeField] private float maxAngle = 90f;
    [SerializeField] private float angleOffset = 0f;

    private RectTransform needle;
    private Animator animator;
    private bool dragging;
    private float currentAngle;

    private void Awake()
    {
        needle = (RectTransform)transform;
        animator = GetComponent<Animator>();

        Image image = GetComponent<Image>();
        image.raycastTarget = true;

        currentAngle = NormalizeAngle(needle.localEulerAngles.z);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragging = true;

        if (animator != null)
            animator.enabled = false;

        UpdateFromPointer(eventData.position, eventData.pressEventCamera);
        ExecuteEvents.ExecuteHierarchy(transform.parent != null ? transform.parent.gameObject : gameObject,
            eventData, ExecuteEvents.pointerDownHandler);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        UpdateFromPointer(eventData.position, eventData.pressEventCamera);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        dragging = false;
        ExecuteEvents.ExecuteHierarchy(transform.parent != null ? transform.parent.gameObject : gameObject,
            eventData, ExecuteEvents.pointerUpHandler);
    }

    private void UpdateFromPointer(Vector2 screenPosition, Camera eventCamera)
    {
        Vector2 center = RectTransformUtility.WorldToScreenPoint(
            eventCamera,
            needle.TransformPoint(needle.rect.center));

        Vector2 direction = screenPosition - center;
        if (direction.sqrMagnitude < 0.0001f) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f + angleOffset;
        angle = NormalizeAngle(angle);
        currentAngle = Mathf.Clamp(angle, minAngle, maxAngle);
        needle.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        if (angle < -180f) angle += 360f;
        return angle;
    }
}
