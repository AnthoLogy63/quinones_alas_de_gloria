using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Shows a pointing hand over clickable interface elements.</summary>
public sealed class InterfacePointerCursor : MonoBehaviour
{
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private PointerEventData pointer;
    private EventSystem pointerEvents;
    private Texture2D hand;
    private bool showingHand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (FindFirstObjectByType<InterfacePointerCursor>() != null) return;
        var owner = new GameObject("InterfacePointerCursor");
        DontDestroyOnLoad(owner);
        owner.AddComponent<InterfacePointerCursor>();
    }

    private void Awake()
    {
        hand = CreateHand();
    }

    private void LateUpdate()
    {
        string scene = SceneManager.GetActiveScene().name;
        bool pausaAbierta = SceneManager.GetSceneByName("Pausa").isLoaded;
        bool configuracionAbierta = SceneManager.GetSceneByName("Configuracion").isLoaded;
        bool nivelFallidoAbierto = SceneManager.GetSceneByName("NivelFallido").isLoaded;
        bool interfazValida = scene == "MenuPrincipal" || scene == "Creditos" || scene == "SeleccionNiveles" || scene == "Configuracion" || scene == "Pausa" || scene == "NivelFallido" || pausaAbierta || configuracionAbierta || nivelFallidoAbierto;
        EventSystem events = EventSystem.current;
        if (!interfazValida ||
            events == null || !Input.mousePresent || Cursor.lockState != CursorLockMode.None)
        {
            ShowHand(false);
            return;
        }

        if (pointer == null || pointerEvents != events)
        {
            pointerEvents = events;
            pointer = new PointerEventData(events);
        }
        pointer.position = Input.mousePosition;
        hits.Clear();
        events.RaycastAll(pointer, hits);

        bool clickable = false;
        // Only the foremost hit counts: overlays must block the hand as well as clicks.
        if (hits.Count > 0)
        {
            Selectable control = hits[0].gameObject.GetComponentInParent<Selectable>();
            if (control != null)
            {
                clickable = control.isActiveAndEnabled && control.IsInteractable();
            }
            else
            {
                clickable = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != null ||
                            ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject) != null ||
                            ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject) != null;
            }
        }
        ShowHand(clickable);
    }

    private void ShowHand(bool value)
    {
        if (showingHand == value) return;
        showingHand = value;
        Cursor.SetCursor(value ? hand : null, value ? new Vector2(8f, 1f) : Vector2.zero, CursorMode.Auto);
    }

    private void OnDisable()
    {
        ShowHand(false);
    }

    private void OnDestroy()
    {
        ShowHand(false);
        if (hand != null) Destroy(hand);
    }

    private static Texture2D CreateHand()
    {
        // Compact pixel silhouette; one black outline keeps it readable on either background.
        string[] rows =
        {
            "",
            "        XX",
            "       XXXX",
            "       XXXX",
            "       XXXX",
            "       XXXX",
            "       XXXX",
            "       XXXX",
            "       XXXX",
            "       XXXX XXX",
            "       XXXXXXXXX XXX",
            "       XXXXXXXXXXXXXX XX",
            "       XXXXXXXXXXXXXXXXX",
            "       XXXXXXXXXXXXXXXXX",
            "   XX  XXXXXXXXXXXXXXXXX",
            "  XXXXXXXXXXXXXXXXXXXXXX",
            "  XXXXXXXXXXXXXXXXXXXXXX",
            "   XXXXXXXXXXXXXXXXXXXXX",
            "    XXXXXXXXXXXXXXXXXXXX",
            "     XXXXXXXXXXXXXXXXXXX",
            "      XXXXXXXXXXXXXXXXXX",
            "       XXXXXXXXXXXXXXXX",
            "        XXXXXXXXXXXXXX",
            "         XXXXXXXXXXXX",
            "         XXXXXXXXXXXX",
            "         XXXXXXXXXXXX"
        };
        const int size = 32;
        var pixels = new Color32[size * size];
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] != 'X') continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int px = x + dx;
                    int py = y + dy;
                    if (px >= 0 && px < size && py >= 0 && py < size)
                        pixels[(size - 1 - py) * size + px] = new Color32(20, 20, 20, 255);
                }
            }
        }
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
            if (rows[y][x] == 'X') pixels[(size - 1 - y) * size + x] = new Color32(255, 255, 255, 255);

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Interface pointing hand";
        texture.filterMode = FilterMode.Point;
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }
}
