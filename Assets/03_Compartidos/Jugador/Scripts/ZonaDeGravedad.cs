using UnityEngine;

/// <summary>
/// Trigger para los niveles: al entrar la nave se cambia la gravedad.
/// Poner en un objeto con Collider (isTrigger).
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZonaDeGravedad : MonoBehaviour
{
    public enum Efecto { Invertir, Normal, Alternar }

    public Efecto efecto = Efecto.Invertir;
    [Tooltip("Si está activo, la zona solo actúa la primera vez.")]
    public bool soloUnaVez = false;

    private bool usada;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (usada && soloUnaVez)
            return;

        ControlDeNave control = other.GetComponentInParent<ControlDeNave>();
        if (control == null)
            return;

        switch (efecto)
        {
            case Efecto.Invertir: control.EstablecerGravedadInvertida(true); break;
            case Efecto.Normal: control.EstablecerGravedadInvertida(false); break;
            default: control.InvertirGravedad(); break;
        }
        usada = true;
    }
}
