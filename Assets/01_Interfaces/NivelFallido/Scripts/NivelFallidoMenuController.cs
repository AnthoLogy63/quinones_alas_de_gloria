using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Overlay de derrota con la misma estética interactiva del menú de pausa.</summary>
[ExecuteAlways]
public sealed class NivelFallidoMenuController : MonoBehaviour
{
    static readonly Color Tinta = new Color(0.19f, 0.13f, 0.08f, 1f);
    static readonly Color Banda = new Color(0.08f, 0.09f, 0.08f, 0.72f);
    Transform menu;
    Font fuente;
    string escenaDeJuego;

    void OnEnable()
    {
        CargarFuente();
        Transform existente = transform.Find("Menu_NivelFallido_Editable");
        if (existente != null) menu = existente;
        else MostrarMenu();
    }

    void Awake()
    {
        HudDeJuego hud = FindFirstObjectByType<HudDeJuego>();
        if (hud != null) escenaDeJuego = hud.gameObject.scene.path;
        if (string.IsNullOrEmpty(escenaDeJuego)) escenaDeJuego = SceneManager.GetActiveScene().path;
        if (Application.isPlaying) Time.timeScale = 0f;
        CargarFuente();
        Transform existente = transform.Find("Menu_NivelFallido_Editable");
        if (existente != null) menu = existente;
        else MostrarMenu();
        if (Application.isPlaying)
        {
            CanvasGroup aparicion = GetComponent<CanvasGroup>();
            if (aparicion == null) aparicion = gameObject.AddComponent<CanvasGroup>();
            aparicion.alpha = 0f;
            aparicion.interactable = false;
            aparicion.blocksRaycasts = false;
            StartCoroutine(AparecerProgresivamente(aparicion));
        }
    }

    IEnumerator AparecerProgresivamente(CanvasGroup grupo)
    {
        const float duracion = 0.85f;
        float transcurrido = 0f;
        while (transcurrido < duracion)
        {
            transcurrido += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(transcurrido / duracion);
            grupo.alpha = t * t * (3f - 2f * t);
            yield return null;
        }
        grupo.alpha = 1f;
        grupo.interactable = true;
        grupo.blocksRaycasts = true;
    }

    void CargarFuente()
    {
        if (fuente != null) return;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    void OnDestroy()
    {
        if (Application.isPlaying) Time.timeScale = 1f;
    }

    void Limpiar()
    {
        if (menu != null)
        {
            if (Application.isPlaying) Destroy(menu.gameObject);
            else DestroyImmediate(menu.gameObject);
        }
        var go = new GameObject("Menu_NivelFallido_Editable", typeof(RectTransform));
        menu = go.transform;
        menu.SetParent(transform, false);
        var rt = (RectTransform)menu;
        rt.anchorMin = new Vector2(0.03f, 0.5f); rt.anchorMax = new Vector2(0.03f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = new Vector2(1095.2756f, -41.089676f);
        rt.sizeDelta = new Vector2(614.4685f, 694.2695f);
    }

    void MostrarMenu()
    {
        Limpiar();
        Texto("MISIÓN FALLIDA", 48, 0, 250, TextAnchor.MiddleLeft, Tinta, true);
        Texto("EL VUELO HA TERMINADO", 25, 0, 190, TextAnchor.MiddleLeft, Tinta, false);
        Boton("01   REINTENTAR MISIÓN", 31, 0, 95, () => Confirmar("¿REINTENTAR MISIÓN?", Reintentar));
        Boton("02   VOLVER AL MENÚ PRINCIPAL", 31, 0, 20, () => Confirmar("¿VOLVER AL MENÚ PRINCIPAL?", VolverAlMenu));
        Boton("03   SALIR DEL JUEGO", 31, 0, -55, () => Confirmar("¿SALIR DEL JUEGO?", Salir));
    }

    void Confirmar(string pregunta, UnityEngine.Events.UnityAction aceptar)
    {
        Limpiar();
        Texto(pregunta, 36, 0, 150, TextAnchor.MiddleLeft, Tinta, true);
        Boton("CONFIRMAR", 31, 0, 40, aceptar);
        Boton("CANCELAR", 31, 0, -40, MostrarMenu);
    }

    void Reintentar()
    {
        string escena = string.IsNullOrEmpty(escenaDeJuego) ? SceneManager.GetActiveScene().path : escenaDeJuego;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escena);
    }

    void VolverAlMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MenuPrincipal");
    }

    void Salir()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Texto(string contenido, int tamano, float x, float y, TextAnchor alineacion, Color color, bool negrita)
    {
        var go = new GameObject("Texto_" + contenido, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(menu, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(-20, 64); rt.anchoredPosition = new Vector2(x, y);
        var t = go.GetComponent<Text>();
        t.text = contenido; t.font = fuente; t.fontSize = tamano; t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = alineacion; t.color = color; t.raycastTarget = false;
    }

    void Boton(string contenido, int tamano, float x, float y, UnityEngine.Events.UnityAction accion)
    {
        var go = new GameObject("Opcion_" + contenido, typeof(RectTransform), typeof(Image), typeof(Button), typeof(PausaMenuOption));
        go.transform.SetParent(menu, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(0, 62); rt.anchoredPosition = new Vector2(x, y);
        var image = go.GetComponent<Image>(); image.color = new Color(1, 1, 1, 0); image.raycastTarget = true;
        var button = go.GetComponent<Button>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(accion);
        var banda = new GameObject("Banda_Hover", typeof(RectTransform), typeof(Image));
        banda.transform.SetParent(go.transform, false);
        var br = (RectTransform)banda.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
        var bandaImage = banda.GetComponent<Image>(); bandaImage.color = Banda; bandaImage.raycastTarget = false; banda.SetActive(false);
        var label = new GameObject("Texto", typeof(RectTransform), typeof(Text)); label.transform.SetParent(go.transform, false);
        var lr = (RectTransform)label.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(18, 0); lr.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>(); text.text = contenido; text.font = fuente; text.fontSize = tamano; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleLeft; text.color = Tinta; text.raycastTarget = false;
        var hover = go.GetComponent<PausaMenuOption>(); hover.band = bandaImage; hover.text = text;
    }

}
