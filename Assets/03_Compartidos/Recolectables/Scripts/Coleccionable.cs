using UnityEngine;

/// <summary>
/// Medalla coleccionable: cada nivel esconde 3. Da puntos al recogerla y cuenta
/// para el marcador "MEDALLAS" del HUD. Se dibuja sola (moneda dorada con halo),
/// sin modelos ni materiales; si el prefab ya trae un modelo hijo, usa ese.
/// </summary>
public class Coleccionable : Recolectable
{
    public int puntos = 500;
    [Tooltip("Número de medalla dentro del nivel (1 a 3). Lo asigna ColeccionablesDeNivel.")]
    public int numero = 1;

    private Transform halo;
    private static Material materialMoneda, materialHalo;

    protected override void Awake()
    {
        base.Awake();
        velocidadGiro = 140f;
        if (transform.childCount == 0)
            ConstruirVisual();
    }

    void LateUpdate()
    {
        // El halo late y mira siempre a la cámara.
        if (halo == null)
            return;
        float s = 5.2f + Mathf.Sin(Time.time * 4f) * 0.5f;
        halo.localScale = new Vector3(s, s, 1f);
        if (Camera.main != null)
            halo.rotation = Camera.main.transform.rotation;
    }

    protected override bool AlRecolectar(NaveJugador nave)
    {
        return true;
    }

    void ConstruirVisual()
    {
        GameObject moneda = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        moneda.name = "Moneda";
        Destroy(moneda.GetComponent<Collider>());
        moneda.transform.SetParent(transform, false);
        moneda.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        moneda.transform.localScale = new Vector3(2.6f, 0.14f, 2.6f);
        moneda.GetComponent<Renderer>().sharedMaterial = MaterialMoneda();

        // Aro central en relieve
        GameObject aro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        aro.name = "Relieve";
        Destroy(aro.GetComponent<Collider>());
        aro.transform.SetParent(transform, false);
        aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        aro.transform.localScale = new Vector3(1.6f, 0.3f, 1.6f);
        aro.GetComponent<Renderer>().sharedMaterial = MaterialMoneda();

        GameObject h = GameObject.CreatePrimitive(PrimitiveType.Quad);
        h.name = "Halo";
        Destroy(h.GetComponent<Collider>());
        h.transform.SetParent(transform, false);
        Renderer r = h.GetComponent<Renderer>();
        r.sharedMaterial = MaterialHalo();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        halo = h.transform;
    }

    static Material MaterialMoneda()
    {
        if (materialMoneda != null)
            return materialMoneda;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Color oro = new Color(1f, 0.78f, 0.18f, 1f);
        materialMoneda = new Material(sh) { name = "MonedaOro", color = oro };
        if (materialMoneda.HasProperty("_BaseColor")) materialMoneda.SetColor("_BaseColor", oro);
        if (materialMoneda.HasProperty("_Metallic")) materialMoneda.SetFloat("_Metallic", 0.9f);
        if (materialMoneda.HasProperty("_Smoothness")) materialMoneda.SetFloat("_Smoothness", 0.75f);
        if (materialMoneda.HasProperty("_EmissionColor"))
        {
            materialMoneda.EnableKeyword("_EMISSION");
            materialMoneda.SetColor("_EmissionColor", new Color(0.55f, 0.35f, 0.04f));
        }
        return materialMoneda;
    }

    static Material MaterialHalo()
    {
        if (materialHalo != null)
            return materialHalo;

        const int tam = 64;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(tam * 0.5f - 0.5f, tam * 0.5f - 0.5f)) / (tam * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.55f;
                px[y * tam + x] = new Color(1f, 0.85f, 0.35f, a);
            }
        tex.SetPixels(px);
        tex.Apply();

        materialHalo = new Material(Shader.Find("Sprites/Default")) { name = "HaloMedalla", mainTexture = tex };
        return materialHalo;
    }
}
