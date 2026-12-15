using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class LoadSceneOnClickUI : MonoBehaviour, IPointerClickHandler
{
    public string scenePath = "Assets/02_Niveles/Nivel_01/Nivel_01.unity";
    public HangarDoorTransition transition;
    public bool volverAPausaSiExiste;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (transition == null)
        {
            Debug.LogError("LoadSceneOnClickUI necesita la transición de hangar asignada.", this);
            return;
        }
        if (volverAPausaSiExiste && SceneManager.GetSceneByName("Pausa").isLoaded)
        {
            PausaMenuController pausa = FindFirstObjectByType<PausaMenuController>();
            if (pausa != null) pausa.PrepararRegresoDesdeConfiguracion();
            transition.CloseThenUnloadScene(gameObject.scene.name);
            return;
        }
        if (SceneManager.GetSceneByName("Pausa").isLoaded && scenePath.Contains("Configuracion"))
            SceneManager.sceneLoaded += ElevarConfiguracionSobrePausa;
        transition.CloseThenLoadScene(scenePath);
    }

    private void ElevarConfiguracionSobrePausa(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "Configuracion") return;
        SceneManager.sceneLoaded -= ElevarConfiguracionSobrePausa;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Canvas canvas in raiz.GetComponentsInChildren<Canvas>(true))
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 200;
            }
        }
    }
}
