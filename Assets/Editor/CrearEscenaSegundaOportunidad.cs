using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Genera el prefab de la cabina de "Segunda oportunidad" y su escena de pruebas, a partir
/// de PruebasMecanicas. Se puede ejecutar las veces que haga falta: actualiza lo que ya exista.
/// Menú: Alas de Gloria > Crear escena de pruebas de segunda oportunidad.
/// </summary>
public static class CrearEscenaSegundaOportunidad
{
    const string EscenaOrigen = "Assets/02_Niveles/Nivel_00_Pruebas/PruebasMecanicas.unity";
    const string EscenaDestino = "Assets/02_Niveles/Nivel_00_Pruebas/PruebasSegundaOportunidad.unity";
    const string Carpeta = "Assets/03_Compartidos/SegundaOportunidad/";
    const string RutaPrefab = Carpeta + "Prefabs/CabinaSegundaOportunidad.prefab";
    const string RutaModelo = Carpeta + "Modelos/Cabina.fbx";
    const string RutaFondo = Carpeta + "Modelos/Fondo.fbx";
    const string RutaAnimador = Carpeta + "Animaciones/Manos.controller";
    const string RutaCielo = "Assets/03_Compartidos/Entorno/Skyboxes/SKY_05_AmanecerTumbes.mat";
    const float Z = 0.5f; // plano de juego (la nave tiene Z congelado)

    [MenuItem("Alas de Gloria/Crear escena de pruebas de segunda oportunidad")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // La escena nueva se abre primero: el prefab se arma dentro de ella y no ensucia otras.
        EditorSceneManager.OpenScene(EscenaOrigen, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), EscenaDestino, false);

        GameObject prefab = CrearPrefab();
        CrearContenido(prefab);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Escena de pruebas creada: " + EscenaDestino);
    }

    // ---------------------------------------------------------------- prefab

    static GameObject CrearPrefab()
    {
        GameObject raiz = new GameObject("CabinaSegundaOportunidad");
        SegundaOportunidad mecanica = raiz.AddComponent<SegundaOportunidad>();

        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
        GameObject cabina = modelo != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(modelo, raiz.transform)
            : CrearCabinaGreybox(raiz.transform);
        cabina.name = "Cabina";

        Transform pivote = CrearEscenaDePruebas.Grupo(raiz.transform, "PivoteMareo");
        Transform ojo = cabina.transform.Find("Ojo_Piloto");
        if (ojo != null)
            pivote.SetPositionAndRotation(ojo.position, ojo.rotation);
        else
            pivote.position = new Vector3(0f, 1f, 0f);

        Transform luz = CrearEscenaDePruebas.Grupo(cabina.transform, "LuzCabina");
        luz.position = new Vector3(-0.1f, 1.28f, 0.12f);
        Light punto = luz.gameObject.AddComponent<Light>();
        punto.type = LightType.Point;
        punto.color = new Color(1f, 0.76f, 0.5f);
        punto.intensity = 0.45f;
        punto.range = 3f;

        mecanica.cabina = cabina;
        mecanica.pivoteMareo = pivote;
        mecanica.camaraCabina = CrearCamara(pivote);
        mecanica.manos = ConfigurarManos(cabina);
        CrearFondo(cabina.transform, pivote.position, mecanica);

        cabina.SetActive(false);
        raiz.transform.position = new Vector3(0f, 1000f, 0f); // lejos del juego: por las ventanas solo se ve el cielo

        CrearEscenaDePruebas.AsegurarCarpeta(Carpeta + "Prefabs");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        Object.DestroyImmediate(raiz);
        Debug.Log("Prefab de la cabina: " + RutaPrefab + (modelo != null ? " (modelo FBX)" : " (greybox)"));
        return prefab;
    }

    /// <summary>Paisaje de las ventanas: cielo, mar y nubes exportados de Blender.</summary>
    static void CrearFondo(Transform cabina, Vector3 ojo, SegundaOportunidad mecanica)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaFondo);
        if (modelo == null)
            return;

        Transform fondo = CrearEscenaDePruebas.Grupo(cabina, "Fondo");
        fondo.position = ojo;
        FondoCabina paisaje = fondo.gameObject.AddComponent<FondoCabina>();
        paisaje.mecanica = mecanica;
        paisaje.nubes = CrearEscenaDePruebas.Grupo(fondo, "Nubes");
        paisaje.nubes.localPosition = Vector3.zero;

        foreach (MeshFilter pieza in modelo.GetComponentsInChildren<MeshFilter>())
        {
            bool nube = pieza.name.StartsWith("Fondo_Nube");
            GameObject g = new GameObject(pieza.name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(nube ? paisaje.nubes : fondo, false);
            g.transform.localRotation = pieza.transform.localRotation;
            g.transform.localScale = pieza.transform.localScale;
            g.GetComponent<MeshFilter>().sharedMesh = pieza.sharedMesh;

            MeshRenderer dibujo = g.GetComponent<MeshRenderer>();
            dibujo.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                Carpeta + "Materiales/" + (nube ? "Fondo_Nubes" : pieza.name) + ".mat");
            dibujo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dibujo.receiveShadows = false;
            if (pieza.name == "Fondo_Mar")
            {
                paisaje.mar = dibujo;
                g.transform.localPosition = new Vector3(0f, -30f, 0f);
            }
        }
    }

    static Camera CrearCamara(Transform pivote)
    {
        GameObject objeto = new GameObject("CamaraCabina");
        objeto.transform.SetParent(pivote, false);
        Camera camara = objeto.AddComponent<Camera>();
        camara.usePhysicalProperties = true;
        camara.sensorSize = new Vector2(36f, 24f);
        camara.focalLength = 26f;
        camara.gateFit = Camera.GateFitMode.Horizontal;
        camara.nearClipPlane = 0.05f;
        camara.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camara.enabled = false; // la enciende SegundaOportunidad
        return camara;
    }

    /// <summary>Asigna el Animator Controller de las manos. Devuelve null si el modelo no trae los clips.</summary>
    static Animator ConfigurarManos(GameObject cabina)
    {
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(RutaModelo))
            if (asset is AnimationClip clip)
                clips[clip.name] = clip;

        if (!clips.ContainsKey("Aturdido") || !clips.ContainsKey("Despertar") || !clips.ContainsKey("Desmayo"))
            return null;

        AnimatorController controlador = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaAnimador);
        if (controlador == null)
        {
            CrearEscenaDePruebas.AsegurarCarpeta(Carpeta + "Animaciones");
            controlador = AnimatorController.CreateAnimatorControllerAtPath(RutaAnimador);
            controlador.AddParameter("Progreso", AnimatorControllerParameterType.Float);

            AnimatorStateMachine maquina = controlador.layers[0].stateMachine;
            AnimatorState aturdido = maquina.AddState("Aturdido");
            aturdido.motion = clips["Aturdido"];
            maquina.defaultState = aturdido;

            foreach (string nombre in new[] { "Despertar", "Desmayo" })
            {
                controlador.AddParameter(nombre, AnimatorControllerParameterType.Trigger);
                AnimatorState estado = maquina.AddState(nombre);
                estado.motion = clips[nombre];
                AnimatorStateTransition transicion = aturdido.AddTransition(estado);
                transicion.AddCondition(AnimatorConditionMode.If, 0f, nombre);
                transicion.hasExitTime = false;
                transicion.hasFixedDuration = true;
                transicion.duration = 0.15f;
            }
            AssetDatabase.SaveAssetIfDirty(controlador);
        }

        Animator animador = cabina.GetComponent<Animator>();
        if (animador == null)
            animador = cabina.AddComponent<Animator>();
        animador.runtimeAnimatorController = controlador;
        animador.applyRootMotion = false;
        return animador;
    }

    // Reemplazo provisional si todavía no está el modelo.
    static GameObject CrearCabinaGreybox(Transform padre)
    {
        Transform c = CrearEscenaDePruebas.Grupo(padre, "Cabina");
        Pieza(c, PrimitiveType.Cube, "Tablero", new Vector3(0f, 0.6f, 0.7f), new Vector3(1.1f, 0.4f, 0.05f), "GB_Gris");
        Pieza(c, PrimitiveType.Cube, "Marco_Izquierdo", new Vector3(-0.55f, 1.1f, 0.7f), new Vector3(0.05f, 0.7f, 0.05f), "GB_Marron");
        Pieza(c, PrimitiveType.Cube, "Marco_Derecho", new Vector3(0.55f, 1.1f, 0.7f), new Vector3(0.05f, 0.7f, 0.05f), "GB_Marron");
        Pieza(c, PrimitiveType.Cube, "Marco_Superior", new Vector3(0f, 1.45f, 0.7f), new Vector3(1.15f, 0.05f, 0.05f), "GB_Marron");
        Pieza(c, PrimitiveType.Cube, "Marco_Inferior", new Vector3(0f, 0.82f, 0.7f), new Vector3(1.15f, 0.05f, 0.05f), "GB_Marron");
        for (int i = 0; i < 3; i++)
            Pieza(c, PrimitiveType.Cylinder, "Reloj_0" + (i + 1), new Vector3(-0.35f + i * 0.17f, 0.67f, 0.66f), new Vector3(0.14f, 0.01f, 0.14f), "GB_Negro")
                .rotation = Quaternion.Euler(90f, 0f, 0f);
        Pieza(c, PrimitiveType.Cylinder, "Palanca", new Vector3(0f, 0.5f, 0.45f), new Vector3(0.05f, 0.2f, 0.05f), "GB_Negro");
        Pieza(c, PrimitiveType.Capsule, "Mano_Izquierda", new Vector3(-0.25f, 0.6f, 0.4f), new Vector3(0.09f, 0.1f, 0.09f), "GB_Marron");
        Pieza(c, PrimitiveType.Capsule, "Mano_Derecha", new Vector3(0.25f, 0.6f, 0.4f), new Vector3(0.09f, 0.1f, 0.09f), "GB_Marron");
        return c.gameObject;
    }

    static Transform Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 posicion, Vector3 escala, string material)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Compartidos/Greybox/Materials/" + material + ".mat");
        GameObject g = CrearEscenaDePruebas.Forma(tipo, nombre, padre, posicion, escala, m);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g.transform;
    }

    // ---------------------------------------------------------------- escena

    static void CrearContenido(GameObject prefab)
    {
        Transform raiz = new GameObject("--- PRUEBAS (generado) ---").transform;

        NaveJugador nave = CrearEscenaDePruebas.ConfigurarNave(CrearEscenaDePruebas.ObtenerPrefabProyectil());
        CrearEscenaDePruebas.ConfigurarSuelo();

        GameObject cabina = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        GestorDeNivel gestor = CrearEscenaDePruebas.Grupo(raiz, "GestorDeNivel").gameObject.AddComponent<GestorDeNivel>();
        gestor.reglas = CrearEscenaDePruebas.ObtenerReglas();
        gestor.nave = nave;
        gestor.segundaOportunidad = cabina.GetComponent<SegundaOportunidad>();
        gestor.gameObject.AddComponent<ProbadorSegundaOportunidad>();
        CrearEscenaDePruebas.ConfigurarAudio(gestor.gameObject);
        CrearEscenaDePruebas.Grupo(raiz, "HudDeJuego").gameObject.AddComponent<HudDeJuego>();

        // Pilares flotantes: ocupan de 12 a 20 m de altura.
        Transform obstaculos = CrearEscenaDePruebas.Grupo(raiz, "Obstaculos");
        Material material = CrearEscenaDePruebas.CrearMaterial("Prueba_Obstaculo", new Color(0.55f, 0.35f, 0.2f));
        for (int i = 0; i < 4; i++)
            CrearEscenaDePruebas.Peligroso(CrearEscenaDePruebas.Forma(PrimitiveType.Cube, "Pilar_" + (i + 1), obstaculos,
                new Vector3(120f + i * 40f, 16f, Z), new Vector3(3f, 8f, 3f), material));

        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(RutaCielo);
        DynamicGI.UpdateEnvironment();
    }
}
