using UnityEngine;

/// <summary>Audio listo para conectar desde OnClick y EventTrigger de la interfaz.</summary>
[DisallowMultipleComponent]
public class AudioDeMenu : MonoBehaviour
{
    public AudioClip musica;
    public bool musicaSoloSiNoHayOtra;
    public AudioClip hover;
    public AudioClip click;
    public AudioClip confirmar;
    public AudioClip volver;
    public AudioClip iniciar;
    public AudioClip abrirPausa;
    public AudioClip cerrarPausa;
    [Header("Puertas del hangar")]
    public AudioClip puertaAbrir;
    public AudioClip puertaCerrar;
    [Range(0f, 1f)] public float volumenPuertas = 0.55f;
    [Range(0f, 1f)] public float volumenMusica = 0.2f;
    [Range(0f, 1f)] public float volumenEfectos = 0.6f;

    private AudioSource fuenteMusica;
    private AudioSource fuenteEfectos;
    private AudioListener oyenteDesactivado;

    void Awake()
    {
        fuenteMusica = gameObject.AddComponent<AudioSource>();
        fuenteMusica.playOnAwake = false;
        fuenteMusica.spatialBlend = 0f;
        fuenteMusica.loop = true;
        fuenteMusica.volume = volumenMusica;
        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.playOnAwake = false;
        fuenteEfectos.spatialBlend = 0f;
        fuenteEfectos.volume = volumenEfectos;
        AjustesSonido.Registrar(fuenteMusica, true);
        AjustesSonido.Registrar(fuenteEfectos, false);
        EvitarOyenteDuplicado();
    }

    void OnEnable()
    {
        EvitarOyenteDuplicado();
        fuenteMusica.clip = musica;
        bool otraMusica = false;
        if (musicaSoloSiNoHayOtra)
            foreach (var otra in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (otra != fuenteMusica && otra.isPlaying && otra.clip != null && otra.clip.name.StartsWith("MUS_")) otraMusica = true;
        if (musica != null && isActiveAndEnabled && !otraMusica) fuenteMusica.Play();
    }

    void OnDisable()
    {
        if (fuenteMusica != null) fuenteMusica.Stop();
        if (fuenteEfectos != null) fuenteEfectos.Stop();
        if (oyenteDesactivado != null)
        {
            oyenteDesactivado.enabled = true;
            oyenteDesactivado = null;
        }
    }

    void EvitarOyenteDuplicado()
    {
        if (!musicaSoloSiNoHayOtra || !gameObject.scene.IsValid()) return;
        AudioListener local = null;
        bool hayOtro = false;
        foreach (var oyente in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            if (!oyente.isActiveAndEnabled) continue;
            if (oyente.gameObject.scene == gameObject.scene) local = oyente;
            else hayOtro = true;
        }
        if (hayOtro && local != null)
        {
            local.enabled = false;
            oyenteDesactivado = local;
        }
    }

    void Reproducir(AudioClip clip, float volumen = 1f)
    {
        if (clip != null && isActiveAndEnabled) fuenteEfectos.PlayOneShot(clip, Mathf.Clamp01(volumen));
    }

    public void Hover() => Reproducir(hover);
    public void Click() => Reproducir(click);
    public void Confirmar() => Reproducir(confirmar);
    public void Volver() => Reproducir(volver);
    public void Iniciar() => Reproducir(iniciar);
    public void AbrirPausa() => Reproducir(abrirPausa);
    public void CerrarPausa() => Reproducir(cerrarPausa);
    public void AbrirHangar() => Reproducir(puertaAbrir, volumenPuertas);
    public void CerrarHangar() => Reproducir(puertaCerrar, volumenPuertas);
}
