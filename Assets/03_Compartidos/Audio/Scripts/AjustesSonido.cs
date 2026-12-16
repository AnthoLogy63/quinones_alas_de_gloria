using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Preferencias independientes de música y efectos, conservando la mezcla de cada fuente.</summary>
public sealed class AjustesSonido : MonoBehaviour
{
    const string ClaveMusica = "Audio.Musica";
    const string ClaveEfectos = "Audio.Efectos";
    static AjustesSonido instancia;
    static bool cargado;
    static float musica = 1f, efectos = 1f;
    class Fuente { public AudioSource audio; public bool musical, explicita; public float baseVolumen, aplicado; }
    static readonly Dictionary<AudioSource, Fuente> fuentes = new Dictionary<AudioSource, Fuente>();
    readonly List<AudioSource> eliminadas = new List<AudioSource>();
    float proximaBusqueda;
    public static float Musica { get { AsegurarCargado(); return musica; } }
    public static float Efectos { get { AsegurarCargado(); return efectos; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { instancia = null; cargado = false; fuentes.Clear(); Recargar(); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Iniciar()
    {
        AsegurarCargado();
        if (instancia != null) return;
        instancia = new GameObject("Ajustes de sonido").AddComponent<AjustesSonido>();
        DontDestroyOnLoad(instancia.gameObject);
    }
    static void AsegurarCargado() { if (!cargado) Recargar(); }
    static float Sanear(float valor) => float.IsNaN(valor) || float.IsInfinity(valor) ? 1f : Mathf.Clamp01(valor);
    static bool EsClipMusical(AudioClip clip) => clip != null && clip.name.StartsWith("MUS_");

    public static void Recargar()
    {
        cargado = true;
        musica = Sanear(PlayerPrefs.GetFloat(ClaveMusica, 1f));
        efectos = Sanear(PlayerPrefs.GetFloat(ClaveEfectos, 1f));
        AplicarTodo();
    }
    public static void Establecer(bool esMusica, float valor)
    {
        AsegurarCargado();
        valor = Sanear(valor);
        if (esMusica) musica = valor; else efectos = valor;
        PlayerPrefs.SetFloat(esMusica ? ClaveMusica : ClaveEfectos, valor);
        AplicarTodo();
    }
    public static void Guardar() => PlayerPrefs.Save();
    public static void Registrar(AudioSource audio, bool esMusica) => RegistrarInterno(audio, esMusica, true);
    static void RegistrarInterno(AudioSource audio, bool esMusica, bool explicita)
    {
        AsegurarCargado();
        if (audio == null) return;
        if (fuentes.TryGetValue(audio, out var existente))
        {
            if (explicita) { existente.musical = esMusica; existente.explicita = true; Aplicar(existente); }
            else if (!existente.explicita && audio.clip != null)
            {
                bool clasificacion = EsClipMusical(audio.clip);
                if (existente.musical != clasificacion) { existente.musical = clasificacion; Aplicar(existente); }
            }
            return;
        }
        var f = new Fuente { audio = audio, musical = esMusica, explicita = explicita, baseVolumen = audio.volume, aplicado = audio.volume };
        fuentes.Add(audio, f); Aplicar(f);
    }
    static void Aplicar(Fuente f)
    {
        if (f.audio == null) return;
        // Respetar cambios de envolvente hechos por el juego (p. ej. pitido de cabina).
        if (!Mathf.Approximately(f.audio.volume, f.aplicado)) f.baseVolumen = f.audio.volume;
        f.aplicado = f.baseVolumen * (f.musical ? musica : efectos);
        f.audio.volume = f.aplicado;
    }
    static void AplicarTodo() { foreach (var f in fuentes.Values) Aplicar(f); }
    void OnEnable() { SceneManager.sceneLoaded += AlCargar; }
    void OnDisable() { SceneManager.sceneLoaded -= AlCargar; }
    void AlCargar(Scene scene, LoadSceneMode mode) { Buscar(); }
    void Buscar()
    {
        foreach (var audio in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            RegistrarInterno(audio, EsClipMusical(audio.clip), false);
    }
    void LateUpdate()
    {
        if (Time.unscaledTime >= proximaBusqueda) { Buscar(); proximaBusqueda = Time.unscaledTime + 0.25f; }
        eliminadas.Clear();
        foreach (var pair in fuentes) { if (pair.Key == null) eliminadas.Add(pair.Key); else Aplicar(pair.Value); }
        foreach (var audio in eliminadas) fuentes.Remove(audio);
    }
    void OnApplicationPause(bool pausa) { if (pausa) Guardar(); }
    void OnApplicationQuit() { Guardar(); }
}
