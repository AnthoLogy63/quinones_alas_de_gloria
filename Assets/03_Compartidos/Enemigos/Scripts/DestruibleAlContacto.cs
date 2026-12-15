using UnityEngine;

/// <summary>
/// Obstáculo destruible: además de caer con las balas del jugador (vía
/// <see cref="Salud"/>), se destruye cuando la nave lo atraviesa. Es un trigger
/// para que el choque no frene la nave; la penalización se registra en
/// <see cref="ColisionesNave"/> según el <see cref="ObjetoColisionable"/> del
/// mismo objeto (Peligrosa = resta puntaje y suma una colisión; Segura = no penaliza).
/// </summary>
[RequireComponent(typeof(Collider))]
public class DestruibleAlContacto : MonoBehaviour
{
    private bool destruido;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (destruido)
            return;

        NaveJugador nave = otro.GetComponentInParent<NaveJugador>();
        if (nave == null)
            return;

        destruido = true;
        TipoColision tipo = ObjetoColisionable.Clasificar(gameObject, TipoColision.Peligrosa);
        nave.Colisiones.RegistrarImpacto(tipo, gameObject);
        EventosDeJuego.RaiseEnemigoDestruido(gameObject);
        Destroy(gameObject);
    }
}
