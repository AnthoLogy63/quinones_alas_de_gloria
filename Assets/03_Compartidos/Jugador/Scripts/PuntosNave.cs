using UnityEngine;

/// <summary>
/// Puntos numéricos de la nave (aparte del puntaje en porcentaje, que baja con los
/// impactos). Se ganan con acrobacias y derribos; cada acción encadenada dentro de la
/// ventana de combo multiplica los puntos. Un impacto peligroso rompe el combo.
/// </summary>
public class PuntosNave : MonoBehaviour
{
    [Header("Puntos base")]
    public int puntosTonel = 100;
    public int puntosLooping = 250;
    public int puntosDerribo = 150;
    public int puntosRecolectable = 25;

    [Header("Combo")]
    [Tooltip("Segundos para encadenar la siguiente acción y subir el multiplicador.")]
    public float ventanaCombo = 4f;
    public int comboMaximo = 5;
    [Tooltip("Premio extra (fracción de los puntos base) al encadenar acrobacias distintas.")]
    public float bonoVariedad = 0.5f;

    public int Total { get; private set; }
    /// <summary>Multiplicador actual (0 = sin combo).</summary>
    public int Combo { get; private set; }
    /// <summary>Tiempo que le queda al combo, de 0 a 1.</summary>
    public float ComboRestante => Combo > 0 ? Mathf.Clamp01((finCombo - Time.time) / ventanaCombo) : 0f;

    private float finCombo;
    private bool hayUltimaAcrobacia;
    private TipoAcrobacia ultimaAcrobacia;
    private int colisionesPrevias;

    void OnEnable()
    {
        EventosDeJuego.AcrobaciaCompletada += AlCompletarAcrobacia;
        EventosDeJuego.EnemigoDestruido += AlDerribar;
        EventosDeJuego.ObjetoRecolectado += AlRecolectar;
        EventosDeJuego.ColisionesCambiadas += AlCambiarColisiones;
    }

    void OnDisable()
    {
        EventosDeJuego.AcrobaciaCompletada -= AlCompletarAcrobacia;
        EventosDeJuego.EnemigoDestruido -= AlDerribar;
        EventosDeJuego.ObjetoRecolectado -= AlRecolectar;
        EventosDeJuego.ColisionesCambiadas -= AlCambiarColisiones;
    }

    public void Reiniciar()
    {
        Total = 0;
        Combo = 0;
        hayUltimaAcrobacia = false;
        colisionesPrevias = 0;
        EventosDeJuego.RaisePuntos(Total);
    }

    void Update()
    {
        if (Combo > 0 && Time.time > finCombo)
        {
            Combo = 0;
            hayUltimaAcrobacia = false;
        }
    }

    void AlCompletarAcrobacia(TipoAcrobacia tipo)
    {
        int baseP = tipo == TipoAcrobacia.Looping ? puntosLooping : puntosTonel;
        Encadenar();

        int ganados = baseP * Combo;
        bool variado = hayUltimaAcrobacia && ultimaAcrobacia != tipo;
        if (variado)
            ganados += Mathf.RoundToInt(baseP * bonoVariedad);
        hayUltimaAcrobacia = true;
        ultimaAcrobacia = tipo;

        string nombre = tipo == TipoAcrobacia.Looping ? "LOOPING" : "TONEL";
        Sumar(variado ? nombre + " + VARIEDAD" : nombre, ganados);
    }

    void AlDerribar(GameObject enemigo)
    {
        Encadenar();
        Sumar("DERRIBO", puntosDerribo * Combo);
    }

    void AlRecolectar(GameObject objeto)
    {
        // Las medallas dan sus propios puntos, y cuentan para el combo sin multiplicarse.
        Coleccionable medalla = objeto != null ? objeto.GetComponent<Coleccionable>() : null;
        if (medalla != null)
        {
            Encadenar();
            Sumar("MEDALLA " + medalla.numero + "/" + ColeccionablesDeNivel.Cantidad, medalla.puntos);
            return;
        }

        Total += puntosRecolectable;
        EventosDeJuego.RaisePuntos(Total);
    }

    void AlCambiarColisiones(int actuales, int maximo)
    {
        if (actuales > colisionesPrevias)
        {
            Combo = 0;
            hayUltimaAcrobacia = false;
        }
        colisionesPrevias = actuales;
    }

    void Encadenar()
    {
        Combo = Mathf.Min(comboMaximo, Combo + 1);
        finCombo = Time.time + ventanaCombo;
    }

    void Sumar(string concepto, int puntos)
    {
        Total += puntos;
        EventosDeJuego.RaisePuntosGanados(concepto, puntos, Combo);
        EventosDeJuego.RaisePuntos(Total);
    }
}
