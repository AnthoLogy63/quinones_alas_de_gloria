using UnityEngine;

/// <summary>
/// Solo para pruebas: provoca la segunda oportunidad sin tener que chocar cinco veces.
/// Va en el mismo objeto que GestorDeNivel. Teclas: K simula el quinto impacto, U la rehabilita.
/// </summary>
[RequireComponent(typeof(GestorDeNivel))]
public class ProbadorSegundaOportunidad : MonoBehaviour
{
    private GestorDeNivel gestor;
    private GUIStyle estilo;

    void Awake() { gestor = GetComponent<GestorDeNivel>(); }

    void Update()
    {
        if (SegundaOportunidad.EnCurso)
            return;

        if (Input.GetKeyDown(KeyCode.K))
            SimularQuintoImpacto();
        if (Input.GetKeyDown(KeyCode.U))
            Rehabilitar();
    }

    /// <summary>Deja la nave en 4 colisiones y registra un impacto peligroso.</summary>
    public void SimularQuintoImpacto()
    {
        if (gestor.Estado != EstadoNivel.Jugando)
            return;

        ColisionesNave colisiones = gestor.nave.Colisiones;
        colisiones.Restaurar(4, 0f);
        colisiones.RegistrarImpacto(TipoColision.Peligrosa, gameObject);
    }

    /// <summary>Permite volver a usar la segunda oportunidad en esta partida.</summary>
    public void Rehabilitar()
    {
        if (gestor.segundaOportunidad != null)
            gestor.segundaOportunidad.Rehabilitar();
    }

    void OnGUI()
    {
        if (SegundaOportunidad.EnCurso)
            return;

        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            estilo.normal.textColor = Color.white;
            estilo.padding = new RectOffset(12, 12, 8, 8);
        }
        GUI.Box(new Rect(Screen.width - 315, 15, 300, 60),
            "K  Simular el quinto impacto\nU  Rehabilitar la cabina", estilo);
    }
}
