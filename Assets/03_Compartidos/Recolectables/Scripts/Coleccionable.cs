using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Coleccionable de nivel: cada nivel esconde 3. Da puntos al recogerlo y cuenta para
/// el marcador del HUD (y para las estrellas del nivel). Se dibuja solo: una estrella
/// dorada con halo, del mismo ámbar que el HUD y con la forma de las estrellas del
/// menú. No necesita modelos ni materiales.
/// </summary>
public class Coleccionable : Recolectable
{
    public int puntos = 500;
    [Tooltip("Número del coleccionable dentro del nivel (1 a 3). Lo asigna ColeccionablesDeNivel.")]
    public int numero = 1;

    private Transform halo;
    private static Material materialOro, materialHalo;
    private static Mesh mallaEstrella;

    // Mismo ámbar que usa el HUD
    private static readonly Color Ambar = new Color(0.98f, 0.74f, 0.22f, 1f);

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
        float s = 5.4f + Mathf.Sin(Time.time * 4f) * 0.5f;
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
        GameObject estrella = new GameObject("Estrella");
        estrella.transform.SetParent(transform, false);
        estrella.AddComponent<MeshFilter>().sharedMesh = MallaEstrella();
        estrella.AddComponent<MeshRenderer>().sharedMaterial = MaterialOro();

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

    /// <summary>Estrella de 5 puntas extruida, con caras planas y el centro ligeramente abombado.</summary>
    static Mesh MallaEstrella()
    {
        if (mallaEstrella != null)
            return mallaEstrella;

        const float radioExterior = 1.9f, radioInterior = 0.78f, medioGrosor = 0.32f;
        Vector2[] borde = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float rad = i % 2 == 0 ? radioExterior : radioInterior;
            borde[i] = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
        }

        List<Vector3> vert = new List<Vector3>();
        List<Vector3> norm = new List<Vector3>();
        List<int> tri = new List<int>();

        void Triangulo(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            // La cara visible es la que tiene el producto cruz apuntando al observador.
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
            {
                Vector3 t = b; b = c; c = t;
            }
            int baseIdx = vert.Count;
            vert.Add(a); vert.Add(b); vert.Add(c);
            norm.Add(normal); norm.Add(normal); norm.Add(normal);
            tri.Add(baseIdx); tri.Add(baseIdx + 1); tri.Add(baseIdx + 2);
        }

        Vector3 frente = new Vector3(0f, 0f, medioGrosor * 1.6f);
        Vector3 fondo = new Vector3(0f, 0f, -medioGrosor * 1.6f);
        for (int i = 0; i < 10; i++)
        {
            Vector2 p = borde[i], q = borde[(i + 1) % 10];
            Vector3 pf = new Vector3(p.x, p.y, medioGrosor), qf = new Vector3(q.x, q.y, medioGrosor);
            Vector3 pb = new Vector3(p.x, p.y, -medioGrosor), qb = new Vector3(q.x, q.y, -medioGrosor);

            Vector3 nFrente = Vector3.Cross(qf - frente, pf - frente).normalized;
            if (nFrente.z < 0f) nFrente = -nFrente;
            Triangulo(frente, pf, qf, nFrente);

            Vector3 nFondo = Vector3.Cross(qb - fondo, pb - fondo).normalized;
            if (nFondo.z > 0f) nFondo = -nFondo;
            Triangulo(fondo, pb, qb, nFondo);

            Vector2 d = q - p;
            Vector3 lado = new Vector3(d.y, -d.x, 0f).normalized;
            Triangulo(pf, qf, qb, lado);
            Triangulo(pf, qb, pb, lado);
        }

        mallaEstrella = new Mesh { name = "EstrellaColeccionable" };
        mallaEstrella.SetVertices(vert);
        mallaEstrella.SetNormals(norm);
        mallaEstrella.SetTriangles(tri, 0);
        mallaEstrella.RecalculateBounds();
        return mallaEstrella;
    }

    static Material MaterialOro()
    {
        if (materialOro != null)
            return materialOro;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        materialOro = new Material(sh) { name = "EstrellaOro", color = Ambar };
        if (materialOro.HasProperty("_BaseColor")) materialOro.SetColor("_BaseColor", Ambar);
        if (materialOro.HasProperty("_Metallic")) materialOro.SetFloat("_Metallic", 0.8f);
        if (materialOro.HasProperty("_Smoothness")) materialOro.SetFloat("_Smoothness", 0.7f);
        if (materialOro.HasProperty("_EmissionColor"))
        {
            materialOro.EnableKeyword("_EMISSION");
            materialOro.SetColor("_EmissionColor", new Color(0.62f, 0.4f, 0.05f));
        }
        return materialOro;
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
                px[y * tam + x] = new Color(Ambar.r, Ambar.g, Ambar.b, a);
            }
        tex.SetPixels(px);
        tex.Apply();

        materialHalo = new Material(Shader.Find("Sprites/Default")) { name = "HaloEstrella", mainTexture = tex };
        return materialHalo;
    }
}
