using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class TransicionFinalNivel10 : MonoBehaviour
{
    [Tooltip("Segundos entre cruzar la meta y el inicio de la cinemática.")]
    [Min(0f)] public float retraso = 6f;

    [Tooltip("Raíz desactivada con la cámara del video y el panel de homenaje.")]
    public GameObject raizCinematica;

    [Tooltip("Opcional. Escena que se carga cuando termina el Timeline (vacío = quedarse en el homenaje).")]
    public string escenaAlTerminar = "";

    private bool iniciada;

    void Awake()
    {
        if (raizCinematica != null)
            raizCinematica.SetActive(false);
    }

    void OnEnable()
    {
        EventosDeJuego.NivelCompletado += AlCompletar;
    }

    void OnDisable()
    {
        EventosDeJuego.NivelCompletado -= AlCompletar;
    }

    private void AlCompletar(ResultadoNivel resultado)
    {
        if (iniciada || raizCinematica == null)
            return;

        iniciada = true;
        StartCoroutine(Reproducir());
    }

    private IEnumerator Reproducir()
    {
        yield return new WaitForSecondsRealtime(retraso);
        while (HudDeJuego.PantallaDiarioActiva)
            yield return null;

        OcultarHud();
        SilenciarNivel();
        raizCinematica.SetActive(true);

        PlayableDirector director = raizCinematica.GetComponentInChildren<PlayableDirector>();
        if (director != null && !string.IsNullOrEmpty(escenaAlTerminar))
            director.stopped += _ => SceneManager.LoadScene(escenaAlTerminar);
    }

    private void OcultarHud()
    {
        HudDeJuego hud = FindFirstObjectByType<HudDeJuego>();
        if (hud != null)
            hud.enabled = false;

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas.isRootCanvas && !canvas.transform.IsChildOf(raizCinematica.transform))
                canvas.gameObject.SetActive(false);
        }
    }

    private void SilenciarNivel()
    {
        foreach (AudioSource fuente in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (!fuente.transform.IsChildOf(raizCinematica.transform))
                fuente.Stop();
        }
    }
}
