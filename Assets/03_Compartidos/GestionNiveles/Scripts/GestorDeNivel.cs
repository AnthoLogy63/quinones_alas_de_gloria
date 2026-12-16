using UnityEngine;
using UnityEngine.SceneManagement;

public enum EstadoNivel { Preparando, Jugando, Completado, Fallido, SegundaOportunidad }

/// <summary>
/// Reglas de victoria/derrota de un nivel. Cada escena de nivel lleva uno.
/// Diseño de niveles solo coloca obstáculos y la plataforma de llegada;
/// interfaces y audio reaccionan a <see cref="EventosDeJuego"/>.
/// </summary>
[DefaultExecutionOrder(-50)]
public class GestorDeNivel : MonoBehaviour
{
    public static GestorDeNivel Instancia { get; private set; }

    public ReglasDeJuego reglas;
    public NaveJugador nave;
    [Tooltip("Opcional. Si está vacío, se busca en la escena; sin él, el nivel falla al máximo de colisiones.")]
    public SegundaOportunidad segundaOportunidad;

    public EstadoNivel Estado { get; private set; } = EstadoNivel.Preparando;
    public MotivoDerrota UltimaDerrota { get; private set; }
    public ResultadoNivel UltimoResultado { get; private set; }

    private float tiempoSinCombustible;
    private PlataformaDeLlegada meta;

    void Awake()
    {
        Instancia = this;
        if (reglas == null)
            reglas = ReglasDeJuego.Defecto;
    }

    void OnEnable()
    {
        EventosDeJuego.ColisionesCambiadas += AlCambiarColisiones;
    }

    void OnDisable()
    {
        EventosDeJuego.ColisionesCambiadas -= AlCambiarColisiones;
    }

    void OnDestroy()
    {
        if (Instancia == this)
            Instancia = null;
    }

    void Start()
    {
        if (nave == null)
            nave = FindFirstObjectByType<NaveJugador>();
        if (segundaOportunidad == null)
            segundaOportunidad = FindFirstObjectByType<SegundaOportunidad>();

        if (nave == null)
        {
            Debug.LogError("GestorDeNivel: no hay NaveJugador en la escena.");
            enabled = false;
            return;
        }

        nave.Inicializar(reglas, ProgresoJugador.CombustibleInicialDeNivel(reglas));
        meta = FindFirstObjectByType<PlataformaDeLlegada>();

        // Todo nivel lleva 3 medallas y HUD, aunque la escena no los traiga.
        ColeccionablesDeNivel medallas = FindFirstObjectByType<ColeccionablesDeNivel>();
        if (medallas == null)
            medallas = gameObject.AddComponent<ColeccionablesDeNivel>();
        medallas.Colocar(nave);
        if (FindFirstObjectByType<HudDeJuego>() == null)
            gameObject.AddComponent<HudDeJuego>();

        Estado = EstadoNivel.Jugando;
        EventosDeJuego.RaiseNivelIniciado();
    }

    void Update()
    {
        if (Estado != EstadoNivel.Jugando)
            return;

        if (nave.transform.position.y < reglas.alturaMinimaFueraDeLimites)
        {
            Fallar(MotivoDerrota.FueraDeLimites);
            return;
        }

        if (meta != null && nave.transform.position.x >= meta.transform.position.x)
        {
            Completar();
            return;
        }

        // Sin combustible y casi detenido (en el suelo) = no puede continuar.
        bool varado = !nave.Combustible.TieneCombustible && nave.Cuerpo.linearVelocity.magnitude < 0.5f;
        tiempoSinCombustible = varado ? tiempoSinCombustible + Time.deltaTime : 0f;
        if (tiempoSinCombustible >= reglas.segundosSinCombustibleParaFallar)
            Fallar(MotivoDerrota.SinCombustible);
    }

    private void AlCambiarColisiones(int actuales, int maximo)
    {
        if (Estado != EstadoNivel.Jugando || actuales < maximo)
            return;

        if (segundaOportunidad != null && segundaOportunidad.Disponible)
        {
            Estado = EstadoNivel.SegundaOportunidad;
            segundaOportunidad.Iniciar(this, nave);
        }
        else
        {
            Fallar(MotivoDerrota.MaximoColisiones);
        }
    }

    /// <summary>Lo llama <see cref="SegundaOportunidad"/> al terminar: sigue el vuelo o falla el nivel.</summary>
    public void ResolverSegundaOportunidad(bool salvado)
    {
        if (Estado != EstadoNivel.SegundaOportunidad)
            return;

        Estado = EstadoNivel.Jugando;
        if (!salvado)
            Fallar(MotivoDerrota.MaximoColisiones);
    }

    public void Completar()
    {
        if (Estado != EstadoNivel.Jugando)
            return;

        Estado = EstadoNivel.Completado;
        nave.Detener();

        ResultadoNivel resultado = new ResultadoNivel
        {
            puntaje = nave.Puntaje.Actual,
            colisiones = nave.Colisiones.Actuales,
            combustibleSobrante = nave.Combustible.Actual,
            puntos = nave.Puntos != null ? nave.Puntos.Total : 0,
            coleccionables = ColeccionablesDeNivel.Instancia != null ? ColeccionablesDeNivel.Instancia.Recogidas : 0,
            coleccionablesTotal = ColeccionablesDeNivel.Instancia != null ? ColeccionablesDeNivel.Instancia.Total : 0
        };
        resultado.estrellas = ProgresoEstrellas.Calcular(resultado.coleccionables);
        resultado.mejorEstrellas = ProgresoEstrellas.Guardar(ProgresoEstrellas.NivelActual(), resultado.estrellas);
        UltimoResultado = resultado;
        ProgresoJugador.GuardarSobrante(resultado.combustibleSobrante);
        EventosDeJuego.RaiseNivelCompletado(resultado);
    }

    public void Fallar(MotivoDerrota motivo)
    {
        if (Estado != EstadoNivel.Jugando)
            return;

        Estado = EstadoNivel.Fallido;
        UltimaDerrota = motivo;
        nave.Detener();
        EventosDeJuego.RaiseNivelFallido(motivo);
    }

    public void ReiniciarNivel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Carga el nivel con el número siguiente (Nivel_03 → Nivel_04). Si no hay, vuelve al menú.</summary>
    public void SiguienteNivel()
    {
        int actual = ProgresoEstrellas.NivelActual();
        string siguiente = actual > 0 ? $"Nivel_{actual + 1:00}" : null;
        if (siguiente != null && Application.CanStreamedLevelBeLoaded(siguiente))
        {
            HangarDoorTransition.OmitirAperturaEnSiguienteEscena();
            SceneManager.LoadScene(siguiente);
        }
        else if (Application.CanStreamedLevelBeLoaded("MenuPrincipal"))
            SceneManager.LoadScene("MenuPrincipal");
        else
            Debug.Log("No hay más niveles en Build Settings.");
    }
}
