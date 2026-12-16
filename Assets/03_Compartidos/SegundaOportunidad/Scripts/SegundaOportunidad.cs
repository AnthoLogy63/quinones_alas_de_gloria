using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public enum FaseSegundaOportunidad { Inactiva, Entrando, Despertando, Recuperado, Desmayado }

/// <summary>
/// Segunda oportunidad: al llegar al máximo de colisiones el juego se congela y pasa a la
/// cabina en primera persona. Hay que machacar una tecla para abrir los ojos antes de que se
/// acabe el tiempo. Si se logra, el vuelo sigue con algunas vidas; si no, el nivel falla.
/// Va en la raíz del prefab de la cabina; <see cref="GestorDeNivel"/> lo encuentra solo.
/// Todo corre con tiempo sin escalar, porque Time.timeScale vale 0 mientras dura.
/// </summary>
[DisallowMultipleComponent]
public class SegundaOportunidad : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Hijo con el modelo de la cabina. No puede ser este mismo objeto, porque se desactiva.")]
    public GameObject cabina;
    public Camera camaraCabina;
    [Tooltip("Padre de la cámara: se balancea con el mareo.")]
    public Transform pivoteMareo;
    [Tooltip("Opcional. Parámetros que usa si existen: float Progreso, triggers Despertar y Desmayo.")]
    public Animator manos;

    [Header("Despertar")]
    public KeyCode tecla = KeyCode.Space;
    public float sumaPorPulsacion = 0.08f;
    public float caidaPorSegundo = 0.20f;
    public float tiempoLimite = 6f;

    [Header("Al recuperarse")]
    public int vidasAlRevivir = 3;
    [Tooltip("Metros que sube la nave. Si ese hueco está ocupado, usa la altura libre más cercana.")]
    public float alturaDeReaparicion = 8f;
    public float velocidadDeReaparicion = 18f;
    public float segundosInvulnerable = 2.5f;
    [Tooltip("Segundos sin disparar, para que las últimas pulsaciones no salgan como balas.")]
    public float bloqueoDeDisparo = 0.6f;
    public bool unaVezPorNivel = true;
    [Tooltip("Recalcula el puntaje según las colisiones que quedan.")]
    public bool restaurarPuntaje = true;

    [Header("Audio (opcional: si falta un clip, se sintetiza)")]
    public AudioClip latido;
    public AudioClip pitido;
    public AudioClip golpe;

    /// <summary>true mientras la mecánica tiene el juego congelado.</summary>
    public static bool EnCurso { get; private set; }

    public FaseSegundaOportunidad Fase { get; private set; } = FaseSegundaOportunidad.Inactiva;
    /// <summary>Esfuerzo por despertar, de 0 a 1.</summary>
    public float Progreso { get; private set; }
    /// <summary>Cuánto están abiertos los ojos, de 0 a 1.</summary>
    public float Apertura { get; private set; }
    public float TiempoRestante { get; private set; }
    public bool Usada { get; private set; }
    public bool Disponible => isActiveAndEnabled && !EnCurso && cabina != null && camaraCabina != null
                              && !(unaVezPorNivel && Usada);

    // ---------------------------------------------------------------- tiempos
    const float DuracionEntrada = 1.4f, DuracionDestello = 0.15f, MomentoNegro = 0.7f;
    const float DuracionFinal = 1.2f, DuracionCorte = 0.2f;

    // ---------------------------------------------------------------- paleta (la misma de HudDeJuego)
    static readonly Color Oliva = new Color(0.11f, 0.14f, 0.08f, 0.97f);
    static readonly Color FondoBarra = new Color(0.03f, 0.04f, 0.02f, 1f);
    static readonly Color Laton = new Color(0.80f, 0.60f, 0.26f, 1f);
    static readonly Color Crema = new Color(0.97f, 0.91f, 0.74f, 1f);
    static readonly Color Ambar = new Color(0.98f, 0.74f, 0.22f, 1f);
    static readonly Color Rojo = new Color(0.88f, 0.26f, 0.20f, 1f);
    static readonly Color Tinta = new Color(0.22f, 0.13f, 0.06f, 1f);
    static readonly Color Parpado = new Color(0.035f, 0.012f, 0.010f, 1f);

    // ---------------------------------------------------------------- estado
    private GestorDeNivel gestor;
    private NaveJugador nave;
    private float tiempoFase, aperturaAlCambiar, faseLatido, pulso, brilloTecla, tiempoMareo;
    private bool enCabina;
    private readonly List<Camera> camarasApagadas = new List<Camera>();
    private readonly List<Canvas> canvasApagados = new List<Canvas>();
    private Vector3 posicionPivote;
    private Quaternion rotacionPivote;

    private Volume volumen;
    private AudioSource fuenteEfectos, fuentePitido;
    private AudioLowPassFilter filtro;

    private Canvas canvas;
    private Font fuente;
    private Sprite spBarra;
    private GameObject ojos, interfaz;
    private RectTransform parpadoSuperior, parpadoInferior, barraProgreso, barraTiempo;
    private Image negro, destello, vinetaRoja, teclaFondo, rellenoTiempo;
    private Text txtPorcentaje;

    // =================================================================== ciclo de vida
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstatico() { EnCurso = false; }

    void Awake()
    {
        if (cabina == gameObject)
        {
            Debug.LogError("SegundaOportunidad: 'cabina' debe ser un hijo, no la raíz del prefab.", this);
            cabina = null;
        }

        if (camaraCabina != null)
        {
            AudioListener oyente = camaraCabina.GetComponent<AudioListener>();
            if (oyente != null)
            {
                oyente.enabled = false;
                Destroy(oyente);
            }
            camaraCabina.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camaraCabina.enabled = false;
        }

        if (manos != null)
            manos.updateMode = AnimatorUpdateMode.UnscaledTime;
        if (cabina != null)
            cabina.SetActive(false);

        CrearInterfaz();
        CrearVolumen();
        CrearAudio();
    }

    void OnDisable() { Cancelar(); }
    void OnDestroy() { Cancelar(); }

    // Si el objeto desaparece a media mecánica (p. ej. al cambiar de escena), no deja el juego congelado.
    void Cancelar()
    {
        if (Fase == FaseSegundaOportunidad.Inactiva)
            return;

        RestaurarNivel();
        canvas.enabled = false;
        Fase = FaseSegundaOportunidad.Inactiva;
        EnCurso = false;
    }

    // =================================================================== API
    /// <summary>Congela el nivel y empieza la mecánica. Lo llama GestorDeNivel.</summary>
    public void Iniciar(GestorDeNivel gestorDeNivel, NaveJugador naveJugador)
    {
        if (!Disponible)
            return;

        gestor = gestorDeNivel;
        nave = naveJugador;
        EnCurso = true;
        Usada = true;
        Progreso = 0f;
        Apertura = 0f;
        TiempoRestante = tiempoLimite;
        faseLatido = pulso = brilloTecla = tiempoMareo = 0f;

        Time.timeScale = 0f;
        nave.Detener();

        canvas.enabled = true;
        ojos.SetActive(false);
        interfaz.SetActive(false);
        Alfa(negro, 0f);
        Alfa(destello, 1f);
        fuenteEfectos.PlayOneShot(golpe);

        CambiarFase(FaseSegundaOportunidad.Entrando);
        EventosDeJuego.RaiseSegundaOportunidadIniciada();
    }

    /// <summary>Suma una pulsación. Solo cuenta mientras el piloto intenta despertar.</summary>
    public void Pulsar()
    {
        if (Fase != FaseSegundaOportunidad.Despertando)
            return;

        Progreso = Mathf.Clamp01(Progreso + sumaPorPulsacion);
        brilloTecla = 1f;
    }

    /// <summary>Permite volver a usar la segunda oportunidad en este nivel.</summary>
    public void Rehabilitar() { Usada = false; }

    // =================================================================== bucle
    void Update()
    {
        // El tope evita que un tirón al cargar la cabina se coma el tiempo del jugador.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (Fase == FaseSegundaOportunidad.Inactiva)
        {
            // Tras volver al nivel, el negro del corte se disipa.
            if (canvas.enabled)
            {
                Alfa(negro, negro.color.a - dt / DuracionCorte);
                canvas.enabled = negro.color.a > 0f;
            }
            return;
        }

        tiempoFase += dt;
        switch (Fase)
        {
            case FaseSegundaOportunidad.Entrando: ActualizarEntrada(); break;
            case FaseSegundaOportunidad.Despertando: ActualizarDespertar(dt); break;
            default:
                if (ActualizarFinal())
                    return;
                break;
        }

        if (enCabina)
            ActualizarSensaciones(dt);
    }

    void CambiarFase(FaseSegundaOportunidad fase)
    {
        Fase = fase;
        tiempoFase = 0f;
        aperturaAlCambiar = Apertura;
        interfaz.SetActive(fase == FaseSegundaOportunidad.Despertando);
    }

    void ActualizarEntrada()
    {
        Alfa(destello, 1f - Mathf.InverseLerp(DuracionDestello, DuracionDestello * 2f, tiempoFase));

        if (!enCabina)
        {
            Alfa(negro, Mathf.InverseLerp(DuracionDestello, MomentoNegro, tiempoFase));
            if (tiempoFase >= MomentoNegro)
                EntrarEnCabina();
            return;
        }

        Alfa(negro, 1f - Mathf.InverseLerp(MomentoNegro, DuracionEntrada, tiempoFase));
        if (tiempoFase >= DuracionEntrada)
            CambiarFase(FaseSegundaOportunidad.Despertando);
    }

    void ActualizarDespertar(float dt)
    {
        if (Input.GetKeyDown(tecla))
            Pulsar();

        bool despierto = Progreso >= 1f;
        if (!despierto)
        {
            Progreso = Mathf.Max(0f, Progreso - caidaPorSegundo * dt);
            TiempoRestante = Mathf.Max(0f, TiempoRestante - dt);
        }
        EventosDeJuego.RaiseSegundaOportunidadProgreso(Progreso);

        // El párpado sigue al esfuerzo, pero pesa: cae un poco solo.
        float peso = 0.15f * Mathf.PerlinNoise(Time.unscaledTime * 1.5f, 7f);
        Apertura = Mathf.Lerp(Apertura, Progreso * (1f - peso), 1f - Mathf.Exp(-8f * dt));
        ActualizarIndicadores(dt);

        if (despierto)
            EmpezarFinal(FaseSegundaOportunidad.Recuperado, "Despertar");
        else if (TiempoRestante <= 0f)
            EmpezarFinal(FaseSegundaOportunidad.Desmayado, "Desmayo");
    }

    void EmpezarFinal(FaseSegundaOportunidad fase, string disparador)
    {
        CambiarFase(fase);
        if (TieneParametro(disparador, AnimatorControllerParameterType.Trigger))
            manos.SetTrigger(disparador);
    }

    /// <returns>true si la mecánica terminó en este fotograma.</returns>
    bool ActualizarFinal()
    {
        bool salvado = Fase == FaseSegundaOportunidad.Recuperado;
        float t = Mathf.Clamp01(tiempoFase / DuracionFinal);
        Apertura = Mathf.SmoothStep(aperturaAlCambiar, salvado ? 1f : 0f, t);
        Alfa(negro, Mathf.InverseLerp(DuracionFinal - DuracionCorte, DuracionFinal, tiempoFase));
        if (t < 1f)
            return false;

        Terminar(salvado);
        return true;
    }

    // =================================================================== entrada y salida de la cabina
    void EntrarEnCabina()
    {
        enCabina = true;

        foreach (Camera c in Camera.allCameras)
        {
            if (c == camaraCabina)
                continue;
            camarasApagadas.Add(c);
            c.enabled = false;
        }

        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c == canvas || !c.enabled || !c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay)
                continue;
            canvasApagados.Add(c);
            c.enabled = false;
        }

        if (pivoteMareo != null)
        {
            posicionPivote = pivoteMareo.localPosition;
            rotacionPivote = pivoteMareo.localRotation;
        }

        cabina.SetActive(true);
        camaraCabina.gameObject.SetActive(true);
        camaraCabina.enabled = true;
        ojos.SetActive(true);
        fuentePitido.Play();

        AudioListener oyente = FindFirstObjectByType<AudioListener>();
        if (oyente != null && oyente.GetComponent<AudioLowPassFilter>() == null)
            filtro = oyente.gameObject.AddComponent<AudioLowPassFilter>();
    }

    void RestaurarNivel()
    {
        foreach (Camera c in camarasApagadas)
            if (c != null)
                c.enabled = true;
        foreach (Canvas c in canvasApagados)
            if (c != null)
                c.enabled = true;
        camarasApagadas.Clear();
        canvasApagados.Clear();

        if (enCabina && pivoteMareo != null)
        {
            pivoteMareo.localPosition = posicionPivote;
            pivoteMareo.localRotation = rotacionPivote;
        }
        if (camaraCabina != null)
            camaraCabina.enabled = false;
        if (volumen != null)
            volumen.weight = 0f;
        if (fuentePitido != null)
            fuentePitido.Stop();
        if (filtro != null)
        {
            filtro.enabled = false;
            Destroy(filtro);
            filtro = null;
        }

        enCabina = false;
        Time.timeScale = 1f;
    }

    void Terminar(bool salvado)
    {
        RestaurarNivel();
        cabina.SetActive(false);
        ojos.SetActive(false);
        Alfa(destello, 0f);
        Alfa(negro, 1f);

        if (salvado)
        {
            gestor.ResolverSegundaOportunidad(true);
            RecolocarNave();
            nave.Control.ControlHabilitado = true;

            int vidas = Mathf.Clamp(vidasAlRevivir, 1, nave.Colisiones.Maximo);
            nave.Colisiones.Restaurar(nave.Colisiones.Maximo - vidas, segundosInvulnerable);
            if (restaurarPuntaje)
                nave.Puntaje.Fijar(gestor.reglas.puntajeInicial
                                   - gestor.reglas.puntajePerdidoPorColision * nave.Colisiones.Actuales);

            DisparoNave disparo = nave.GetComponent<DisparoNave>();
            if (disparo != null)
                disparo.Bloquear(bloqueoDeDisparo);
        }

        Fase = FaseSegundaOportunidad.Inactiva;
        EnCurso = false;
        EventosDeJuego.RaiseSegundaOportunidadTerminada(salvado);

        if (!salvado)
            gestor.ResolverSegundaOportunidad(false);
    }

    // =================================================================== reaparición
    void RecolocarNave()
    {
        Vector3 arriba = nave.Control.GravedadInvertida ? Vector3.down : Vector3.up;
        Vector3 destino = nave.Cuerpo.position + arriba * AlturaLibre(arriba);
        nave.transform.position = destino;
        nave.Cuerpo.position = destino;
        nave.Cuerpo.linearVelocity = new Vector3(velocidadDeReaparicion, 0f, 0f);
    }

    /// <summary>
    /// alturaDeReaparicion si ahí cabe la nave y tiene camino libre por delante; si no, la
    /// altura libre más cercana sin atravesar el suelo ni el techo del nivel.
    /// </summary>
    float AlturaLibre(Vector3 arriba)
    {
        const float paso = 2f, caminoLibre = 30f;

        Bounds caja = new Bounds(nave.Cuerpo.position, Vector3.one);
        foreach (Collider c in nave.GetComponentsInChildren<Collider>())
            if (!c.isTrigger)
                caja.Encapsulate(c.bounds);

        float maxima = DistanciaAlLimite(caja.center, arriba) - caja.extents.y;
        float minima = caja.extents.y - DistanciaAlLimite(caja.center, -arriba);
        Vector3 mitad = caja.extents + new Vector3(caminoLibre * 0.5f, 0f, 0f);

        for (int i = 0; i <= 20; i++)
        {
            for (int signo = 1; signo >= -1; signo -= 2)
            {
                float altura = alturaDeReaparicion + signo * i * paso;
                if (altura > maxima || altura < minima)
                    continue;
                Vector3 centro = caja.center + arriba * altura + Vector3.right * (caminoLibre * 0.5f);
                if (EstaLibre(centro, mitad))
                    return altura;
            }
        }
        return Mathf.Clamp(alturaDeReaparicion, Mathf.Min(0f, maxima), Mathf.Max(0f, maxima));
    }

    bool EstaLibre(Vector3 centro, Vector3 mitad)
    {
        foreach (Collider c in Physics.OverlapBox(centro, mitad, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            if (!c.transform.IsChildOf(nave.transform))
                return false;
        return true;
    }

    // Suelo y techo son colisiones seguras; los obstáculos peligrosos no limitan la búsqueda.
    float DistanciaAlLimite(Vector3 origen, Vector3 direccion)
    {
        float distancia = 400f;
        foreach (RaycastHit impacto in Physics.RaycastAll(origen, direccion, 400f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (impacto.transform.IsChildOf(nave.transform))
                continue;
            if (ObjetoColisionable.Clasificar(impacto.collider.gameObject, TipoColision.Segura) == TipoColision.Segura)
                distancia = Mathf.Min(distancia, impacto.distance);
        }
        return distancia;
    }

    // =================================================================== sensaciones: ojos, mareo, sonido
    void ActualizarSensaciones(float dt)
    {
        float cerrado = 1f - Apertura;

        // Los párpados entran desde arriba y abajo; a 0 se solapan en el centro.
        float borde = Mathf.Lerp(0.14f, 1.02f, Apertura);
        parpadoSuperior.anchorMin = new Vector2(0f, borde);
        parpadoSuperior.anchorMax = new Vector2(1f, borde + 1f);
        parpadoInferior.anchorMin = new Vector2(0f, -borde);
        parpadoInferior.anchorMax = new Vector2(1f, 1f - borde);

        volumen.weight = cerrado;

        if (pivoteMareo != null)
        {
            tiempoMareo += dt;
            float alabeo = Mathf.Sin(tiempoMareo * 1.3f) * 20f * cerrado;
            float x = (Mathf.PerlinNoise(tiempoMareo * 3f, 0f) - 0.5f) * 8f * cerrado;
            float y = (Mathf.PerlinNoise(0f, tiempoMareo * 3f) - 0.5f) * 8f * cerrado;
            pivoteMareo.localRotation = rotacionPivote * Quaternion.Euler(x, y, alabeo);
        }

        if (TieneParametro("Progreso", AnimatorControllerParameterType.Float))
            manos.SetFloat("Progreso", Progreso);

        // Latido: de 70 a 150 por minuto según se acaba el tiempo.
        float urgencia = 1f - Mathf.Clamp01(TiempoRestante / Mathf.Max(0.01f, tiempoLimite));
        faseLatido += dt * Mathf.Lerp(70f, 150f, urgencia) / 60f;
        if (faseLatido >= 1f)
        {
            faseLatido -= 1f;
            pulso = 1f;
            fuenteEfectos.PlayOneShot(latido);
        }
        pulso = Mathf.MoveTowards(pulso, 0f, dt * 2.5f);
        Alfa(vinetaRoja, (0.06f + 0.20f * pulso) * cerrado);

        fuentePitido.volume = 0.12f * cerrado;
        if (filtro != null)
            filtro.cutoffFrequency = 500f * Mathf.Pow(44f, Apertura); // 500 Hz -> 22 000 Hz
    }

    void ActualizarIndicadores(float dt)
    {
        barraProgreso.anchorMax = new Vector2(Progreso, 1f);
        txtPorcentaje.text = Mathf.RoundToInt(Progreso * 100f) + "%";

        float fraccion = Mathf.Clamp01(TiempoRestante / Mathf.Max(0.01f, tiempoLimite));
        barraTiempo.anchorMax = new Vector2(fraccion, 1f);
        rellenoTiempo.color = fraccion < 0.3f ? Rojo : Laton;

        brilloTecla = Mathf.MoveTowards(brilloTecla, 0f, dt / 0.12f);
        teclaFondo.color = Color.Lerp(Crema, Ambar, brilloTecla);
    }

    bool TieneParametro(string nombre, AnimatorControllerParameterType tipo)
    {
        if (manos == null || manos.runtimeAnimatorController == null || !manos.isActiveAndEnabled)
            return false;
        foreach (AnimatorControllerParameter p in manos.parameters)
            if (p.name == nombre && p.type == tipo)
                return true;
        return false;
    }

    // =================================================================== construcción: post-procesado y audio
    void CrearVolumen()
    {
        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();

        DepthOfField desenfoque = perfil.Add<DepthOfField>();
        desenfoque.mode.Override(DepthOfFieldMode.Gaussian);
        desenfoque.gaussianStart.Override(0f);
        desenfoque.gaussianEnd.Override(0.5f);
        desenfoque.gaussianMaxRadius.Override(1.5f);

        ColorAdjustments color = perfil.Add<ColorAdjustments>();
        color.saturation.Override(-70f);
        color.postExposure.Override(-1.5f);

        perfil.Add<Vignette>().intensity.Override(0.55f);
        perfil.Add<ChromaticAberration>().intensity.Override(0.6f);

        GameObject go = new GameObject("Volumen_SegundaOportunidad");
        go.transform.SetParent(transform, false);
        volumen = go.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 100f;
        volumen.weight = 0f;
        volumen.sharedProfile = perfil;
    }

    void CrearAudio()
    {
        if (latido == null)
            latido = Sintetizar("Latido", 0.45f, t => Golpe(t, 55f) + 0.7f * Golpe(t - 0.17f, 48f));
        if (pitido == null)
            pitido = Sintetizar("Pitido", 1f, t => Mathf.Sin(2f * Mathf.PI * 3900f * t));
        if (golpe == null)
        {
            System.Random azar = new System.Random(5);
            golpe = Sintetizar("Golpe", 0.7f, t => ((float)azar.NextDouble() * 2f - 1f) * Mathf.Exp(-7f * t) * 0.8f);
        }

        fuenteEfectos = CrearFuente();
        fuentePitido = CrearFuente();
        fuentePitido.clip = pitido;
        fuentePitido.loop = true;
        fuentePitido.volume = 0f;
        AjustesSonido.Registrar(fuenteEfectos, false);
        AjustesSonido.Registrar(fuentePitido, false);
    }

    AudioSource CrearFuente()
    {
        AudioSource f = gameObject.AddComponent<AudioSource>();
        f.playOnAwake = false;
        f.spatialBlend = 0f;
        f.bypassListenerEffects = true; // el filtro que apaga el resto del juego no les afecta
        return f;
    }

    static float Golpe(float t, float hz)
    {
        return t < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-22f * t) * Mathf.Clamp01(t * 200f);
    }

    static AudioClip Sintetizar(string nombre, float segundos, Func<float, float> onda)
    {
        const int hz = 44100;
        float[] muestras = new float[Mathf.RoundToInt(segundos * hz)];
        for (int i = 0; i < muestras.Length; i++)
            muestras[i] = Mathf.Clamp(onda(i / (float)hz), -1f, 1f);
        AudioClip clip = AudioClip.Create(nombre, muestras.Length, 1, hz, false);
        clip.SetData(muestras, 0);
        return clip;
    }

    // =================================================================== construcción: interfaz
    void CrearInterfaz()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        spBarra = CrearSprite(32, 9f, (u, v) =>
        {
            Vector2 d = new Vector2(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 32f - Vector2.one * 8f;
            return 0.5f - (Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - 8f);
        });
        // Borde en arco: más alto en el centro, para que la abertura tenga forma de almendra.
        Sprite spParpado = CrearSprite(256, 0f, (u, v) =>
        {
            float arco = 0.22f * (1f - (2f * u - 1f) * (2f * u - 1f));
            return Mathf.SmoothStep(0f, 1f, (v - arco) / 0.12f);
        });
        Sprite spVineta = CrearSprite(128, 0f, (u, v) =>
            Mathf.SmoothStep(0f, 1f, (new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f - 0.45f) / 0.65f));

        GameObject go = new GameObject("SegundaOportunidad_Canvas");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler escala = go.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        Transform raiz = go.transform;

        RectTransform capaOjos = Caja(raiz, "Ojos", Vector2.zero, Vector2.one);
        ojos = capaOjos.gameObject;
        parpadoSuperior = Imagen(capaOjos, "ParpadoSuperior", spParpado, Parpado).rectTransform;
        parpadoInferior = Imagen(capaOjos, "ParpadoInferior", spParpado, Parpado).rectTransform;
        parpadoInferior.localScale = new Vector3(1f, -1f, 1f);
        vinetaRoja = Imagen(capaOjos, "VinetaRoja", spVineta, new Color(0.85f, 0.08f, 0.05f, 0f));
        negro = Imagen(raiz, "Negro", null, Color.clear);
        destello = Imagen(raiz, "Destello", null, new Color(1f, 1f, 1f, 0f));

        RectTransform capaInterfaz = Caja(raiz, "Interfaz", Vector2.zero, Vector2.one);
        interfaz = capaInterfaz.gameObject;

        // Tiempo, arriba
        RectTransform tiempo = Panel(capaInterfaz, "Panel_Tiempo", new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(640f, 74f));
        Texto(tiempo, "TIEMPO", 20, Laton, TextAnchor.MiddleLeft, new Vector2(24f, -8f), new Vector2(200f, 28f));
        rellenoTiempo = Barra(tiempo, new Vector2(24f, -42f), new Vector2(592f, 16f), Laton);
        barraTiempo = rellenoTiempo.rectTransform;

        // Indicación y progreso, abajo
        RectTransform panel = Panel(capaInterfaz, "Panel_Despertar", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(640f, 140f));
        teclaFondo = Imagen(panel, "Tecla", spBarra, Crema);
        teclaFondo.type = Image.Type.Sliced;
        Colocar(teclaFondo.rectTransform, new Vector2(24f, -20f), new Vector2(180f, 52f));
        Texto(teclaFondo.rectTransform, tecla == KeyCode.Space ? "ESPACIO" : tecla.ToString().ToUpperInvariant(),
            28, Tinta, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(180f, 52f));
        Texto(panel, "Pulsa rápido para abrir los ojos", 24, Crema, TextAnchor.MiddleLeft, new Vector2(224f, -20f), new Vector2(392f, 52f));
        barraProgreso = Barra(panel, new Vector2(24f, -92f), new Vector2(500f, 26f), Ambar).rectTransform;
        txtPorcentaje = Texto(panel, "0%", 28, Crema, TextAnchor.MiddleRight, new Vector2(536f, -86f), new Vector2(80f, 38f));

        canvas.enabled = false;
    }

    static void Alfa(Image imagen, float alfa)
    {
        Color c = imagen.color;
        c.a = Mathf.Clamp01(alfa);
        imagen.color = c;
    }

    static RectTransform Caja(Transform padre, string nombre, Vector2 min, Vector2 max)
    {
        RectTransform r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre, false);
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    /// <summary>Coloca desde la esquina superior izquierda del padre.</summary>
    static void Colocar(RectTransform r, Vector2 pos, Vector2 tam)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
    }

    static Image Imagen(Transform padre, string nombre, Sprite sprite, Color color)
    {
        Image im = Caja(padre, nombre, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.color = color;
        im.raycastTarget = false;
        return im;
    }

    RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        Image im = Imagen(padre, nombre, spBarra, Oliva);
        im.type = Image.Type.Sliced;
        RectTransform r = im.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        return r;
    }

    /// <summary>Barra con relleno controlado por anchorMax.x.</summary>
    Image Barra(RectTransform padre, Vector2 pos, Vector2 tam, Color color)
    {
        Image fondo = Imagen(padre, "Barra", spBarra, FondoBarra);
        fondo.type = Image.Type.Sliced;
        Colocar(fondo.rectTransform, pos, tam);
        Image relleno = Imagen(fondo.transform, "Relleno", null, color);
        relleno.rectTransform.offsetMin = new Vector2(0f, 3f);
        relleno.rectTransform.offsetMax = new Vector2(0f, -3f);
        return relleno;
    }

    Text Texto(RectTransform padre, string texto, int tam, Color color, TextAnchor alineacion, Vector2 pos, Vector2 caja)
    {
        RectTransform r = Caja(padre, "Texto", Vector2.zero, Vector2.one);
        Colocar(r, pos, caja);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.text = texto;
        t.fontSize = tam;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Sprite blanco cuya transparencia sale de una función (u, v de 0 a 1).</summary>
    static Sprite CrearSprite(int tam, float margen, Func<float, float, float> alfa)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pix = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
                pix[y * tam + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alfa((x + 0.5f) / tam, (y + 0.5f) / tam)));
        tex.SetPixels(pix);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.one * margen);
    }
}
