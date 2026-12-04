using UnityEngine;

/// <summary>
/// Paisaje que se ve por las ventanas durante la segunda oportunidad: el avión cae en picado
/// hacia el mar y se endereza a medida que el piloto abre los ojos. El fondo gira alrededor del
/// piloto; la cabina no se mueve. Usa tiempo sin escalar, porque el juego está congelado.
/// </summary>
public class FondoCabina : MonoBehaviour
{
    public SegundaOportunidad mecanica;
    public Renderer mar;
    public Transform nubes;

    [Header("Vuelo")]
    [Tooltip("Grados de morro abajo y de alabeo con los ojos cerrados.")]
    public float picado = 35f;
    public float alabeo = 20f;
    [Tooltip("Metros por segundo hacia el agua.")]
    public float velocidad = 45f;
    public float alturaInicial = 300f;
    public float alturaMinima = 60f;

    private const float UnidadesPorMetro = 0.1f; // escala de Fondo.fbx
    private static readonly int Avance = Shader.PropertyToID("_Avance");

    private MaterialPropertyBlock bloque;
    private Vector3 recorrido; // x sin usar, y = metros bajados, z = metros avanzados
    private float tiempo;

    void OnEnable()
    {
        recorrido = Vector3.zero;
        tiempo = 0f;
        Actualizar(0f);
    }

    void LateUpdate() { Actualizar(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); }

    void Actualizar(float dt)
    {
        // El avión sigue cayendo hasta que los ojos están a medio abrir.
        float caida = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, mecanica != null ? mecanica.Apertura : 0f));
        transform.localRotation = Quaternion.Inverse(Quaternion.Euler(picado * caida, 0f, -alabeo * caida));

        tiempo += dt;
        float angulo = picado * caida * Mathf.Deg2Rad;
        recorrido.y = Mathf.Min(recorrido.y + Mathf.Sin(angulo) * velocidad * dt, alturaInicial - alturaMinima);
        recorrido.z += Mathf.Cos(angulo) * velocidad * dt;

        if (nubes != null)
            nubes.localPosition = new Vector3(0f, recorrido.y, -recorrido.z) * UnidadesPorMetro;
        if (mar == null)
            return;

        mar.transform.localPosition = new Vector3(0f, (recorrido.y - alturaInicial) * UnidadesPorMetro, 0f);
        if (bloque == null)
            bloque = new MaterialPropertyBlock();
        bloque.SetVector(Avance, new Vector4(0f, recorrido.z, tiempo, 0f));
        mar.SetPropertyBlock(bloque);
    }
}
