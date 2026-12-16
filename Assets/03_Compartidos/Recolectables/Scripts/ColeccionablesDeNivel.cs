using UnityEngine;

/// <summary>
/// Coloca 3 medallas por nivel y lleva la cuenta. Lo crea GestorDeNivel solo, así
/// que todos los niveles lo tienen sin tocar la escena. Si el nivel quiere sus
/// propias posiciones, basta con añadir este componente y rellenar
/// <see cref="posiciones"/>; si no, reparte las medallas entre la salida y la
/// meta a distintas alturas, esquivando lo que haya en medio.
/// </summary>
public class ColeccionablesDeNivel : MonoBehaviour
{
    public static ColeccionablesDeNivel Instancia { get; private set; }

    public const int Cantidad = 3;

    [Tooltip("Opcional: posiciones de las 3 medallas. Vacío = colocación automática.")]
    public Transform[] posiciones;
    public int puntosPorMedalla = 500;

    [Header("Colocación automática")]
    [Tooltip("Dónde cae cada medalla entre la salida (0) y la meta (1).")]
    public float[] avance = { 0.28f, 0.55f, 0.8f };
    [Tooltip("Altura sobre el suelo de cada medalla.")]
    public float[] altura = { 13f, 24f, 17f };
    public float radioLibre = 3.5f;

    public int Recogidas { get; private set; }
    public int Total { get; private set; }

    void Awake()
    {
        Instancia = this;
    }

    void OnEnable()
    {
        EventosDeJuego.ObjetoRecolectado += AlRecolectar;
    }

    void OnDisable()
    {
        EventosDeJuego.ObjetoRecolectado -= AlRecolectar;
    }

    void OnDestroy()
    {
        if (Instancia == this)
            Instancia = null;
    }

    /// <summary>Crea las medallas. Lo llama GestorDeNivel al empezar.</summary>
    public void Colocar(NaveJugador nave)
    {
        Recogidas = 0;
        Total = 0;

        for (int i = 0; i < Cantidad; i++)
        {
            Vector3 pos = (posiciones != null && i < posiciones.Length && posiciones[i] != null)
                ? posiciones[i].position
                : PosicionAutomatica(nave, i);
            Crear(pos, i + 1);
        }
        EventosDeJuego.RaiseColeccionables(Recogidas, Total);
    }

    void Crear(Vector3 pos, int numero)
    {
        GameObject go = new GameObject("Medalla_" + numero);
        go.transform.position = pos;
        SphereCollider esfera = go.AddComponent<SphereCollider>();
        esfera.radius = 2.4f;
        Coleccionable c = go.AddComponent<Coleccionable>();
        c.numero = numero;
        c.puntos = puntosPorMedalla;
        Total++;
    }

    Vector3 PosicionAutomatica(NaveJugador nave, int i)
    {
        Vector3 inicio = nave.transform.position;
        PlataformaDeLlegada meta = FindFirstObjectByType<PlataformaDeLlegada>();
        float xFin = meta != null ? meta.transform.position.x : inicio.x + 300f;
        float t = avance[Mathf.Min(i, avance.Length - 1)];
        float x = Mathf.Lerp(inicio.x, xFin, t);
        float alto = altura[Mathf.Min(i, altura.Length - 1)];

        // Techo (si lo hay) y suelo en esa vertical, ignorando disparadores.
        const int capas = Physics.DefaultRaycastLayers;
        float techo = float.PositiveInfinity;
        if (Physics.Raycast(new Vector3(x, inicio.y + 8f, inicio.z), Vector3.up, out RaycastHit arriba, 700f,
                capas, QueryTriggerInteraction.Ignore))
            techo = arriba.point.y;

        float suelo = inicio.y;
        float origen = float.IsInfinity(techo) ? inicio.y + 300f : techo - 0.5f;
        if (Physics.Raycast(new Vector3(x, origen, inicio.z), Vector3.down, out RaycastHit abajo, 700f,
                capas, QueryTriggerInteraction.Ignore))
            suelo = abajo.point.y;

        float minimo = suelo + 6f;
        float maximo = float.IsInfinity(techo) ? float.PositiveInfinity : techo - 5f;
        if (maximo < minimo)
            maximo = minimo;
        float objetivo = Mathf.Clamp(suelo + alto, minimo, maximo);

        // Busca un hueco libre cerca de la altura deseada (primero hacia arriba, luego hacia abajo).
        Vector3 p = new Vector3(x, objetivo, inicio.z);
        for (int intento = 1; intento <= 12; intento++)
        {
            if (!Physics.CheckSphere(p, radioLibre, capas, QueryTriggerInteraction.Ignore))
                break;
            float desplazamiento = ((intento + 1) / 2) * 4f * (intento % 2 == 1 ? 1f : -1f);
            p.y = Mathf.Clamp(objetivo + desplazamiento, minimo, maximo);
        }
        return p;
    }

    void AlRecolectar(GameObject objeto)
    {
        if (objeto == null || objeto.GetComponent<Coleccionable>() == null)
            return;
        Recogidas++;
        EventosDeJuego.RaiseColeccionables(Recogidas, Total);
    }
}
