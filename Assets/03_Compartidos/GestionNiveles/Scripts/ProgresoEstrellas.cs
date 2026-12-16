using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Estrellas de cada nivel (0 a 3). Se ganan al completarlo: una por cada medalla
/// recogida. Se guarda la mejor marca en PlayerPrefs con la misma clave que lee el
/// selector de niveles (<c>Nivel_NN_Estrellas</c>), así que aparecen solas allí.
/// </summary>
public static class ProgresoEstrellas
{
    public const int Maximo = 3;

    /// <summary>Estrellas de una partida: una por medalla, hasta 3.</summary>
    public static int Calcular(int medallasRecogidas)
    {
        return Mathf.Clamp(medallasRecogidas, 0, Maximo);
    }

    /// <summary>Número del nivel de la escena actual ("Nivel_06" → 6), o 0 si no es un nivel numerado.</summary>
    public static int NivelActual()
    {
        string nombre = SceneManager.GetActiveScene().name;
        const string prefijo = "Nivel_";
        if (!nombre.StartsWith(prefijo))
            return 0;
        string numero = nombre.Substring(prefijo.Length);
        int fin = 0;
        while (fin < numero.Length && char.IsDigit(numero[fin]))
            fin++;
        return fin > 0 && int.TryParse(numero.Substring(0, fin), out int n) ? n : 0;
    }

    static string Clave(int nivel) => $"Nivel_{nivel:00}_Estrellas";

    public static int Mejor(int nivel)
    {
        return nivel > 0 ? Mathf.Clamp(PlayerPrefs.GetInt(Clave(nivel), 0), 0, Maximo) : 0;
    }

    /// <summary>Guarda las estrellas si superan la mejor marca. Devuelve la mejor marca resultante.</summary>
    public static int Guardar(int nivel, int estrellas)
    {
        if (nivel <= 0)
            return Mathf.Clamp(estrellas, 0, Maximo);

        int mejor = Mathf.Max(Mejor(nivel), Mathf.Clamp(estrellas, 0, Maximo));
        PlayerPrefs.SetInt(Clave(nivel), mejor);
        PlayerPrefs.Save();
        return mejor;
    }
}
