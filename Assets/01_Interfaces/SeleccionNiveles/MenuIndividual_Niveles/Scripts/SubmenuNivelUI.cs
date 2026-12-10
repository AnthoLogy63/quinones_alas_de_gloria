using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Controls the reusable right-side level briefing sheet with slide animation.</summary>
public sealed class SubmenuNivelUI : MonoBehaviour
{
    [Header("Panel y Animación")]
    [SerializeField] private RectTransform panelDeslizable;
    [SerializeField] private CanvasGroup fondoOscuro;
    [SerializeField] private Button botonCerrarFondo;
    [SerializeField] private Vector2 posicionAbierta = new Vector2(-40f, 0f);
    [SerializeField] private Vector2 posicionCerrada = new Vector2(900f, 0f);
    [SerializeField] private Vector2 posicionSalidaIzquierda = new Vector2(-1400f, 0f);
    [SerializeField] private float duracionDeslizamiento = 0.35f;

    [Header("Textos e Imagen")]
    [SerializeField] private TMP_Text tituloNivelText;
    [SerializeField] private TMP_Text historiaText;
    [SerializeField] private Image imagenPreview;
    [SerializeField] private TMP_Text tituloImagenText;
    [SerializeField] private TMP_Text fraseConmemorativaText;
    [SerializeField] private Image[] estrellasImagenes;
    [SerializeField] private Color colorEstrellaActiva = new Color(1f, 0.82f, 0.15f, 1f);
    [SerializeField] private Color colorEstrellaInactiva = new Color(0.25f, 0.25f, 0.25f, 0.45f);

    [Header("Botones")]
    [SerializeField] private Button botonIniciar;
    [SerializeField] private Button botonRegresar;
    [SerializeField] private HangarDoorTransition hangarTransition;

    private NivelData nivelActual;
    private Coroutine animacionActual;

    private void Awake()
    {
        if (fondoOscuro != null)
        {
            fondoOscuro.gameObject.SetActive(true);
        }

        if (panelDeslizable != null)
        {
            panelDeslizable.anchoredPosition = posicionCerrada;
            panelDeslizable.gameObject.SetActive(false);
        }

        if (fondoOscuro != null)
        {
            fondoOscuro.alpha = 0f;
            fondoOscuro.gameObject.SetActive(false);
        }

        if (botonCerrarFondo != null)
        {
            botonCerrarFondo.onClick.AddListener(Cerrar);
        }

        if (botonRegresar != null)
        {
            botonRegresar.onClick.AddListener(Cerrar);
        }

        if (botonIniciar != null)
        {
            botonIniciar.onClick.AddListener(IniciarNivelActual);
        }
    }

    public void AbrirNivel(NivelData datos)
    {
        if (datos == null) return;
        nivelActual = datos;

        if (tituloNivelText != null) tituloNivelText.text = datos.tituloNivel;
        if (historiaText != null)
        {
            historiaText.text = datos.historia;
            LayoutRebuilder.ForceRebuildLayoutImmediate(historiaText.rectTransform);
            var scroll = historiaText.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }
        if (tituloImagenText != null) tituloImagenText.text = datos.tituloImagen;
        if (fraseConmemorativaText != null) fraseConmemorativaText.text = datos.fraseConmemorativa;

        if (imagenPreview != null)
        {
            imagenPreview.sprite = datos.imagenPreview;
            imagenPreview.enabled = datos.imagenPreview != null;
        }

        if (estrellasImagenes != null && estrellasImagenes.Length > 0)
        {
            int estrellas = datos.ObtenerEstrellas();
            for (int i = 0; i < estrellasImagenes.Length; i++)
            {
                if (estrellasImagenes[i] != null)
                {
                    estrellasImagenes[i].color = i < estrellas ? colorEstrellaActiva : colorEstrellaInactiva;
                }
            }
        }

        if (fondoOscuro != null)
        {
            fondoOscuro.gameObject.SetActive(true);
        }

        if (panelDeslizable != null)
        {
            panelDeslizable.anchoredPosition = posicionCerrada;
            panelDeslizable.gameObject.SetActive(true);
            IniciarAnimacion(posicionAbierta, false);
        }
    }

    public void Cerrar()
    {
        if (panelDeslizable == null) return;
        IniciarAnimacion(posicionCerrada, true);
    }

    public void IniciarNivelActual()
    {
        if (nivelActual == null || string.IsNullOrEmpty(nivelActual.nombreEscena)) return;
        if (!Application.CanStreamedLevelBeLoaded(nivelActual.nombreEscena))
        {
            Debug.LogWarning($"La escena '{nivelActual.nombreEscena}' aún no existe o no está en Build Settings.", this);
            return;
        }
        if (hangarTransition != null)
        {
            if (!hangarTransition.gameObject.activeSelf) hangarTransition.gameObject.SetActive(true);
            hangarTransition.transform.SetAsLastSibling();
            hangarTransition.CloseThenLoadScene(nivelActual.nombreEscena);
            return;
        }
        if (animacionActual != null) StopCoroutine(animacionActual);
        animacionActual = StartCoroutine(TransicionYLoadScene(nivelActual.nombreEscena));
    }

    private IEnumerator TransicionYLoadScene(string sceneName)
    {
        if (botonIniciar != null) botonIniciar.interactable = false;
        if (fondoOscuro != null)
        {
            fondoOscuro.gameObject.SetActive(true);
            float startAlpha = fondoOscuro.alpha;
            float elapsed = 0f;
            float dur = 0.35f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fondoOscuro.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / dur);
                yield return null;
            }
            fondoOscuro.alpha = 1f;
        }
        SceneManager.LoadScene(sceneName);
    }

    private void IniciarAnimacion(Vector2 destino, bool desactivarAlTerminar)
    {
        if (animacionActual != null) StopCoroutine(animacionActual);
        animacionActual = StartCoroutine(AnimarDeslizamiento(destino, desactivarAlTerminar));
    }

    private IEnumerator AnimarDeslizamiento(Vector2 destino, bool desactivarAlTerminar)
    {
        Vector2 origen = panelDeslizable.anchoredPosition;
        float alphaOrigen = fondoOscuro != null ? fondoOscuro.alpha : 0f;
        float alphaDestino = desactivarAlTerminar ? 0f : 1f;
        float duracion = Mathf.Max(0.01f, duracionDeslizamiento);
        float elapsed = 0f;

        while (elapsed < durationFallback(duracion))
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duracion);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Ease-out cubic
            panelDeslizable.anchoredPosition = Vector2.LerpUnclamped(origen, destino, eased);
            if (fondoOscuro != null) fondoOscuro.alpha = Mathf.Lerp(alphaOrigen, alphaDestino, t);
            yield return null;
        }

        panelDeslizable.anchoredPosition = destino;
        if (fondoOscuro != null)
        {
            fondoOscuro.alpha = alphaDestino;
            if (desactivarAlTerminar) fondoOscuro.gameObject.SetActive(false);
        }
        if (desactivarAlTerminar)
        {
            panelDeslizable.gameObject.SetActive(false);
        }
        animacionActual = null;
    }

    private static float durationFallback(float d) => d;
}
