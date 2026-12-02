using UnityEngine;

/// <summary>
/// Obstáculo destruible: además de caer con las balas del jugador (vía
/// <see cref="Salud"/>), se destruye cuando la nave lo choca. La penalización
/// del choque la aplica <see cref="ColisionesNave"/> según el
/// <see cref="ObjetoColisionable"/> del mismo objeto (Peligrosa = resta puntaje
/// y suma una colisión; Segura = no penaliza).
/// </summary>
[RequireComponent(typeof(Collider))]
public class DestruibleAlContacto : MonoBehaviour
{
    private bool destruido;

    void OnCollisionEnter(Collision collision)
    {
        if (destruido || collision.collider.GetComponentInParent<NaveJugador>() == null)
            return;

        destruido = true;
        EventosDeJuego.RaiseEnemigoDestruido(gameObject);
        Destroy(gameObject);
    }
}
