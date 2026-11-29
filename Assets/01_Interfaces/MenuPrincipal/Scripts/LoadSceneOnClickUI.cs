using UnityEngine;
using UnityEngine.EventSystems;

public class LoadSceneOnClickUI : MonoBehaviour, IPointerClickHandler
{
    public string scenePath = "Assets/02_Niveles/Nivel_01/Nivel_01.unity";
    public HangarDoorTransition transition;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (transition == null)
        {
            Debug.LogError("LoadSceneOnClickUI necesita la transición de hangar asignada.", this);
            return;
        }
        transition.CloseThenLoadScene(scenePath);
    }
}
