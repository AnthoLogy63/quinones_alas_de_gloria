using UnityEngine;

/// <summary>Stores narrative, visual, scene, and star-rating data for a single level in the selection submenu.</summary>
[CreateAssetMenu(fileName = "Nivel_01", menuName = "Alas de Gloria/Datos de Nivel")]
public sealed class NivelData : ScriptableObject
{
    [Header("Identificación")]
    public int numeroNivel = 1;
    public string tituloNivel;
    public string nombreEscena;

    [Header("Contenido Biográfico")]
    public string tituloImagen;
    [TextArea(5, 14)]
    public string historia;
    [TextArea(2, 4)]
    public string fraseConmemorativa;

    [Header("Referencias Visuales")]
    public Sprite imagenPreview;

    [Header("Progreso")]
    [Range(0, 3)]
    public int estrellasObtenidas;

    public int ObtenerEstrellas()
    {
        string key = $"Nivel_{numeroNivel:00}_Estrellas";
        return PlayerPrefs.HasKey(key) ? Mathf.Clamp(PlayerPrefs.GetInt(key), 0, 3) : Mathf.Clamp(estrellasObtenidas, 0, 3);
    }

    public void GuardarEstrellas(int cantidad)
    {
        int clamped = Mathf.Clamp(cantidad, 0, 3);
        estrellasObtenidas = clamped;
        PlayerPrefs.SetInt($"Nivel_{numeroNivel:00}_Estrellas", clamped);
        PlayerPrefs.Save();
    }
}
