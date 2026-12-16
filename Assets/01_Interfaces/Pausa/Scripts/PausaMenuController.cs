using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Menu de pausa del juego. Se crea sobre los dos fondos de la escena Pausa.</summary>
[ExecuteAlways]
public sealed class PausaMenuController : MonoBehaviour
{
    static readonly Color Tinta = new Color(0.19f, 0.13f, 0.08f, 1f);
    static readonly Color Crema = new Color(0.97f, 0.91f, 0.74f, 1f);
    static readonly Color Banda = new Color(0.08f, 0.09f, 0.08f, 0.72f);
    Transform menu;
    Font fuente;
    HangarDoorTransition hangarTransition;
    string escenaDeJuego;
    [SerializeField] Sprite puertaIzquierda;
    [SerializeField] Sprite puertaDerecha;

    void OnEnable()
    {
        CargarFuente();
        Transform existente = transform.Find("Menu_Pausa_Editable");
        if (existente != null) menu = existente;
        else MostrarPrincipal();
    }

    void Awake()
    {
        HudDeJuego hudActual = FindFirstObjectByType<HudDeJuego>();
        if (hudActual != null) escenaDeJuego = hudActual.gameObject.scene.path;
        if (string.IsNullOrEmpty(escenaDeJuego)) escenaDeJuego = SceneManager.GetActiveScene().path;
        if (Application.isPlaying) Time.timeScale = 0f;
        CargarFuente();
        Transform existente = transform.Find("Menu_Pausa_Editable");
        if (existente != null)
        {
            menu = existente;
            ConectarBotonesExistentes();
        }
        else MostrarPrincipal();
        if (Application.isPlaying) CrearTransicionHangar();
    }

    void CargarFuente()
    {
        if (fuente != null) return;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    void OnDestroy()
    {
        if (Application.isPlaying && Time.timeScale == 0f) Time.timeScale = 1f;
    }

    void Limpiar()
    {
        if (menu != null)
        {
            if (Application.isPlaying) Destroy(menu.gameObject);
            else DestroyImmediate(menu.gameObject);
        }
        var go = new GameObject("Menu_Pausa_Editable", typeof(RectTransform));
        menu = go.transform;
        menu.SetParent(transform, false);
        var rt = (RectTransform)menu;
        rt.anchorMin = new Vector2(0.03f, 0.5f); rt.anchorMax = new Vector2(0.03f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = new Vector2(1095.2756f, -41.089676f);
        rt.sizeDelta = new Vector2(614.4685f, 694.2695f);
    }

    void MostrarPrincipal()
    {
        Limpiar();
        Texto("PAUSA", 58, 0, 270, TextAnchor.MiddleLeft, Tinta, true);
        string[] opciones = { "CONTINUAR", "REINICIAR MISIÓN", "CONFIGURACIÓN", "VOLVER AL MENÚ PRINCIPAL", "SALIR DEL JUEGO" };
        for (int i = 0; i < opciones.Length; i++)
        {
            int indice = i;
            Boton((i + 1).ToString("00") + "   " + opciones[i], 34, 0, 150 - i * 76, () => Elegir(indice));
        }
    }

    void ConectarBotonesExistentes()
    {
        if (!Application.isPlaying || menu == null) return;
        foreach (Button button in menu.GetComponentsInChildren<Button>(true))
        {
            string nombre = button.gameObject.name;
            button.onClick.RemoveAllListeners();
            if (nombre.StartsWith("Opcion_01")) button.onClick.AddListener(() => Elegir(0));
            else if (nombre.StartsWith("Opcion_02")) button.onClick.AddListener(() => Elegir(1));
            else if (nombre.StartsWith("Opcion_03")) button.onClick.AddListener(() => Elegir(2));
            else if (nombre.StartsWith("Opcion_04")) button.onClick.AddListener(() => Elegir(3));
            else if (nombre.StartsWith("Opcion_05")) button.onClick.AddListener(() => Elegir(4));
        }
    }

    void Elegir(int indice)
    {
        if (indice == 0) Reanudar();
        else if (indice == 1) Confirmar("¿REINICIAR MISIÓN?", ReiniciarMision);
        else if (indice == 2) IrAConfiguracion();
        else if (indice == 3) Confirmar("¿VOLVER AL MENÚ PRINCIPAL?", VolverAlMenuPrincipal);
        else Confirmar("¿SALIR DEL JUEGO?", Application.Quit);
    }

    void VolverAlMenuPrincipal()
    {
        if (hangarTransition != null)
        {
            hangarTransition.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            hangarTransition.CloseThenLoadScene("MenuPrincipal");
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MenuPrincipal");
        }
    }

    void IrAConfiguracion()
    {
        if (hangarTransition != null)
        {
            hangarTransition.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            SceneManager.sceneLoaded += ElevarConfiguracionSobrePausa;
            hangarTransition.CloseThenLoadSceneAdditive("Configuracion");
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Configuracion");
        }
    }

    void ElevarConfiguracionSobrePausa(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "Configuracion") return;
        SceneManager.sceneLoaded -= ElevarConfiguracionSobrePausa;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Canvas canvas in raiz.GetComponentsInChildren<Canvas>(true))
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 200;
            }
        }
    }

    public void PrepararRegresoDesdeConfiguracion()
    {
        if (hangarTransition != null) hangarTransition.AbrirConAnimacion(hangarTransition.closeSeconds);
        Time.timeScale = 0f;
    }

    void ReiniciarMision()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(string.IsNullOrEmpty(escenaDeJuego) ? SceneManager.GetActiveScene().path : escenaDeJuego);
    }

    void MostrarConfiguracion()
    {
        Limpiar();
        Texto("CONFIGURACIÓN", 48, 0, 270, TextAnchor.MiddleLeft, Tinta, true);
        Boton("01   AUDIO: " + (AudioListener.pause ? "SILENCIADO" : "ACTIVADO"), 32, 0, 120, () => { AudioListener.pause = !AudioListener.pause; MostrarConfiguracion(); });
        Boton("02   GRÁFICOS: NIVEL " + (QualitySettings.GetQualityLevel() + 1), 32, 0, 45, () => { if (QualitySettings.names.Length > 0) QualitySettings.IncreaseLevel(); MostrarConfiguracion(); });
        Boton("03   CONTROLES", 32, 0, -30, () => Confirmar("MOVER: TECLAS / RATÓN    |    ESC: VOLVER", MostrarConfiguracion, false));
        Boton("VOLVER", 32, 0, -150, MostrarPrincipal);
    }

    void Confirmar(string pregunta, UnityEngine.Events.UnityAction aceptar, bool cancelar = true)
    {
        Limpiar(); Texto(pregunta, 38, 0, 170, TextAnchor.MiddleLeft, Tinta, true);
        Boton("CONFIRMAR", 32, 0, 40, aceptar);
        if (cancelar) Boton("CANCELAR", 32, 0, -40, MostrarPrincipal);
    }

    void Reanudar()
    {
        Time.timeScale = 1f;
        var hud = FindFirstObjectByType<HudDeJuego>();
        if (hud != null) hud.NotificarPausaCerrada();
        SceneManager.UnloadSceneAsync(gameObject.scene);
    }

    void Texto(string contenido, int tamano, float x, float y, TextAnchor alineacion, Color color, bool negrita)
    {
        var go = new GameObject("Texto_" + contenido, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(menu, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 0.5f); rt.sizeDelta = new Vector2(-20, 70); rt.anchoredPosition = new Vector2(x, y);
        var t = go.GetComponent<Text>(); t.text = contenido; t.font = fuente; t.fontSize = tamano; t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal; t.alignment = alineacion; t.color = color; t.raycastTarget = false;
    }

    void Boton(string contenido, int tamano, float x, float y, UnityEngine.Events.UnityAction accion)
    {
        var go = new GameObject("Opcion_" + contenido, typeof(RectTransform), typeof(Image), typeof(Button), typeof(PausaMenuOption));
        go.transform.SetParent(menu, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 0.5f); rt.sizeDelta = new Vector2(0, 62); rt.anchoredPosition = new Vector2(x, y);
        var image = go.GetComponent<Image>(); image.color = new Color(1, 1, 1, 0); image.raycastTarget = true;
        var button = go.GetComponent<Button>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(accion);
        var banda = new GameObject("Banda_Hover", typeof(RectTransform), typeof(Image)); banda.transform.SetParent(go.transform, false); var br = (RectTransform)banda.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero; banda.GetComponent<Image>().color = Banda; banda.SetActive(false);
        var label = new GameObject("Texto", typeof(RectTransform), typeof(Text)); label.transform.SetParent(go.transform, false); var lr = (RectTransform)label.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(18, 0); lr.offsetMax = Vector2.zero; var text = label.GetComponent<Text>(); text.text = contenido; text.font = fuente; text.fontSize = tamano; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleLeft; text.color = Tinta; text.raycastTarget = false;
        var hover = go.GetComponent<PausaMenuOption>(); hover.band = banda.GetComponent<Image>(); hover.text = text;
    }

    void CrearTransicionHangar()
    {
        Transform existente = transform.Find("00_Transicion_Hangar");
        if (existente != null)
        {
            hangarTransition = existente.GetComponent<HangarDoorTransition>();
            if (hangarTransition != null) hangarTransition.abrirAlIniciar = false;
            return;
        }

        var root = new GameObject("00_Transicion_Hangar", typeof(RectTransform), typeof(HangarDoorTransition));
        root.transform.SetParent(transform, false);
        var rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one; rootRect.offsetMin = Vector2.zero; rootRect.offsetMax = Vector2.zero;
        RectTransform left = CrearPuerta(root.transform, "Puerta_Izquierda", true, puertaIzquierda);
        RectTransform right = CrearPuerta(root.transform, "Puerta_Derecha", false, puertaDerecha);
        hangarTransition = root.GetComponent<HangarDoorTransition>();
        hangarTransition.abrirAlIniciar = false;
        hangarTransition.leftDoor = left; hangarTransition.rightDoor = right;
        hangarTransition.leftImage = left.GetComponent<Image>(); hangarTransition.rightImage = right.GetComponent<Image>();
    }

    RectTransform CrearPuerta(Transform padre, string nombre, bool izquierda, Sprite sprite)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = izquierda ? new Vector2(0f, 0f) : new Vector2(0.5f, 0f);
        rt.anchorMax = izquierda ? new Vector2(0.5f, 1f) : new Vector2(1f, 1f);
        rt.pivot = izquierda ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
        return rt;
    }
}

sealed class PausaMenuOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public Image band; public Text text;
    Coroutine fade;
    static readonly Color TintaNormal = new Color(0.19f, 0.13f, 0.08f, 1f);
    static readonly Color CremaHover = new Color(0.97f, 0.91f, 0.74f, 1f);
    static readonly Color BandaHover = new Color(0.08f, 0.09f, 0.08f, 0.72f);
    public void OnPointerEnter(PointerEventData e) { Set(true); }
    public void OnPointerExit(PointerEventData e) { Set(false); }
    public void OnSelect(BaseEventData e) { Set(true); }
    public void OnDeselect(BaseEventData e) { Set(false); }
    void Awake()
    {
        if (band == null) band = transform.Find("Banda_Hover")?.GetComponent<Image>();
        if (text == null) text = transform.Find("Texto")?.GetComponent<Text>();
        if (band != null) { band.raycastTarget = false; band.color = new Color(BandaHover.r, BandaHover.g, BandaHover.b, 0f); band.gameObject.SetActive(false); }
        if (text != null) text.color = TintaNormal;
    }
    void Set(bool activo)
    {
        if (band == null || text == null) Awake();
        if (!Application.isPlaying)
        {
            if (band != null) band.gameObject.SetActive(activo);
            if (text != null) text.color = activo ? CremaHover : TintaNormal;
            return;
        }
        if (fade != null) StopCoroutine(fade);
        if (activo && band != null) band.gameObject.SetActive(true);
        fade = StartCoroutine(Animar(activo));
    }
    IEnumerator Animar(bool activo)
    {
        float inicio = band != null ? band.color.a : 0f;
        float final = activo ? 0.72f : 0f;
        Color textoInicio = text != null ? text.color : TintaNormal;
        Color textoFinal = activo ? CremaHover : TintaNormal;
        float transcurrido = 0f;
        while (transcurrido < 0.18f)
        {
            transcurrido += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, transcurrido / 0.18f);
            if (band != null) band.color = new Color(BandaHover.r, BandaHover.g, BandaHover.b, Mathf.Lerp(inicio, final, t));
            if (text != null) text.color = Color.Lerp(textoInicio, textoFinal, t);
            yield return null;
        }
        if (band != null)
        {
            band.color = new Color(BandaHover.r, BandaHover.g, BandaHover.b, final);
            if (!activo) band.gameObject.SetActive(false);
        }
        if (text != null) text.color = textoFinal;
        fade = null;
    }
}
