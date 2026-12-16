using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Lets an options-panel needle be dragged with the mouse through its allowed arc.
/// Las agujas de música y efectos controlan preferencias persistentes de audio.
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
    private AudioDeMenu audioMenu;
    private bool dragging;
    private float currentAngle;
    private bool esMusica;
    private bool controlaAudio;
    private float ultimoAvisoEfecto = -10f;
    private float ultimoValorEfecto = -1f;

    // En Unity UI, +Z apunta a la izquierda (0 en el dial) y -Z a la derecha (100 en el dial).
    public float Valor => Mathf.InverseLerp(maxAngle, minAngle, currentAngle);
    public void EstablecerValor(float valor)
    {
        AplicarValorVisual(valor);
        if (controlaAudio) AjustesSonido.Establecer(esMusica, Valor);
    }

    private void AplicarValorVisual(float valor)
    {
        currentAngle = Mathf.Lerp(maxAngle, minAngle, Mathf.Clamp01(valor));
        needle.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
    }

    private void Awake()
    {
        needle = (RectTransform)transform;
        animator = GetComponent<Animator>();

        Image image = GetComponent<Image>();
        image.raycastTarget = true;

        currentAngle = NormalizeAngle(needle.localEulerAngles.z);
        esMusica = gameObject.name == "Aguja_Musica";
        controlaAudio = esMusica || gameObject.name == "Aguja_Efectos";
        if (controlaAudio)
        {
            if (animator != null) animator.enabled = false;
            SincronizarConAjustes();
        }
    }

    private void OnEnable()
    {
        if (controlaAudio && needle != null)
            SincronizarConAjustes();
    }

    private void SincronizarConAjustes()
    {
        float guardado = esMusica ? AjustesSonido.Musica : AjustesSonido.Efectos;
        AplicarValorVisual(guardado);
        ultimoValorEfecto = guardado;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragging = true;

        if (animator != null)
            animator.enabled = false;

        UpdateFromPointer(eventData.position, eventData.pressEventCamera);
        ReproducirMuestraEfecto(false);
        ExecuteEvents.ExecuteHierarchy(transform.parent != null ? transform.parent.gameObject : gameObject,
            eventData, ExecuteEvents.pointerDownHandler);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        UpdateFromPointer(eventData.position, eventData.pressEventCamera);
        ReproducirMuestraEfecto(false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        dragging = false;
        if (controlaAudio)
        {
            AjustesSonido.Guardar();
            ReproducirMuestraEfecto(true);
        }
        ExecuteEvents.ExecuteHierarchy(transform.parent != null ? transform.parent.gameObject : gameObject,
            eventData, ExecuteEvents.pointerUpHandler);
    }

    private void ReproducirMuestraEfecto(bool alSoltar)
    {
        if (!controlaAudio || esMusica) return;
        float valor = Valor;
        if (valor <= 0.001f)
        {
            ultimoValorEfecto = valor;
            return;
        }
        if (audioMenu == null) audioMenu = FindFirstObjectByType<AudioDeMenu>();
        if (audioMenu == null) return;

        float ahora = Time.unscaledTime;
        if (alSoltar)
        {
            audioMenu.Confirmar();
            ultimoAvisoEfecto = ahora;
            ultimoValorEfecto = valor;
        }
        else if (ahora - ultimoAvisoEfecto >= 0.14f && Mathf.Abs(valor - ultimoValorEfecto) >= 0.04f)
        {
            audioMenu.Hover();
            ultimoAvisoEfecto = ahora;
            ultimoValorEfecto = valor;
        }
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
        if (controlaAudio) AjustesSonido.Establecer(esMusica, Valor);
    }

    private void OnDisable() { if (controlaAudio) AjustesSonido.Guardar(); }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        if (angle < -180f) angle += 360f;
        return angle;
    }
}
