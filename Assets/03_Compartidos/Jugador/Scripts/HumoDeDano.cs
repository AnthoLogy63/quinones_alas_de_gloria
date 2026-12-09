using UnityEngine;

/// <summary>
/// Muestra el daño del avión: cuantos más impactos, más humo (de gris claro a negro
/// espeso) y, cerca del final, llamas y chispas. Cada impacto lanza un chorro de
/// chispas. Se crea sola desde NaveJugador y no necesita modelos ni materiales.
/// </summary>
public class HumoDeDano : MonoBehaviour
{
    [Tooltip("Dónde sale el humo, como fracción de la longitud del avión desde el centro hacia la cola.")]
    public float posicionCola = 0.55f;

    private struct Etapa
    {
        public float humo;       // partículas por segundo
        public float tamano;
        public Color color;
        public float llamas;
        public float chispas;
    }

    private static readonly Etapa[] Etapas =
    {
        new Etapa { humo = 0f,  tamano = 1.5f, color = new Color(0.7f, 0.7f, 0.7f, 0f),    llamas = 0f,  chispas = 0f },
        new Etapa { humo = 10f, tamano = 1.8f, color = new Color(0.75f, 0.75f, 0.75f, 0.45f), llamas = 0f,  chispas = 0f },
        new Etapa { humo = 18f, tamano = 2.4f, color = new Color(0.55f, 0.55f, 0.55f, 0.6f),  llamas = 0f,  chispas = 0f },
        new Etapa { humo = 30f, tamano = 3.0f, color = new Color(0.32f, 0.32f, 0.32f, 0.7f), llamas = 0f,  chispas = 3f },
        new Etapa { humo = 48f, tamano = 3.8f, color = new Color(0.14f, 0.14f, 0.14f, 0.8f), llamas = 28f, chispas = 6f },
    };

    private ParticleSystem humo, llamas, chispas;
    private int actuales, maximo = 5;
    private int etapaActual;
    private bool creado;

    private static Material material;

    void OnEnable()
    {
        EventosDeJuego.ColisionesCambiadas += AlCambiarColisiones;
        EventosDeJuego.GravedadInvertidaCambiada += AlInvertirGravedad;
    }

    void OnDisable()
    {
        EventosDeJuego.ColisionesCambiadas -= AlCambiarColisiones;
        EventosDeJuego.GravedadInvertidaCambiada -= AlInvertirGravedad;
    }

    // Se crea en Start (no en Awake) para que el parpadeo de ColisionesNave no apague estas partículas.
    void Start()
    {
        Vector3 cola = PosicionDeCola();
        humo = Crear("Humo", cola);
        llamas = Crear("Llamas", cola);
        chispas = Crear("Chispas", cola);
        ConfigurarHumo();
        ConfigurarLlamas();
        ConfigurarChispas();
        creado = true;

        ControlDeNave control = GetComponent<ControlDeNave>();
        AjustarGravedad(control != null && control.GravedadInvertida);
        Aplicar(etapaActual);
    }

    void AlCambiarColisiones(int nuevas, int max)
    {
        bool golpe = nuevas > actuales;
        actuales = nuevas;
        maximo = Mathf.Max(1, max);

        etapaActual = Mathf.Clamp(Mathf.CeilToInt(4f * actuales / maximo), 0, Etapas.Length - 1);
        if (!creado)
            return;

        Aplicar(etapaActual);
        if (golpe)
            chispas.Emit(22);
    }

    void AlInvertirGravedad(bool invertida)
    {
        if (creado)
            AjustarGravedad(invertida);
    }

    void AjustarGravedad(bool invertida)
    {
        float signo = invertida ? -1f : 1f;
        var m = humo.main; m.gravityModifier = -0.12f * signo;
        m = llamas.main; m.gravityModifier = -0.45f * signo;
        m = chispas.main; m.gravityModifier = 0.9f * signo;
    }

    void Aplicar(int indice)
    {
        Etapa e = Etapas[indice];

        var m = humo.main;
        m.startSize = new ParticleSystem.MinMaxCurve(e.tamano * 0.7f, e.tamano * 1.2f);
        m.startColor = e.color;
        var em = humo.emission; em.rateOverTime = e.humo;

        em = llamas.emission; em.rateOverTime = e.llamas;
        em = chispas.emission; em.rateOverTime = e.chispas;
    }

    // ------------------------------------------------------------ creación
    Vector3 PosicionDeCola()
    {
        Bounds b = new Bounds(transform.position, Vector3.zero);
        bool hay = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer)
                continue;
            if (!hay) { b = r.bounds; hay = true; }
            else b.Encapsulate(r.bounds);
        }

        if (!hay)
            return new Vector3(-1f, 0f, 0f);

        Vector3 mundo = b.center - transform.right * (b.extents.x * posicionCola);
        return transform.InverseTransformPoint(mundo);
    }

    ParticleSystem Crear(string nombre, Vector3 local)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = local;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.35f;

        var em = ps.emission;
        em.rateOverTime = 0f;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = MaterialSuave();
        pr.sortingFudge = -1f;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;

        ps.Play();
        return ps;
    }

    void ConfigurarHumo()
    {
        var m = humo.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);

        var tam = humo.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(1f, 1.7f)));

        var col = humo.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    void ConfigurarLlamas()
    {
        var m = llamas.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        m.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2f);
        m.startColor = new Color(1f, 0.6f, 0.12f, 0.95f);

        var tam = llamas.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, 0.15f)));

        var col = llamas.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.05f), 0.45f), new GradientColorKey(new Color(0.5f, 0.1f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    void ConfigurarChispas()
    {
        var m = chispas.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 20f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f, 1f), new Color(1f, 0.5f, 0.1f, 1f));

        var col = chispas.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    // Círculo difuso generado por código; "Sprites/Default" siempre está incluido en las compilaciones.
    static Material MaterialSuave()
    {
        if (material != null)
            return material;

        const int tam = 64;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(tam * 0.5f - 0.5f, tam * 0.5f - 0.5f)) / (tam * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * tam + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        material = new Material(Shader.Find("Sprites/Default")) { name = "HumoSuave", mainTexture = tex };
        return material;
    }
}
