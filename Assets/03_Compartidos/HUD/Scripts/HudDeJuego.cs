using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HUD de juego con estética de cabina de avión de época (latón, verde oliva, pergamino).
/// Se construye solo, sin sprites: basta con añadir este componente a un objeto del nivel.
/// Lee todo de <see cref="EventosDeJuego"/> y de la nave, así que sirve para cualquier nivel.
///
/// Muestra: combustible, potencia, puntaje y casco (colisiones), velocidad, altura, horizonte
/// artificial, avance hacia la meta, estado del motor y de la gravedad, avisos (pérdida,
/// combustible bajo), avisos flotantes, destello al recibir daño, pausa y pantalla de resultado.
/// Teclas: Esc pausa/reanuda, R reinicia, M vuelve al menú, Enter/N siguiente nivel.
/// </summary>
[DisallowMultipleComponent]
public class HudDeJuego : MonoBehaviour
{
    public static bool PantallaDiarioActiva { get; private set; }

    [Header("Opciones")]
    public string escenaMenu = "MenuPrincipal";
    [Tooltip("Escena overlay que se carga al pausar dentro de un nivel.")]
    public string escenaPausa = "Pausa";
    [Tooltip("Escena overlay que se carga al perder una misión.")]
    public string escenaNivelFallido = "NivelFallido";
    [Tooltip("Pantalla del diario que se muestra al completar un nivel.")]
    public string escenaCargaSiguienteNivel = "PantallaCargaSiguienteNivel";
    [Tooltip("Segundos que se muestra la ayuda de controles al empezar (0 = no mostrar).")]
    public float segundosDeAyuda = 14f;
    [Tooltip("Segundos de espera antes de mostrar la pantalla de resultado.")]
    public float retrasoResultado = 0.9f;
    [Tooltip("Espera tras agotar la vida antes de abrir el menú de derrota.")]
    public float retrasoDerrota = 2f;

    // ---------------------------------------------------------------- paleta
    static readonly Color Oliva = new Color(0.11f, 0.14f, 0.08f, 0.86f);
    static readonly Color OlivaClaro = new Color(0.20f, 0.25f, 0.13f, 1f);
    static readonly Color Laton = new Color(0.80f, 0.60f, 0.26f, 1f);
    static readonly Color LatonOscuro = new Color(0.42f, 0.30f, 0.12f, 1f);
    static readonly Color Crema = new Color(0.97f, 0.91f, 0.74f, 1f);
    static readonly Color Ambar = new Color(0.98f, 0.74f, 0.22f, 1f);
    static readonly Color Rojo = new Color(0.88f, 0.26f, 0.20f, 1f);
    static readonly Color Cian = new Color(0.45f, 0.88f, 0.95f, 1f);
    static readonly Color Verde = new Color(0.55f, 0.80f, 0.35f, 1f);
    static readonly Color Pergamino = new Color(0.93f, 0.84f, 0.62f, 1f);
    static readonly Color Cuero = new Color(0.45f, 0.26f, 0.11f, 1f);
    static readonly Color Tinta = new Color(0.22f, 0.13f, 0.06f, 1f);

    // ---------------------------------------------------------------- datos
    private NaveJugador nave;
    private ControlDeNave control;
    private PlataformaDeLlegada meta;
    private float xInicio, yInicio;

    private float combustible, capacidad = 1f, combustibleMostrado;
    private bool combustibleRecibido;
    private float puntaje = 100f;
    private int puntos;
    private float puntosMostrados;
    private int colisiones, colisionesMax = 5;
    private float alturaBase = 1.4f;
    private float giroHorizonte;

    // ---------------------------------------------------------------- UI
    private Font fuente;
    private Sprite spPanel, spBarra, spCirculo, spAro, spPergamino, spViñeta, spCristal;
    private Sprite spEstrella;
    private Sprite spPlaca, spTecla, spCuero, spPuntadaH, spPuntadaV, spBrillo, spTriangulo;
    private RectTransform raiz;

    private RectTransform barraCombustible, barraPotencia, rellenoProgreso, marcadorProgreso, horizonte, rotadorHorizonte;
    private Image rellenoCombustible, rellenoPotencia, destello;
    private Text txtCombustible, txtPotencia, txtPuntaje, txtVelocidad, txtAltura, txtCabeceo;
    private Text txtAviso, txtMeta, txtPorcentaje, txtCombo, txtMandos;
    private GameObject panelCombo;
    private GameObject filaEstrellas;
    private Image[] estrellasResultado;
    private int estrellasGanadas;
    private float inicioEstrellas = -1f;
    private Image[] medallas;
    private Text txtMedallas;
    private int medallasRecogidas, medallasTotal;
    private float pulsoMedalla = -1f;
    private RectTransform rellenoCombo;
    private GameObject panelAyuda, sugerenciaAyuda;
    private CanvasGroup grupoAyuda;
    private float finAyuda;
    private RectTransform agujaLarga, agujaCorta;
    private float alturaMostrada;
    private readonly List<Image> remaches = new List<Image>();
    private readonly List<Image> pastillasCasco = new List<Image>();
    private GameObject panelProgreso, capaPausa, capaResultado;
    private Text txtResultadoTitulo, txtResultadoCuerpo, txtResultadoTeclas, txtPausaTeclas;

    private struct Aviso { public string texto; public Color color; public float fin; }
    private readonly List<Aviso> avisos = new List<Aviso>();
    private Text[] lineasAviso;

    private bool pausado;
    private bool pausaSceneLoaded;
    private bool falloSceneLoaded;
    private bool derrotaPendiente;
    private bool nivelCompletado;
    private bool transicionCargaIniciada;
    private bool transicionCargaActiva;
    private RectTransform heliceCarga;
    private CanvasGroup grupoCarga;
    private float tiempoResultado = -1f;
    private float tiempoInicio;
    private float brilloDestello;
    private EstadoNivel ultimoEstado = EstadoNivel.Preparando;

    // =================================================================== ciclo de vida
    void Awake()
    {
        fuente = Font.CreateDynamicFontFromOSFont(
            new[] { "Rockwell", "Bahnschrift", "Georgia", "Segoe UI", "Arial" }, 32);
        if (fuente == null)
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        CrearSprites();
        CrearCanvas();
        ConstruirPuntajeYCasco();
        ConstruirProgreso();
        ConstruirAvisoCentral();
        ConstruirCombo();
        ConstruirMedallas();
        ConstruirCombustibleYPotencia();
        ConstruirInstrumentos();
        ConstruirAvisosFlotantes();
        ConstruirAyuda();
        ConstruirCapas();
    }

    void OnEnable()
    {
        EventosDeJuego.CombustibleCambiado += AlCambiarCombustible;
        EventosDeJuego.PuntajeCambiado += AlCambiarPuntaje;
        EventosDeJuego.ColisionesCambiadas += AlCambiarColisiones;
        EventosDeJuego.NivelCompletado += AlCompletar;
        EventosDeJuego.NivelFallido += AlFallar;
        EventosDeJuego.EnemigoDestruido += AlDestruirEnemigo;
        EventosDeJuego.GravedadInvertidaCambiada += AlInvertirGravedad;
        EventosDeJuego.PuntosCambiados += AlCambiarPuntos;
        EventosDeJuego.PuntosGanados += AlGanarPuntos;
        EventosDeJuego.AcrobaciaRechazada += AlRechazarAcrobacia;
        EventosDeJuego.ColeccionablesCambiados += AlCambiarMedallas;
    }

    void OnDisable()
    {
        EventosDeJuego.CombustibleCambiado -= AlCambiarCombustible;
        EventosDeJuego.PuntajeCambiado -= AlCambiarPuntaje;
        EventosDeJuego.ColisionesCambiadas -= AlCambiarColisiones;
        EventosDeJuego.NivelCompletado -= AlCompletar;
        EventosDeJuego.NivelFallido -= AlFallar;
        EventosDeJuego.EnemigoDestruido -= AlDestruirEnemigo;
        EventosDeJuego.GravedadInvertidaCambiada -= AlInvertirGravedad;
        EventosDeJuego.PuntosCambiados -= AlCambiarPuntos;
        EventosDeJuego.PuntosGanados -= AlGanarPuntos;
        EventosDeJuego.AcrobaciaRechazada -= AlRechazarAcrobacia;
        EventosDeJuego.ColeccionablesCambiados -= AlCambiarMedallas;
        if (pausado)
            Time.timeScale = 1f;
        CerrarEscenaPausa();
        CerrarEscenaNivelFallido();
    }

    void Start()
    {
        nave = FindFirstObjectByType<NaveJugador>();
        if (nave != null)
        {
            control = nave.Control;
            xInicio = nave.transform.position.x;
            yInicio = nave.transform.position.y;
        }

        meta = FindFirstObjectByType<PlataformaDeLlegada>();
        panelProgreso.SetActive(meta != null);
        tiempoInicio = Time.unscaledTime;
        finAyuda = segundosDeAyuda > 0f ? tiempoInicio + segundosDeAyuda : 0f;
        RefrescarCasco();
    }

    // =================================================================== eventos
    void AlCambiarCombustible(float actual, float max)
    {
        float anterior = combustible;
        combustible = actual;
        if (!combustibleRecibido)
        {
            combustibleRecibido = true;
            combustibleMostrado = actual;
            capacidad = Mathf.Max(1f, actual);
        }
        capacidad = Mathf.Max(capacidad, actual);

        if (actual - anterior > 0.4f)
            MostrarAviso($"+{actual - anterior:0.#} COMBUSTIBLE", Ambar);
    }

    void AlCambiarPuntaje(float valor) { puntaje = valor; }

    void AlCambiarColisiones(int actuales, int maximo)
    {
        if (actuales > colisiones)
        {
            brilloDestello = 1f;
            MostrarAviso("¡IMPACTO!  CASCO DAÑADO", Rojo);
        }
        colisiones = actuales;
        colisionesMax = Mathf.Max(1, maximo);
        RefrescarCasco();
    }

    void AlDestruirEnemigo(GameObject enemigo) { MostrarAviso("ENEMIGO DERRIBADO", Verde); }

    void AlInvertirGravedad(bool invertida)
    {
        MostrarAviso(invertida ? "GRAVEDAD INVERTIDA" : "GRAVEDAD NORMAL", Cian);
        if (invertida && control != null && control.MandosInvertidos)
            MostrarAviso("¡MANDOS INVERTIDOS!", Ambar);
    }

    void AlCambiarPuntos(int total) { puntos = total; }

    void AlGanarPuntos(string concepto, int ganados, int combo)
    {
        string multiplicador = combo > 1 ? "   COMBO ×" + combo : "";
        MostrarAviso($"{concepto}   +{ganados}{multiplicador}", combo > 1 ? Ambar : Cian);
    }

    void AlRechazarAcrobacia(string motivo) { MostrarAviso(motivo, Rojo); }

    void AlCambiarMedallas(int recogidas, int total)
    {
        if (recogidas > medallasRecogidas)
            pulsoMedalla = Time.unscaledTime;
        medallasRecogidas = recogidas;
        medallasTotal = total;
    }

    void AlCompletar(ResultadoNivel r)
    {
        derrotaPendiente = false;
        nivelCompletado = true;
        tiempoResultado = Time.unscaledTime + retrasoResultado;
        txtResultadoTitulo.text = "¡MISIÓN CUMPLIDA!";
        txtResultadoTitulo.color = Tinta;
        txtResultadoCuerpo.text =
            $"Puntos:  {r.puntos:N0}\n" +
            $"Medallas:  {r.coleccionables} de {r.coleccionablesTotal}\n" +
            $"Integridad del avión:  {r.puntaje:0}%\n" +
            $"Impactos recibidos:  {r.colisiones} de {colisionesMax}\n" +
            $"Combustible sobrante:  {r.combustibleSobrante:0.0}";
        txtResultadoTeclas.text = "[ Enter ] Siguiente nivel     [ R ] Repetir     [ M ] Menú";
        estrellasGanadas = r.estrellas;
        filaEstrellas.SetActive(true);
    }


    private IEnumerator MostrarDiarioYAvanzarNivel()
    {
        transicionCargaActiva = true;
        PantallaDiarioActiva = true;
        Time.timeScale = 0f;
        AsyncOperation carga = SceneManager.LoadSceneAsync(escenaCargaSiguienteNivel, LoadSceneMode.Additive);
        if (carga == null)
        {
            Debug.LogError("No se pudo cargar la pantalla del diario: " + escenaCargaSiguienteNivel);
            transicionCargaActiva = false;
            PantallaDiarioActiva = false;
            Time.timeScale = 1f;
            yield break;
        }
        while (!carga.isDone) yield return null;
        Scene escenaCarga = SceneManager.GetSceneByName(escenaCargaSiguienteNivel);
        GameObject raizCarga = null;
        foreach (GameObject raizEscena in escenaCarga.GetRootGameObjects())
            if (raizEscena.name == escenaCargaSiguienteNivel) { raizCarga = raizEscena; break; }
        if (raizCarga == null)
        {
            Debug.LogError("La escena del diario no tiene su Canvas principal.");
            SceneManager.UnloadSceneAsync(escenaCargaSiguienteNivel);
            transicionCargaActiva = false;
            PantallaDiarioActiva = false;
            Time.timeScale = 1f;
            yield break;
        }
        Text encabezado = raizCarga.transform.Find("EncabezadoDiario").GetComponent<Text>();
        Text titulo = raizCarga.transform.Find("TituloNivel").GetComponent<Text>();
        Text texto = raizCarga.transform.Find("TextoDiario").GetComponent<Text>();
        heliceCarga = raizCarga.transform.Find("HeliceCarga").GetComponent<RectTransform>();
        grupoCarga = raizCarga.GetComponent<CanvasGroup>();
        GameObject continuarGo = new GameObject("TextoContinuar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        continuarGo.transform.SetParent(raizCarga.transform, false);
        RectTransform continuarRect = continuarGo.GetComponent<RectTransform>();
        continuarRect.anchorMin = Vector2.zero;
        continuarRect.anchorMax = Vector2.zero;
        continuarRect.pivot = Vector2.zero;
        continuarRect.anchoredPosition = new Vector2(90f, 75f);
        continuarRect.sizeDelta = new Vector2(720f, 54f);
        Text textoContinuar = continuarGo.GetComponent<Text>();
        textoContinuar.font = texto.font;
        textoContinuar.fontSize = 24;
        textoContinuar.fontStyle = FontStyle.Bold;
        textoContinuar.color = Color.white;
        textoContinuar.alignment = TextAnchor.MiddleLeft;
        textoContinuar.horizontalOverflow = HorizontalWrapMode.Wrap;
        textoContinuar.verticalOverflow = VerticalWrapMode.Overflow;
        textoContinuar.text = "PRESIONA CUALQUIER TECLA PARA CONTINUAR";
        textoContinuar.raycastTarget = false;
        Outline bordeContinuar = continuarGo.AddComponent<Outline>();
        bordeContinuar.effectColor = new Color(0f, 0f, 0f, 0.85f);
        bordeContinuar.effectDistance = new Vector2(2f, -2f);
        string[] titulos = {
            "NIVEL 1 · ALAS DE UN SUEÑO", "NIVEL 2 · EL LLAMADO DE LOS CIELOS",
            "NIVEL 3 · DESAFIANDO AL CIELO", "NIVEL 4 · ALAS DE ACERO",
            "NIVEL 5 · VIENTOS DE GUERRA", "NIVEL 6 · SOMBRAS SOBRE LA FRONTERA",
            "NIVEL 7 · FUEGO EN LOS CIELOS", "NIVEL 8 · EL RUGIDO DE LA TORMENTA",
            "NIVEL 9 · EL ÚLTIMO AMANECER — PARTE I", "NIVEL 10 · EL ÚLTIMO AMANECER — PARTE II"
        };
        string[] diarios = {
            "Hoy lancé mi pequeño avión de papel y lo vi elevarse impulsado por el viento. Por un instante imaginé que yo viajaba con él, recorriendo aquel inmenso cielo. Quizás algún día mis sueños puedan volar mucho más lejos.",
            "Hoy tuve la oportunidad de pilotar una aeronave por primera vez. Descubrí que volar requiere mucho más que entusiasmo: hace falta disciplina, paciencia y confianza. Sé que apenas estoy comenzando, pero no pienso detenerme.",
            "Hoy llevé mis habilidades un poco más allá y enfrenté nuevos desafíos en el aire. Cada maniobra me enseñó a confiar en mi preparación y mantener la calma. El cielo parece inmenso, pero mis ganas de conquistarlo son aún mayores.",
            "Hoy conocí el NA-50, una aeronave que representa una nueva etapa en mi formación. Su potencia me recuerda que cada vuelo implica una gran responsabilidad. Ya no vuelo solamente por un sueño, sino también por el compromiso que he asumido con mi patria.",
            "Sobrevolar los territorios del norte me permitió comprender la importancia de cada misión. Desde las alturas, cada camino y cada puesto tienen algo que enseñarnos. Debemos observar con atención, cumplir nuestro deber y regresar preparados para lo que venga.",
            "Las condiciones del vuelo comienzan a ser cada vez más difíciles. La incertidumbre y el peligro exigen que mantengamos la concentración en todo momento. En situaciones como esta, la serenidad puede ser tan importante como la valentía.",
            "Hoy el cielo dejó de ser un lugar tranquilo. Entre maniobras y amenazas, tuve que poner a prueba todo lo aprendido durante mi formación. En medio de la tensión, recuerdo que detrás de cada uniforme hay vidas y familias que esperan nuestro regreso.",
            "La jornada ha sido especialmente difícil y cada decisión parece tener un peso mayor. Pienso en mis compañeros, en su fortaleza y en el compromiso que compartimos. Espero que algún día nuestros cielos vuelvan a conocer la tranquilidad.",
            "El amanecer nos encuentra preparados para una nueva misión desde Tumbes. Mientras observo a mis compañeros y nuestras aeronaves, recuerdo cuánto ha cambiado mi vida desde aquel primer avión de papel. No sé qué nos espera al llegar, pero estoy dispuesto a cumplir con mi deber.",
            "Hoy he enfrentado una de las misiones más difíciles de mi vida. En medio del deber, recuerdo cada paso que me llevó hasta este momento y aquel sueño que comenzó siendo un simple juego de niño. Si algo deseo dejar, es el ejemplo de que los sueños, el valor y el amor por nuestra patria pueden trascender el tiempo."
        };
        string nombreNivel = gameObject.scene.name;
        int nivel = 0;
        int separador = nombreNivel.LastIndexOf('_');
        if (separador >= 0) int.TryParse(nombreNivel.Substring(separador + 1), out nivel);
        if (nivel < 1 || nivel > 10)
        {
            Debug.LogError("No se reconoció el número del nivel: " + nombreNivel);
            SceneManager.UnloadSceneAsync(escenaCargaSiguienteNivel);
            transicionCargaActiva = false;
            PantallaDiarioActiva = false;
            Time.timeScale = 1f;
            yield break;
        }
        encabezado.text = "DIARIO DE VUELO — JOSÉ ABELARDO QUIÑONES";
        titulo.text = titulos[nivel - 1];
        texto.text = "«" + diarios[nivel - 1] + "»";
        float inicio = Time.realtimeSinceStartup;
        const float duracionAparicion = 4f;
        while (Time.realtimeSinceStartup - inicio < duracionAparicion)
        {
            grupoCarga.alpha = Mathf.Clamp01((Time.realtimeSinceStartup - inicio) / duracionAparicion);
            yield return null;
        }
        grupoCarga.alpha = 1f;

        while (!Input.anyKeyDown)
            yield return null;

        float salida = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - salida < 0.35f)
        {
            grupoCarga.alpha = 1f - Mathf.Clamp01((Time.realtimeSinceStartup - salida) / 0.35f);
            yield return null;
        }
        grupoCarga.alpha = 0f;
        heliceCarga = null;
        grupoCarga = null;
        yield return SceneManager.UnloadSceneAsync(escenaCargaSiguienteNivel);
        Time.timeScale = 1f;
        transicionCargaActiva = false;
        PantallaDiarioActiva = false;
        if (nivel >= 10) yield break;
        HangarDoorTransition.OmitirAperturaEnSiguienteEscena();
        SceneManager.LoadScene("Nivel_" + (nivel + 1).ToString("00"));
    }

    void AlFallar(MotivoDerrota motivo)
    {
        derrotaPendiente = true;
        tiempoResultado = Time.unscaledTime + Mathf.Max(0f, retrasoDerrota);
        txtResultadoTitulo.text = "MISIÓN FALLIDA";
        txtResultadoTitulo.color = new Color(0.55f, 0.1f, 0.08f, 1f);
        string causa;
        switch (motivo)
        {
            case MotivoDerrota.MaximoColisiones: causa = "El avión no resistió más impactos."; break;
            case MotivoDerrota.SinCombustible: causa = "Te quedaste sin combustible."; break;
            default: causa = "Saliste de la zona de vuelo."; break;
        }
        txtResultadoCuerpo.text = $"{causa}\n\nPuntos:  {puntos:N0}\nMedallas:  {medallasRecogidas} de {medallasTotal}\nImpactos:  {colisiones} de {colisionesMax}";
        txtResultadoTeclas.text = "[ R ] Reintentar     [ M ] Menú";
        filaEstrellas.SetActive(false);
        capaResultado.SetActive(false);
        capaPausa.SetActive(false);
        if (panelAyuda != null) panelAyuda.SetActive(false);
        if (sugerenciaAyuda != null) sugerenciaAyuda.SetActive(false);
        Time.timeScale = 0f;
    }

    // =================================================================== bucle
    void Update()
    {
        ManejarTeclas();
        if (transicionCargaActiva && heliceCarga != null)
            heliceCarga.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime);

        float dt = Time.unscaledDeltaTime;
        GestorDeNivel gestor = GestorDeNivel.Instancia;
        if (gestor != null)
            ultimoEstado = gestor.Estado;

        // Combustible: la barra se desliza hacia el valor real.
        combustibleMostrado = Mathf.MoveTowards(combustibleMostrado, combustible, Mathf.Max(0.5f, capacidad) * 0.8f * dt);
        float fraccion = Mathf.Clamp01(combustibleMostrado / capacidad);
        barraCombustible.anchorMax = new Vector2(fraccion, 1f);
        txtCombustible.text = combustible.ToString("0.0");

        bool bajo = combustibleRecibido && combustible <= Mathf.Max(2f, capacidad * 0.2f);
        bool vacio = combustibleRecibido && combustible <= 0f;
        Color colorCombustible = Color.Lerp(Rojo, Ambar, Mathf.InverseLerp(0.1f, 0.35f, fraccion));
        if (bajo && Parpadeo(3f))
            colorCombustible = Color.Lerp(colorCombustible, Crema, 0.5f);
        rellenoCombustible.color = colorCombustible;
        txtCombustible.color = bajo ? colorCombustible : Crema;

        // Puntos: el contador rueda hasta el valor real
        float falta = Mathf.Abs(puntos - puntosMostrados);
        puntosMostrados = Mathf.MoveTowards(puntosMostrados, puntos, Mathf.Max(80f, falta * 5f) * dt);
        txtPuntaje.text = Mathf.RoundToInt(puntosMostrados).ToString("N0");
        txtPuntaje.color = falta > 1f ? Ambar : Crema;
        txtPorcentaje.text = puntaje.ToString("0") + "%";
        txtPorcentaje.color = puntaje > 50f ? Crema : (puntaje > 25f ? Ambar : Rojo);

        ActualizarCombo();
        ActualizarMedallas();
        ActualizarEstrellasResultado();

        if (control != null)
            ActualizarInstrumentos(dt);

        ActualizarAvisoCentral(bajo, vacio);
        ActualizarProgreso();
        ActualizarAvisosFlotantes();

        // Destello rojo al recibir daño
        brilloDestello = Mathf.MoveTowards(brilloDestello, 0f, dt * 1.6f);
        Color c = Color.white; c.a = brilloDestello * 0.9f;
        destello.color = c;

        // Ayuda de controles: aparece al empezar, se apaga sola y vuelve con H
        if (panelAyuda != null)
        {
            bool ocupado = capaResultado.activeSelf || pausado;
            float restante = finAyuda - Time.unscaledTime;
            bool visible = restante > 0f && !ocupado;
            panelAyuda.SetActive(visible);
            sugerenciaAyuda.SetActive(!visible && !ocupado);
            if (visible)
                grupoAyuda.alpha = Mathf.Clamp01(restante / 1.5f);
        }

        if (tiempoResultado > 0f && Time.unscaledTime >= tiempoResultado && !capaResultado.activeSelf)
        {
            capaPausa.SetActive(false);
            if (derrotaPendiente)
            {
                tiempoResultado = -1f;
                derrotaPendiente = false;
                if (!CargarEscenaNivelFallido()) capaResultado.SetActive(true);
            }
            else if (nivelCompletado && !transicionCargaIniciada)
            {
                tiempoResultado = -1f;
                transicionCargaIniciada = true;
                StartCoroutine(MostrarDiarioYAvanzarNivel());
            }
            else if (!falloSceneLoaded)
            {
                capaResultado.SetActive(true);
                inicioEstrellas = Time.unscaledTime;
            }
        }
    }

    void ManejarTeclas()
    {
        if (nivelCompletado || transicionCargaActiva) return;

        // La segunda oportunidad controla Time.timeScale: aquí Esc no puede pausar.
        if (SegundaOportunidad.EnCurso)
            return;

        GestorDeNivel gestor = GestorDeNivel.Instancia;
        bool terminado = capaResultado.activeSelf || tiempoResultado > 0f;

        if (Input.GetKeyDown(KeyCode.Escape) && !terminado)
            AlternarPausa();

        if (Input.GetKeyDown(KeyCode.H) && !terminado && !pausado)
            finAyuda = Time.unscaledTime < finAyuda ? 0f : Time.unscaledTime + 12f;

        if (!pausado && !terminado)
            return;

        if (Input.GetKeyDown(KeyCode.R) && gestor != null)
        {
            Time.timeScale = 1f;
            gestor.ReiniciarNivel();
        }
        else if (Input.GetKeyDown(KeyCode.M))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(escenaMenu);
        }
        else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.N))
                 && gestor != null && gestor.Estado == EstadoNivel.Completado)
        {
            Time.timeScale = 1f;
            gestor.SiguienteNivel();
        }
    }

    void EstablecerPausa(bool valor)
    {
        pausado = valor;
        Time.timeScale = valor ? 0f : 1f;
        capaPausa.SetActive(false);

        if (valor)
        {
            if (!pausaSceneLoaded && !string.IsNullOrEmpty(escenaPausa))
            {
                SceneManager.LoadScene(escenaPausa, LoadSceneMode.Additive);
                pausaSceneLoaded = true;
            }
        }
        else
        {
            CerrarEscenaPausa();
        }
    }

    // Puede enlazarse directamente al OnClick de cualquier botón de pausa del HUD.
    public void AlternarPausa()
    {
        if (!capaResultado.activeSelf) EstablecerPausa(!pausado);
    }

    // Lo llama la escena overlay Pausa al cerrarse para sincronizar el estado del HUD.
    public void NotificarPausaCerrada()
    {
        pausado = false;
        Time.timeScale = 1f;
        capaPausa.SetActive(false);
        pausaSceneLoaded = false;
    }

    void CerrarEscenaPausa()
    {
        if (string.IsNullOrEmpty(escenaPausa))
            return;

        Scene escena = SceneManager.GetSceneByName(escenaPausa);
        if (escena.IsValid() && escena.isLoaded)
            SceneManager.UnloadSceneAsync(escena);

        pausaSceneLoaded = false;
    }

    void CerrarEscenaNivelFallido()
    {
        if (string.IsNullOrEmpty(escenaNivelFallido)) return;
        Scene escena = SceneManager.GetSceneByName(escenaNivelFallido);
        if (escena.IsValid() && escena.isLoaded)
            SceneManager.UnloadSceneAsync(escena);
        falloSceneLoaded = false;
    }


    bool CargarEscenaNivelFallido()
    {
        if (falloSceneLoaded) return true;
        if (string.IsNullOrEmpty(escenaNivelFallido)) return false;
        Scene existente = SceneManager.GetSceneByName(escenaNivelFallido);
        if (existente.IsValid() && existente.isLoaded)
        {
            falloSceneLoaded = true;
            return true;
        }
        AsyncOperation carga = SceneManager.LoadSceneAsync(escenaNivelFallido, LoadSceneMode.Additive);
        falloSceneLoaded = carga != null;
        if (carga == null)
            Debug.LogError("No se pudo iniciar la carga de la escena de derrota '" + escenaNivelFallido + "'.", this);
        return falloSceneLoaded;
    }

    static bool Parpadeo(float hz) { return Mathf.Sin(Time.unscaledTime * hz * Mathf.PI * 2f) > 0f; }

    // =================================================================== actualización de paneles
    void ActualizarInstrumentos(float dt)
    {
        float signo = control.GravedadInvertida ? -1f : 1f;

        // Potencia
        barraPotencia.anchorMax = new Vector2(Mathf.Clamp01(control.Potencia), 1f);
        txtPotencia.text = Mathf.RoundToInt(control.Potencia * 100f) + "%";
        rellenoPotencia.color = Color.Lerp(Verde, Ambar, control.Potencia);

        // Velocidad y altura
        txtVelocidad.text = Mathf.RoundToInt(control.VelocidadAire * 3.6f).ToString();
        float altura = Mathf.Max(0f, AlturaSobreElSuelo());
        alturaMostrada = Mathf.MoveTowards(alturaMostrada, altura, Mathf.Max(8f, Mathf.Abs(altura - alturaMostrada) * 6f) * dt);
        txtAltura.text = "ALTURA  " + Mathf.RoundToInt(altura) + " m";
        // Como un altímetro de verdad: aguja larga = una vuelta cada 100 m, aguja corta = una vuelta cada 1000 m.
        agujaLarga.localRotation = Quaternion.Euler(0f, 0f, -(alturaMostrada % 100f) / 100f * 360f);
        agujaCorta.localRotation = Quaternion.Euler(0f, 0f, -(alturaMostrada % 1000f) / 1000f * 360f);

        // Cabeceo en pantalla y horizonte artificial (gira 180° si la gravedad está invertida)
        float cabeceoPantalla = control.Cabeceo * signo;
        txtCabeceo.text = (cabeceoPantalla >= 0 ? "+" : "") + Mathf.RoundToInt(cabeceoPantalla) + "°";
        giroHorizonte = Mathf.MoveTowards(giroHorizonte, control.GravedadInvertida ? 180f : 0f, 360f * dt);
        rotadorHorizonte.localRotation = Quaternion.Euler(0f, 0f, giroHorizonte);
        horizonte.anchoredPosition = new Vector2(0f, -control.Cabeceo * 3f);
    }

    float AlturaSobreElSuelo()
    {
        Vector3 haciaSuelo = control.GravedadInvertida ? Vector3.up : Vector3.down;
        float masCerca = float.MaxValue;
        RaycastHit[] impactos = Physics.RaycastAll(
            control.transform.position, haciaSuelo, 400f, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit impacto in impactos)
        {
            if (impacto.transform.IsChildOf(control.transform))
                continue;
            masCerca = Mathf.Min(masCerca, impacto.distance);
        }

        if (masCerca == float.MaxValue)
            return Mathf.Abs(control.transform.position.y - yInicio);

        // La altura 0 es la distancia medida con las ruedas apoyadas.
        if (control.EnTierra)
            alturaBase = Mathf.Min(alturaBase, masCerca);
        return masCerca - alturaBase;
    }

    void ActualizarAvisoCentral(bool bajo, bool vacio)
    {
        string texto = "";
        Color color = Crema;
        if (control != null && control.EnPerdida)
        {
            texto = "¡PÉRDIDA!  BAJA EL MORRO";
            color = Rojo;
            if (!Parpadeo(4f)) texto = "";
        }
        else if (vacio)
        {
            texto = "SIN COMBUSTIBLE";
            color = Rojo;
            if (!Parpadeo(2f)) texto = "";
        }
        else if (bajo)
        {
            texto = "COMBUSTIBLE BAJO";
            color = Ambar;
            if (!Parpadeo(2.5f)) texto = "";
        }

        txtAviso.text = texto;
        txtAviso.color = color;

        bool invertidos = control != null && control.MandosInvertidos;
        txtMandos.text = invertidos ? "MANDOS INVERTIDOS" : "";
        txtMandos.color = Parpadeo(1.2f) ? Cian : new Color(Cian.r, Cian.g, Cian.b, 0.55f);
    }

    void ActualizarCombo()
    {
        PuntosNave pn = nave != null ? nave.Puntos : null;
        bool activo = pn != null && pn.Combo > 0;
        panelCombo.SetActive(activo);
        if (!activo)
            return;

        txtCombo.text = "COMBO  ×" + pn.Combo;
        txtCombo.color = pn.ComboRestante < 0.3f && Parpadeo(5f) ? Rojo : Ambar;
        rellenoCombo.anchorMax = new Vector2(pn.ComboRestante, 1f);
    }

    void ActualizarProgreso()
    {
        if (meta == null || nave == null)
            return;

        float xMeta = meta.transform.position.x - meta.transform.localScale.x * 0.5f;
        float total = Mathf.Max(1f, xMeta - xInicio);
        float avance = Mathf.Clamp01((nave.transform.position.x - xInicio) / total);
        rellenoProgreso.anchorMax = new Vector2(avance, 1f);
        marcadorProgreso.anchorMin = marcadorProgreso.anchorMax = new Vector2(avance, 0.5f);
        float restante = Mathf.Max(0f, xMeta - nave.transform.position.x);
        txtMeta.text = restante > 0.5f ? $"META A {restante:0} m" : "¡EN LA META!";
    }

    void RefrescarCasco()
    {
        for (int i = 0; i < pastillasCasco.Count; i++)
        {
            bool visible = i < colisionesMax;
            pastillasCasco[i].gameObject.SetActive(visible);
            if (!visible)
                continue;
            bool sano = i < colisionesMax - colisiones;
            pastillasCasco[i].color = sano ? Laton : new Color(0.30f, 0.08f, 0.06f, 1f);
        }
    }

    // =================================================================== avisos flotantes
    void MostrarAviso(string texto, Color color)
    {
        avisos.Add(new Aviso { texto = texto, color = color, fin = Time.unscaledTime + 2.6f });
        if (avisos.Count > lineasAviso.Length)
            avisos.RemoveAt(0);
    }

    void ActualizarAvisosFlotantes()
    {
        avisos.RemoveAll(a => Time.unscaledTime > a.fin);
        for (int i = 0; i < lineasAviso.Length; i++)
        {
            int indice = avisos.Count - 1 - i; // el más nuevo arriba
            if (indice < 0)
            {
                lineasAviso[i].text = "";
                continue;
            }
            Aviso a = avisos[indice];
            float vida = a.fin - Time.unscaledTime;
            lineasAviso[i].text = a.texto;
            lineasAviso[i].color = new Color(a.color.r, a.color.g, a.color.b, Mathf.Clamp01(vida / 0.6f));
        }
    }

    // =================================================================== construcción de la interfaz
    void CrearCanvas()
    {
        GameObject go = new GameObject("HUD_Canvas");
        go.transform.SetParent(transform, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler escala = go.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        raiz = go.GetComponent<RectTransform>();

        // Destello de daño (detrás de todo el HUD)
        RectTransform d = Rect(raiz, "Destello", Vector2.zero, Vector2.one, Vector2.zero);
        d.offsetMin = d.offsetMax = Vector2.zero;
        destello = d.gameObject.AddComponent<Image>();
        destello.sprite = spViñeta;
        destello.color = new Color(1f, 1f, 1f, 0f);
        destello.raycastTarget = false;
    }

    void ConstruirPuntajeYCasco()
    {
        RectTransform p = Panel(raiz, "Panel_Casco", new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(400f, 132f));
        Chapa(p, "AVIÓN");
        Etiqueta(p, "PUNTOS", new Vector2(24f, -26f), new Vector2(160f, 26f), TextAnchor.UpperLeft);
        txtPuntaje = Texto(p, "0", 54, Crema, TextAnchor.UpperRight, new Vector2(-24f, -10f), new Vector2(240f, 64f),
            new Vector2(1f, 1f));
        txtPorcentaje = Texto(p, "100%", 26, Crema, TextAnchor.UpperRight, new Vector2(-24f, -84f), new Vector2(110f, 32f),
            new Vector2(1f, 1f));

        Etiqueta(p, "CASCO", new Vector2(24f, -88f), new Vector2(90f, 26f), TextAnchor.UpperLeft);
        for (int i = 0; i < 8; i++)
        {
            RectTransform r = Rect(p, "Casco_" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            r.anchoredPosition = new Vector2(130f + i * 30f, -90f);
            r.sizeDelta = new Vector2(22f, 22f);
            Image im = r.gameObject.AddComponent<Image>();
            im.sprite = spCirculo;
            im.color = Laton;
            pastillasCasco.Add(im);
        }
    }

    void ConstruirProgreso()
    {
        RectTransform p = Panel(raiz, "Panel_Progreso", new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(640f, 74f));
        panelProgreso = p.gameObject;
        Chapa(p, "RECORRIDO");
        txtMeta = Texto(p, "", 22, Crema, TextAnchor.UpperRight, new Vector2(-24f, -14f), new Vector2(300f, 28f), new Vector2(1f, 1f));

        RectTransform pista = Rect(p, "Pista", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        pista.offsetMin = new Vector2(26f, 16f);
        pista.offsetMax = new Vector2(-26f, 32f);
        Image fondo = pista.gameObject.AddComponent<Image>();
        fondo.sprite = spBarra; fondo.type = Image.Type.Sliced; fondo.color = new Color(0.04f, 0.05f, 0.03f, 1f);

        rellenoProgreso = Rect(pista, "Relleno", Vector2.zero, new Vector2(0f, 1f), Vector2.zero);
        rellenoProgreso.offsetMin = new Vector2(2f, 2f); rellenoProgreso.offsetMax = new Vector2(-2f, -2f);
        Image rel = rellenoProgreso.gameObject.AddComponent<Image>();
        rel.sprite = spBarra; rel.type = Image.Type.Sliced; rel.color = Laton;
        BrilloDeBarra(rellenoProgreso);

        marcadorProgreso = Rect(pista, "Avion", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
        marcadorProgreso.sizeDelta = new Vector2(26f, 26f);
        Image m = marcadorProgreso.gameObject.AddComponent<Image>();
        m.sprite = spCirculo; m.color = Crema;
        RectTransform m2 = Rect(marcadorProgreso, "Centro", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        m2.sizeDelta = new Vector2(12f, 12f);
        Image mi = m2.gameObject.AddComponent<Image>();
        mi.sprite = spCirculo; mi.color = Cuero;
    }

    void ConstruirCombo()
    {
        RectTransform p = Panel(raiz, "Panel_Combo", new Vector2(0f, 1f), new Vector2(30f, -178f), new Vector2(400f, 58f));
        panelCombo = p.gameObject;
        txtCombo = Texto(p, "COMBO ×1", 28, Ambar, TextAnchor.MiddleLeft, new Vector2(24f, -6f), new Vector2(300f, 34f), new Vector2(0f, 1f));
        Sombra(txtCombo);
        RectTransform pista = Rect(p, "Pista", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        pista.offsetMin = new Vector2(24f, 8f);
        pista.offsetMax = new Vector2(-24f, 18f);
        Image fondo = pista.gameObject.AddComponent<Image>();
        fondo.sprite = spBarra; fondo.type = Image.Type.Sliced; fondo.color = new Color(0.04f, 0.05f, 0.03f, 1f);
        rellenoCombo = Rect(pista, "Relleno", Vector2.zero, new Vector2(1f, 1f), Vector2.zero);
        rellenoCombo.offsetMin = new Vector2(1f, 1f); rellenoCombo.offsetMax = new Vector2(-1f, -1f);
        Image rel = rellenoCombo.gameObject.AddComponent<Image>();
        rel.sprite = spBarra; rel.type = Image.Type.Sliced; rel.color = Ambar;
        BrilloDeBarra(rellenoCombo);
        panelCombo.SetActive(false);
    }

    void ConstruirMedallas()
    {
        RectTransform p = Panel(raiz, "Panel_Medallas", new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(390f, 56f));
        Etiqueta(p, "MEDALLAS", new Vector2(22f, -15f), new Vector2(120f, 26f), TextAnchor.UpperLeft);
        medallas = new Image[ColeccionablesDeNivel.Cantidad];
        for (int i = 0; i < medallas.Length; i++)
        {
            RectTransform r = Rect(p, "Medalla_" + i, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            r.anchoredPosition = new Vector2(-176f + i * 42f, 0f);
            r.sizeDelta = new Vector2(34f, 34f);
            Image borde = r.gameObject.AddComponent<Image>();
            borde.sprite = spCirculo; borde.color = LatonOscuro;
            RectTransform c = Rect(r, "Centro", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            c.sizeDelta = new Vector2(24f, 24f);
            Image centro = c.gameObject.AddComponent<Image>();
            centro.sprite = spCirculo; centro.color = new Color(0.07f, 0.08f, 0.05f, 1f);
            medallas[i] = centro;
        }
        txtMedallas = Texto(p, "0/3", 24, Crema, TextAnchor.MiddleRight, new Vector2(-20f, 0f), new Vector2(60f, 34f), new Vector2(1f, 0.5f));
        Sombra(txtMedallas);
    }

    void ActualizarEstrellasResultado()
    {
        if (!filaEstrellas.activeInHierarchy || inicioEstrellas < 0f)
            return;
        for (int i = 0; i < estrellasResultado.Length; i++)
        {
            float p = Mathf.Clamp01((Time.unscaledTime - inicioEstrellas - 0.25f - i * 0.4f) / 0.35f);
            bool ganada = i < estrellasGanadas;
            // Rebote al aparecer: pasa de 0 a 1,25 y se asienta en 1
            float escala = p < 0.7f ? Mathf.Lerp(0f, 1.25f, p / 0.7f) : Mathf.Lerp(1.25f, 1f, (p - 0.7f) / 0.3f);
            estrellasResultado[i].transform.localScale = Vector3.one * escala;
            estrellasResultado[i].color = ganada ? Ambar : new Color(0.45f, 0.36f, 0.24f, 0.55f);
        }
    }

    void ActualizarMedallas()
    {
        txtMedallas.text = medallasRecogidas + "/" + Mathf.Max(medallasTotal, medallas.Length);
        float pulso = pulsoMedalla >= 0f ? Mathf.Clamp01((Time.unscaledTime - pulsoMedalla) / 0.6f) : 1f;
        for (int i = 0; i < medallas.Length; i++)
        {
            bool tiene = i < medallasRecogidas;
            medallas[i].color = tiene ? Ambar : new Color(0.07f, 0.08f, 0.05f, 1f);
            bool ultima = i == medallasRecogidas - 1;
            medallas[i].transform.parent.localScale = Vector3.one * (tiene && ultima ? 1f + 0.5f * Mathf.Sin(pulso * Mathf.PI) : 1f);
        }
    }

    void ConstruirAvisoCentral()
    {
        txtMandos = Texto(raiz, "", 30, Cian, TextAnchor.MiddleCenter, new Vector2(0f, -226f), new Vector2(700f, 40f), new Vector2(0.5f, 1f));
        Sombra(txtMandos);
        txtAviso = Texto(raiz, "", 46, Rojo, TextAnchor.MiddleCenter, new Vector2(0f, -150f), new Vector2(900f, 70f), new Vector2(0.5f, 1f));
        Sombra(txtAviso);
    }

    void ConstruirCombustibleYPotencia()
    {
        RectTransform p = Panel(raiz, "Panel_Motor", new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(540f, 166f));
        Chapa(p, "MOTOR");

        Etiqueta(p, "COMBUSTIBLE", new Vector2(24f, -22f), new Vector2(220f, 26f), TextAnchor.UpperLeft);
        txtCombustible = Texto(p, "0.0", 32, Crema, TextAnchor.UpperRight, new Vector2(-24f, -14f), new Vector2(160f, 40f), new Vector2(1f, 1f));
        barraCombustible = Barra(p, new Vector2(24f, -54f), 492f, 26f, out rellenoCombustible, Ambar, true);

        Etiqueta(p, "POTENCIA", new Vector2(24f, -98f), new Vector2(220f, 26f), TextAnchor.UpperLeft);
        txtPotencia = Texto(p, "0%", 24, Crema, TextAnchor.UpperRight, new Vector2(-24f, -94f), new Vector2(160f, 32f), new Vector2(1f, 1f));
        barraPotencia = Barra(p, new Vector2(24f, -126f), 492f, 16f, out rellenoPotencia, Verde, false);
    }

    void ConstruirInstrumentos()
    {
        RectTransform p = Panel(raiz, "Panel_Instrumentos", new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(650f, 240f));
        Chapa(p, "INSTRUMENTOS");

        // Horizonte artificial
        RectTransform aro = Rect(p, "Horizonte", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        aro.anchoredPosition = new Vector2(22f, -28f);
        aro.sizeDelta = new Vector2(150f, 150f);
        Image mascara = aro.gameObject.AddComponent<Image>();
        mascara.sprite = spCirculo;
        aro.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        rotadorHorizonte = Rect(aro, "Rotador", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        rotadorHorizonte.sizeDelta = new Vector2(500f, 500f);
        horizonte = Rect(rotadorHorizonte, "Cielo_Tierra", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        horizonte.sizeDelta = new Vector2(500f, 500f);

        Color cielo = new Color(0.25f, 0.34f, 0.35f, 1f);
        Color tierra = new Color(0.16f, 0.11f, 0.07f, 1f);
        Banda(horizonte, "Cielo", new Vector2(0f, 0.5f), new Vector2(1f, 1f), cielo);
        Banda(horizonte, "Tierra", new Vector2(0f, 0f), new Vector2(1f, 0.5f), tierra);
        RectTransform linea = Banda(horizonte, "Linea", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Laton);
        linea.offsetMin = new Vector2(0f, -1.5f); linea.offsetMax = new Vector2(0f, 1.5f);
        for (int g = -30; g <= 30; g += 10)
        {
            if (g == 0)
                continue;
            RectTransform marca = Rect(horizonte, "Marca_" + g, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            marca.anchoredPosition = new Vector2(0f, g * 3f);
            marca.sizeDelta = new Vector2(g % 20 == 0 ? 56f : 34f, 3f);
            Image mi = marca.gameObject.AddComponent<Image>();
            mi.color = new Color(Laton.r, Laton.g, Laton.b, 0.9f);
        }

        // Marcas fijas del bisel cada 30°, como en un instrumento de verdad
        for (int a = 0; a < 12; a++)
        {
            RectTransform giroM = Rect(aro, "MarcaBisel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            giroM.sizeDelta = new Vector2(2f, 2f);
            giroM.localRotation = Quaternion.Euler(0f, 0f, -a * 30f);
            RectTransform rayaM = Rect(giroM, "Raya", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rayaM.sizeDelta = new Vector2(a == 0 ? 5f : 3f, a % 3 == 0 ? 14f : 8f);
            rayaM.anchoredPosition = new Vector2(0f, 75f - 3f - rayaM.sizeDelta.y * 0.5f);
            Image rm = rayaM.gameObject.AddComponent<Image>();
            rm.color = a == 0 ? Ambar : new Color(Crema.r, Crema.g, Crema.b, 0.85f); rm.raycastTarget = false;
        }

        // Símbolo fijo del avión + aro de latón (encima de la máscara)
        RectTransform ala = Rect(aro, "Simbolo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        ala.sizeDelta = new Vector2(80f, 4f);
        Image ai = ala.gameObject.AddComponent<Image>();
        ai.color = Ambar;
        RectTransform punto = Rect(aro, "Punto", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        punto.sizeDelta = new Vector2(12f, 12f);
        Image pi = punto.gameObject.AddComponent<Image>();
        pi.sprite = spCirculo; pi.color = Ambar;

        // Cristal: sombreado hacia los bordes para dar profundidad
        RectTransform cristal = Rect(aro, "Cristal", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        cristal.offsetMin = cristal.offsetMax = Vector2.zero;
        Image ci = cristal.gameObject.AddComponent<Image>();
        ci.sprite = spCristal; ci.raycastTarget = false;
        Reflejo(aro, 0.9f);

        RectTransform borde = Rect(p, "Aro", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        borde.anchoredPosition = aro.anchoredPosition + new Vector2(-4f, 4f);
        borde.sizeDelta = aro.sizeDelta + new Vector2(8f, 8f);
        Image bi = borde.gameObject.AddComponent<Image>();
        bi.sprite = spAro; bi.color = Color.white; bi.raycastTarget = false;

        txtCabeceo = Texto(p, "+0°", 22, Crema, TextAnchor.UpperCenter, new Vector2(97f, -186f), new Vector2(150f, 28f), new Vector2(0f, 1f));
        txtCabeceo.rectTransform.pivot = new Vector2(0.5f, 1f);

        ConstruirAltimetro(p, new Vector2(196f, -28f));

        // Velocidad
        Etiqueta(p, "VELOCIDAD  km/h", new Vector2(384f, -78f), new Vector2(240f, 24f), TextAnchor.UpperLeft);
        txtVelocidad = Texto(p, "0", 72, Crema, TextAnchor.UpperLeft, new Vector2(384f, -102f), new Vector2(240f, 84f), new Vector2(0f, 1f));
    }

    /// <summary>
    /// Altímetro analógico: esfera con números 0-9 (cada número = 10 m), dos agujas
    /// (larga: 100 m por vuelta, corta: 1000 m por vuelta) y lectura digital debajo.
    /// </summary>
    void ConstruirAltimetro(RectTransform p, Vector2 pos)
    {
        const float tam = 150f, radio = 75f;

        RectTransform esfera = Rect(p, "Altimetro", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        esfera.anchoredPosition = pos;
        esfera.sizeDelta = new Vector2(tam, tam);
        Image fondo = esfera.gameObject.AddComponent<Image>();
        fondo.sprite = spCirculo; fondo.color = new Color(0.04f, 0.05f, 0.03f, 1f); fondo.raycastTarget = false;

        // Marcas: 50 en total (una cada 2 m), más largas cada 10 m.
        for (int i = 0; i < 50; i++)
        {
            bool larga = i % 5 == 0;
            RectTransform giro = Rect(esfera, "Marca", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            giro.sizeDelta = new Vector2(2f, 2f);
            giro.localRotation = Quaternion.Euler(0f, 0f, -i * 7.2f);
            RectTransform raya = Rect(giro, "Raya", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            float largo = larga ? 12f : 6f;
            raya.sizeDelta = new Vector2(larga ? 3f : 2f, largo);
            raya.anchoredPosition = new Vector2(0f, radio - 7f - largo * 0.5f);
            Image ri = raya.gameObject.AddComponent<Image>();
            ri.color = larga ? Crema : new Color(Crema.r, Crema.g, Crema.b, 0.6f);
            ri.raycastTarget = false;
        }

        // Números 0-9
        for (int n = 0; n < 10; n++)
        {
            float ang = n * 36f * Mathf.Deg2Rad;
            Vector2 centro = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * (radio - 28f);
            Text t = Texto(esfera, n.ToString(), 22, Crema, TextAnchor.MiddleCenter, centro, new Vector2(30f, 28f), new Vector2(0.5f, 0.5f));
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        Texto(esfera, "ALT", 14, Laton, TextAnchor.MiddleCenter, new Vector2(0f, 24f), new Vector2(40f, 18f), new Vector2(0.5f, 0.5f));

        // Agujas: la corta va debajo y la larga encima
        agujaCorta = Aguja(esfera, "AgujaCorta", 5f, 38f, Ambar);
        agujaLarga = Aguja(esfera, "AgujaLarga", 3.5f, 62f, Crema);

        RectTransform eje = Rect(esfera, "Eje", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        eje.sizeDelta = new Vector2(14f, 14f);
        Image ei = eje.gameObject.AddComponent<Image>();
        ei.sprite = spCirculo; ei.color = Laton; ei.raycastTarget = false;

        Reflejo(esfera, 0.9f);

        // Aro de latón
        RectTransform borde = Rect(p, "AroAltimetro", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        borde.anchoredPosition = pos + new Vector2(-4f, 4f);
        borde.sizeDelta = new Vector2(tam + 8f, tam + 8f);
        Image bi = borde.gameObject.AddComponent<Image>();
        bi.sprite = spAro; bi.raycastTarget = false;

        txtAltura = Texto(p, "ALTURA  0 m", 22, Crema, TextAnchor.UpperCenter,
            new Vector2(pos.x + tam * 0.5f, -186f), new Vector2(190f, 28f), new Vector2(0f, 1f));
        txtAltura.rectTransform.pivot = new Vector2(0.5f, 1f);
    }

    RectTransform Aguja(RectTransform esfera, string nombre, float ancho, float largo, Color color)
    {
        RectTransform r = Rect(esfera, nombre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.12f));
        r.sizeDelta = new Vector2(ancho, largo);
        Image im = r.gameObject.AddComponent<Image>();
        im.color = color; im.raycastTarget = false;
        return r;
    }

    void ConstruirAvisosFlotantes()
    {
        lineasAviso = new Text[4];
        for (int i = 0; i < lineasAviso.Length; i++)
        {
            lineasAviso[i] = Texto(raiz, "", 28, Crema, TextAnchor.MiddleLeft,
                new Vector2(40f, -240f - i * 40f), new Vector2(560f, 38f), new Vector2(0f, 1f));
            Sombra(lineasAviso[i]);
        }
    }

    /// <summary>Placa de latón con el título grabado, montada sobre el borde superior del panel.</summary>
    void Chapa(RectTransform panel, string texto)
    {
        RectTransform r = Rect(panel, "Chapa", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spPlaca; im.type = Image.Type.Sliced; im.raycastTarget = false;

        Text t = Texto(r, texto, 18, new Color(0.22f, 0.13f, 0.04f, 1f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(10f, 24f), new Vector2(0.5f, 0.5f));
        float ancho = t.preferredWidth + 44f;
        r.anchoredPosition = new Vector2(22f, 13f);
        r.sizeDelta = new Vector2(ancho, 27f);
        t.rectTransform.sizeDelta = new Vector2(ancho, 24f);

        // Tornillitos a cada lado del texto
        for (int i = 0; i < 2; i++)
        {
            RectTransform s = Rect(r, "Tornillo", new Vector2(i, 0.5f), new Vector2(i, 0.5f), new Vector2(0.5f, 0.5f));
            s.anchoredPosition = new Vector2(i == 0 ? 11f : -11f, 0f);
            s.sizeDelta = new Vector2(7f, 7f);
            Image si = s.gameObject.AddComponent<Image>();
            si.sprite = spCirculo; si.color = new Color(0.36f, 0.24f, 0.08f, 1f); si.raycastTarget = false;
        }
        Shadow sombra = r.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.5f);
        sombra.effectDistance = new Vector2(0f, -3f);
    }

    /// <summary>Costura de cuero alrededor de un rectángulo (líneas de puntadas en mosaico).</summary>
    void Puntadas(RectTransform r, float margen, Color color)
    {
        for (int i = 0; i < 4; i++)
        {
            bool horizontal = i < 2;
            bool arriba = i == 0;
            RectTransform l = Rect(r, "Puntadas", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            if (horizontal)
            {
                l.anchorMin = new Vector2(0f, arriba ? 1f : 0f); l.anchorMax = new Vector2(1f, arriba ? 1f : 0f);
                l.offsetMin = new Vector2(margen + 4f, arriba ? -margen - 2f : margen - 2f);
                l.offsetMax = new Vector2(-margen - 4f, arriba ? -margen + 2f : margen + 2f);
            }
            else
            {
                bool izquierda = i == 2;
                float ax = izquierda ? 0f : 1f;
                l.anchorMin = new Vector2(ax, 0f); l.anchorMax = new Vector2(ax, 1f);
                l.offsetMin = new Vector2(izquierda ? margen - 2f : -margen - 2f, margen + 4f);
                l.offsetMax = new Vector2(izquierda ? margen + 2f : -margen + 2f, -margen - 4f);
            }
            Image im = l.gameObject.AddComponent<Image>();
            im.sprite = horizontal ? spPuntadaH : spPuntadaV;
            im.type = Image.Type.Tiled;
            im.color = color; im.raycastTarget = false;
        }
    }

    /// <summary>Reflejo de cristal sobre un reloj.</summary>
    void Reflejo(RectTransform padre, float alfa)
    {
        RectTransform r = Rect(padre, "Reflejo", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        r.offsetMin = r.offsetMax = Vector2.zero;
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spBrillo; im.color = new Color(1f, 1f, 1f, alfa); im.raycastTarget = false;
    }

    /// <summary>Franja de luz en la mitad superior de una barra, para darle volumen.</summary>
    void BrilloDeBarra(RectTransform relleno)
    {
        RectTransform r = Rect(relleno, "Brillo", new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f));
        r.offsetMin = new Vector2(1f, 0f); r.offsetMax = new Vector2(-1f, -1f);
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spBarra; im.type = Image.Type.Sliced; im.color = new Color(1f, 1f, 1f, 0.22f); im.raycastTarget = false;
    }

    /// <summary>Tecla dibujada (cuerpo crema con sombra). Con texto null dibuja una flecha. Devuelve su ancho.</summary>
    float Tecla(RectTransform fila, string texto, float x, int giroFlecha)
    {
        const float alto = 44f;
        float ancho = 46f;
        RectTransform r = Rect(fila, "Tecla", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spTecla; im.type = Image.Type.Sliced; im.raycastTarget = false;
        Shadow sombra = r.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0.07f, 0.04f, 0.02f, 0.85f);
        sombra.effectDistance = new Vector2(0f, -4f);

        Color tinta = new Color(0.22f, 0.13f, 0.05f, 1f);
        if (texto != null)
        {
            Text t = Texto(r, texto, 21, tinta, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(10f, alto - 6f), new Vector2(0.5f, 0.5f));
            ancho = Mathf.Max(46f, t.preferredWidth + 26f);
            t.rectTransform.sizeDelta = new Vector2(ancho, alto - 6f);
        }
        else
        {
            RectTransform f = Rect(r, "Flecha", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            f.sizeDelta = new Vector2(20f, 20f);
            f.localRotation = Quaternion.Euler(0f, 0f, giroFlecha);
            Image fi = f.gameObject.AddComponent<Image>();
            fi.sprite = spTriangulo; fi.color = tinta; fi.raycastTarget = false;
        }
        r.anchoredPosition = new Vector2(x, 2f);
        r.sizeDelta = new Vector2(ancho, alto);
        return ancho;
    }

    /// <summary>Tira de cuero cosida con las teclas de control (aparece al empezar; H la muestra u oculta).</summary>
    void ConstruirAyuda()
    {
        RectTransform tira = Rect(raiz, "Ayuda_Controles", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        panelAyuda = tira.gameObject;
        tira.anchoredPosition = new Vector2(0f, 312f);
        grupoAyuda = panelAyuda.AddComponent<CanvasGroup>();
        grupoAyuda.blocksRaycasts = false;

        Image fondo = panelAyuda.AddComponent<Image>();
        fondo.sprite = spCuero; fondo.type = Image.Type.Sliced; fondo.raycastTarget = false;
        Shadow sombraTira = panelAyuda.AddComponent<Shadow>();
        sombraTira.effectColor = new Color(0f, 0f, 0f, 0.5f);
        sombraTira.effectDistance = new Vector2(0f, -6f);

        // Cada grupo: teclas y, al final, su etiqueta. "^" y "v" dibujan flechas.
        string[][] grupos =
        {
            new[] { "D", "A", "Potencia" },
            new[] { "^", "v", "Morro" },
            new[] { "Shift", "Frenos" },
            new[] { "J", "Espacio", "Disparar" },
            new[] { "Q", "E", "Acrobacias" },
            new[] { "G", "Gravedad" },
            new[] { "Esc", "Pausa" }
        };

        float x = 30f;
        foreach (string[] g in grupos)
        {
            for (int i = 0; i < g.Length - 1; i++)
            {
                string k = g[i];
                float w = k == "^" ? Tecla(tira, null, x, 0)
                        : k == "v" ? Tecla(tira, null, x, 180)
                        : Tecla(tira, k, x, 0);
                x += w + 8f;
            }
            Text et = Texto(tira, g[g.Length - 1], 21, Crema, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(10f, 30f), new Vector2(0f, 0.5f));
            float anchoEt = et.preferredWidth + 6f;
            et.rectTransform.anchoredPosition = new Vector2(x + 4f, 2f);
            et.rectTransform.sizeDelta = new Vector2(anchoEt, 30f);
            Sombra(et);
            x += anchoEt + 38f;
        }
        x -= 38f - 30f;
        tira.sizeDelta = new Vector2(x, 76f);
        Puntadas(tira, 8f, new Color(0.96f, 0.86f, 0.62f, 0.55f));

        // Recordatorio pequeño cuando la tira está oculta
        RectTransform pista = Rect(raiz, "Ayuda_Pista", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        pista.anchoredPosition = new Vector2(0f, 292f);
        pista.sizeDelta = new Vector2(190f, 44f);
        sugerenciaAyuda = pista.gameObject;
        Tecla(pista, "H", 4f, 0);
        Text tp = Texto(pista, "Controles", 20, new Color(Crema.r, Crema.g, Crema.b, 0.85f), TextAnchor.MiddleLeft, Vector2.zero, new Vector2(120f, 30f), new Vector2(0f, 0.5f));
        tp.rectTransform.anchoredPosition = new Vector2(62f, 2f);
        Sombra(tp);
        sugerenciaAyuda.SetActive(false);
    }

    void ConstruirCapas()
    {
        // Pausa
        capaPausa = Capa("Capa_Pausa", 0.55f);
        RectTransform pp = Tarjeta(capaPausa.GetComponent<RectTransform>(), new Vector2(620f, 330f));
        Texto(pp, "PAUSA", 64, Tinta, TextAnchor.UpperCenter, new Vector2(0f, -34f), new Vector2(560f, 80f), new Vector2(0.5f, 1f));
        Texto(pp, "Respira, piloto. El cielo puede esperar.", 24, Tinta, TextAnchor.UpperCenter,
            new Vector2(0f, -122f), new Vector2(560f, 36f), new Vector2(0.5f, 1f));
        txtPausaTeclas = Texto(pp, "[ Esc ] Reanudar     [ R ] Reiniciar     [ M ] Menú", 24, Cuero, TextAnchor.LowerCenter,
            new Vector2(0f, 40f), new Vector2(580f, 40f), new Vector2(0.5f, 0f));
        capaPausa.SetActive(false);

        // Resultado
        capaResultado = Capa("Capa_Resultado", 0.6f);
        RectTransform rp = Tarjeta(capaResultado.GetComponent<RectTransform>(), new Vector2(760f, 490f));
        txtResultadoTitulo = Texto(rp, "", 58, Tinta, TextAnchor.UpperCenter, new Vector2(0f, -36f), new Vector2(700f, 76f), new Vector2(0.5f, 1f));
        txtResultadoCuerpo = Texto(rp, "", 30, Tinta, TextAnchor.UpperCenter, new Vector2(0f, -140f), new Vector2(700f, 190f), new Vector2(0.5f, 1f));
        txtResultadoTeclas = Texto(rp, "", 24, Cuero, TextAnchor.LowerCenter, new Vector2(0f, 38f), new Vector2(720f, 40f), new Vector2(0.5f, 0f));
        // Estrellas ganadas (una por medalla)
        RectTransform fila = Rect(rp, "Estrellas", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        fila.anchoredPosition = new Vector2(0f, -336f);
        fila.sizeDelta = new Vector2(300f, 80f);
        filaEstrellas = fila.gameObject;
        estrellasResultado = new Image[ProgresoEstrellas.Maximo];
        for (int i = 0; i < estrellasResultado.Length; i++)
        {
            RectTransform e = Rect(fila, "Estrella_" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            e.anchoredPosition = new Vector2((i - 1) * 96f, 0f);
            e.sizeDelta = new Vector2(76f, 76f);
            Image im = e.gameObject.AddComponent<Image>();
            im.sprite = spEstrella; im.raycastTarget = false;
            Shadow sh = e.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sh.effectDistance = new Vector2(0f, -4f);
            estrellasResultado[i] = im;
        }
        filaEstrellas.SetActive(false);
        capaResultado.SetActive(false);
    }

    // =================================================================== piezas reutilizables
    GameObject Capa(string nombre, float oscuridad)
    {
        RectTransform r = Rect(raiz, nombre, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        r.offsetMin = r.offsetMax = Vector2.zero;
        Image im = r.gameObject.AddComponent<Image>();
        im.color = new Color(0.03f, 0.04f, 0.02f, oscuridad);
        return r.gameObject;
    }

    RectTransform Tarjeta(RectTransform padre, Vector2 tam)
    {
        RectTransform r = Rect(padre, "Tarjeta", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        r.sizeDelta = tam;
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spPergamino; im.type = Image.Type.Sliced; im.color = Color.white;
        Puntadas(r, 14f, new Color(Cuero.r, Cuero.g, Cuero.b, 0.75f));
        AñadirRemaches(r, Cuero, 18f);
        return r;
    }

    /// <summary>Panel de instrumentos: fondo oliva, borde de latón y remaches en las esquinas.</summary>
    RectTransform Panel(RectTransform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        RectTransform r = Rect(padre, nombre, ancla, ancla, ancla);
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = spPanel; im.type = Image.Type.Sliced; im.color = Color.white;
        im.raycastTarget = false;
        Shadow sombra = r.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sombra.effectDistance = new Vector2(0f, -6f);
        AñadirRemaches(r, Laton, 12f);
        return r;
    }

    void AñadirRemaches(RectTransform panel, Color color, float margen)
    {
        Vector2[] esquinas = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        foreach (Vector2 e in esquinas)
        {
            RectTransform r = Rect(panel, "Remache", e, e, new Vector2(0.5f, 0.5f));
            r.anchoredPosition = new Vector2((e.x > 0.5f ? -1f : 1f) * margen, (e.y > 0.5f ? -1f : 1f) * margen);
            r.sizeDelta = new Vector2(7f, 7f);
            Image im = r.gameObject.AddComponent<Image>();
            im.sprite = spCirculo; im.color = color; im.raycastTarget = false;
            remaches.Add(im);
        }
    }

    /// <summary>Barra con relleno controlado por anchorMax.x; con marcas cada 10 % si segmentada.</summary>
    RectTransform Barra(RectTransform padre, Vector2 pos, float ancho, float alto, out Image relleno, Color color, bool marcas)
    {
        RectTransform fondo = Rect(padre, "Barra", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        fondo.anchoredPosition = pos;
        fondo.sizeDelta = new Vector2(ancho, alto);
        Image fi = fondo.gameObject.AddComponent<Image>();
        fi.sprite = spBarra; fi.type = Image.Type.Sliced; fi.color = new Color(0.03f, 0.04f, 0.02f, 1f);
        fi.raycastTarget = false;

        RectTransform rel = Rect(fondo, "Relleno", Vector2.zero, new Vector2(1f, 1f), Vector2.zero);
        rel.offsetMin = new Vector2(3f, 3f); rel.offsetMax = new Vector2(-3f, -3f);
        relleno = rel.gameObject.AddComponent<Image>();
        relleno.sprite = spBarra; relleno.type = Image.Type.Sliced; relleno.color = color;
        relleno.raycastTarget = false;
        BrilloDeBarra(rel);

        // Las marcas van dentro del hueco de la barra, por encima del relleno.
        int cuantas = marcas ? 9 : 4;
        for (int i = 1; i <= cuantas; i++)
        {
            float t = i / (float)(cuantas + 1);
            RectTransform m = Rect(fondo, "Marca", new Vector2(t, 0f), new Vector2(t, 1f), new Vector2(0.5f, 0.5f));
            m.offsetMin = new Vector2(-1f, 3f); m.offsetMax = new Vector2(1f, -3f);
            Image mi = m.gameObject.AddComponent<Image>();
            mi.color = new Color(0.03f, 0.04f, 0.02f, 0.55f); mi.raycastTarget = false;
        }
        return rel;
    }

    RectTransform Banda(RectTransform padre, string nombre, Vector2 min, Vector2 max, Color color)
    {
        RectTransform r = Rect(padre, nombre, min, max, new Vector2(0.5f, 0.5f));
        r.offsetMin = r.offsetMax = Vector2.zero;
        Image im = r.gameObject.AddComponent<Image>();
        im.color = color; im.raycastTarget = false;
        return r;
    }

    Text Etiqueta(RectTransform padre, string texto, Vector2 pos, Vector2 tam, TextAnchor alineacion)
    {
        return Texto(padre, texto, 20, Laton, alineacion, pos, tam, new Vector2(0f, 1f));
    }

    /// <summary>pos es el desplazamiento desde el ancla (con pivote igual al ancla).</summary>
    Text Texto(RectTransform padre, string texto, int tamaño, Color color, TextAnchor alineacion,
               Vector2 pos, Vector2 tam, Vector2 ancla)
    {
        RectTransform r = Rect(padre, "Texto", ancla, ancla, ancla);
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        Text t = r.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.text = texto;
        t.fontSize = tamaño;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Sombra(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.8f);
        s.effectDistance = new Vector2(2f, -2f);
    }

    static RectTransform Rect(Transform padre, string nombre, Vector2 min, Vector2 max, Vector2 pivote)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = min; r.anchorMax = max; r.pivot = pivote;
        return r;
    }

    // =================================================================== sprites generados
    void CrearSprites()
    {
        // Paneles de instrumentos: chapa oliva con degradado y marco de latón biselado
        spPanel = Placa(64, 14f, 4f, new Color(0.19f, 0.23f, 0.13f, 0.93f), new Color(0.07f, 0.09f, 0.05f, 0.93f),
            new Color(0.93f, 0.76f, 0.40f, 1f), new Color(0.55f, 0.38f, 0.14f, 1f));
        spBarra = Redondeado(32, 8f, 0f, Color.white, Color.white);
        spCirculo = Redondeado(64, 32f, 0f, Color.white, Color.white);
        spAro = Redondeado(160, 80f, 5f, new Color(0f, 0f, 0f, 0f), Laton);
        spPergamino = Placa(64, 16f, 6f, new Color(0.96f, 0.88f, 0.67f, 1f), new Color(0.88f, 0.78f, 0.55f, 1f), Cuero, Cuero);
        // Placa de latón (títulos) y tecla (controles) y cuero (tira de ayuda)
        spPlaca = Placa(32, 7f, 2f, new Color(0.95f, 0.79f, 0.43f, 1f), new Color(0.66f, 0.47f, 0.19f, 1f),
            new Color(0.40f, 0.27f, 0.09f, 1f), new Color(0.30f, 0.20f, 0.07f, 1f));
        spTecla = Placa(32, 8f, 2.5f, new Color(0.99f, 0.95f, 0.84f, 1f), new Color(0.82f, 0.74f, 0.56f, 1f),
            new Color(0.34f, 0.22f, 0.10f, 1f), new Color(0.22f, 0.14f, 0.06f, 1f));
        spCuero = Placa(48, 14f, 3f, new Color(0.33f, 0.20f, 0.10f, 0.96f), new Color(0.20f, 0.11f, 0.05f, 0.96f),
            new Color(0.55f, 0.38f, 0.18f, 1f), new Color(0.13f, 0.07f, 0.03f, 1f));
        spPuntadaH = Puntada(true);
        spPuntadaV = Puntada(false);
        spBrillo = Brillo(128);
        spTriangulo = Triangulo(32);
        spEstrella = Estrella(96);
        spViñeta = Viñeta(128);
        spCristal = Cristal(128);
    }

    /// <summary>Rectángulo redondeado con degradado vertical y bisel (luz arriba, sombra abajo).</summary>
    static Sprite Placa(int tam, float radio, float borde, Color rellenoArriba, Color rellenoAbajo,
                        Color bordeArriba, Color bordeAbajo)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float medio = tam * 0.5f;
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            float v = (y + 0.5f) / tam; // 0 abajo, 1 arriba
            Color relleno = Color.Lerp(rellenoAbajo, rellenoArriba, v);
            Color contorno = Color.Lerp(bordeAbajo, bordeArriba, v);
            for (int x = 0; x < tam; x++)
            {
                float px = Mathf.Abs(x + 0.5f - medio) - (medio - radio);
                float py = Mathf.Abs(y + 0.5f - medio) - (medio - radio);
                float d = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude
                          + Mathf.Min(Mathf.Max(px, py), 0f) - radio;
                float cobertura = Mathf.Clamp01(0.5f - d);
                Color c = Color.Lerp(relleno, contorno, Mathf.Clamp01(0.5f + (d + borde)));
                // Filo de luz justo dentro del borde, más marcado arriba
                if (d <= -borde && d > -borde - 1.6f)
                    c = Color.Lerp(c, Color.white, 0.16f * v);
                c.a *= cobertura;
                pix[y * tam + x] = c;
            }
        }
        tex.SetPixels(pix);
        tex.Apply();
        float margen = Mathf.Ceil(radio) + 1f;
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(margen, margen, margen, margen));
    }

    /// <summary>Línea de puntadas (para repetir en mosaico), como la costura de la cartera de cuero del menú.</summary>
    static Sprite Puntada(bool horizontal)
    {
        int largo = 14, ancho = 4;
        Texture2D tex = new Texture2D(horizontal ? largo : ancho, horizontal ? ancho : largo, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        Color[] pix = new Color[tex.width * tex.height];
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
            {
                int a = horizontal ? x : y;      // a lo largo de la línea
                int b = horizontal ? y : x;      // a lo ancho
                bool encendido = a < 8 && (b == 1 || b == 2);
                pix[y * tex.width + x] = encendido ? Color.white : new Color(1f, 1f, 1f, 0f);
            }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    /// <summary>Reflejo de cristal para los relojes: una elipse suave en la parte alta.</summary>
    static Sprite Brillo(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float u = (x + 0.5f) / tam - 0.5f;
                float v = (y + 0.5f) / tam - 0.5f;
                float e = Mathf.Sqrt((u * u) / (0.34f * 0.34f) + ((v - 0.26f) * (v - 0.26f)) / (0.17f * 0.17f));
                float a = Mathf.Pow(Mathf.Clamp01(1f - e), 1.6f) * 0.30f;
                pix[y * tam + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Triángulo apuntando hacia arriba (flechas de las teclas).</summary>
    static Sprite Triangulo(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float alto = (y + 0.5f) / tam;               // 0 abajo, 1 arriba
                float mitad = (1f - alto) * 0.5f;            // semiancho a esa altura
                float dx = Mathf.Abs((x + 0.5f) / tam - 0.5f);
                float cobertura = Mathf.Clamp01((mitad - dx) * tam * 0.9f + 0.5f);
                pix[y * tam + x] = new Color(1f, 1f, 1f, alto > 0.04f && alto < 0.96f ? cobertura : 0f);
            }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Estrella de 5 puntas con bordes suavizados.</summary>
    static Sprite Estrella(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Vector2[] v = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float rad = (i % 2 == 0 ? 0.46f : 0.19f) * tam;
            v[i] = new Vector2(tam * 0.5f + Mathf.Cos(ang) * rad, tam * 0.5f + Mathf.Sin(ang) * rad - tam * 0.02f);
        }
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool dentro = false;
                float minD = float.MaxValue;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
                        dentro = !dentro;
                    Vector2 ab = v[j] - v[i];
                    float t = Mathf.Clamp01(Vector2.Dot(p - v[i], ab) / ab.sqrMagnitude);
                    minD = Mathf.Min(minD, Vector2.Distance(p, v[i] + ab * t));
                }
                float cobertura = Mathf.Clamp01((dentro ? 1f : -1f) * minD + 0.5f);
                pix[y * tam + x] = new Color(1f, 1f, 1f, cobertura);
            }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Rectángulo redondeado con borde (distancia con signo, bordes suavizados).</summary>
    static Sprite Redondeado(int tam, float radio, float borde, Color relleno, Color contorno)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float medio = tam * 0.5f;
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float px = Mathf.Abs(x + 0.5f - medio) - (medio - radio);
                float py = Mathf.Abs(y + 0.5f - medio) - (medio - radio);
                float d = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude
                          + Mathf.Min(Mathf.Max(px, py), 0f) - radio;
                float cobertura = Mathf.Clamp01(0.5f - d);
                Color baseColor = (borde > 0f && d > -borde) ? contorno : relleno;
                // Mezcla suave entre contorno y relleno para evitar dientes de sierra
                if (borde > 0f)
                    baseColor = Color.Lerp(relleno, contorno, Mathf.Clamp01(0.5f + (d + borde)));
                baseColor.a *= cobertura;
                pix[y * tam + x] = baseColor;
            }
        }
        tex.SetPixels(pix);
        tex.Apply();
        float margen = Mathf.Ceil(radio) + 1f;
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(margen, margen, margen, margen));
    }

    /// <summary>Sombreado radial para dar volumen a los relojes (transparente al centro, oscuro en el borde).</summary>
    static Sprite Cristal(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Color[] pix = new Color[tam * tam];
        float medio = tam * 0.5f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float d = new Vector2(x + 0.5f - medio, y + 0.5f - medio).magnitude / medio;
                pix[y * tam + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0.55f, 1f, d) * 0.55f);
            }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite Viñeta(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pix = new Color[tam * tam];
        float medio = tam * 0.5f;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = new Vector2(x + 0.5f - medio, y + 0.5f - medio).magnitude / medio;
                float a = Mathf.SmoothStep(0.45f, 1.1f, d);
                pix[y * tam + x] = new Color(0.85f, 0.08f, 0.05f, a * 0.55f);
            }
        }
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }
}
