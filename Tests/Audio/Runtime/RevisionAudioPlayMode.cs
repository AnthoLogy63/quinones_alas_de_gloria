using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class RevisionAudioPlayMode : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    readonly List<string> errors = new List<string>();
    readonly List<string> findings = new List<string>();
    readonly List<string> editorDiagnostics = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartCheck()
    {
#if UNITY_EDITOR
        if (!SessionState.GetBool("AlasAudioSceneChecks", false)) return;
        SessionState.SetBool("AlasAudioSceneChecks", false);
        var runner = new GameObject("Revision aislada de audio");
        DontDestroyOnLoad(runner);
        runner.AddComponent<RevisionAudioPlayMode>();
#endif
    }

    IEnumerator Start()
    {
        AudioListener.volume = 0f; // Comprobar reproducción sin emitir sonido en el equipo del usuario.
        Application.logMessageReceived += Capture;
        var stack = new Stack<IEnumerator>();
        stack.Push(CheckAll());
        while (stack.Count > 0)
        {
            object next = null;
            bool finished = false;
            Exception failure = null;
            try
            {
                var current = stack.Peek();
                if (!current.MoveNext()) finished = true;
                else next = current.Current;
            }
            catch (Exception e) { failure = e; }
            if (failure != null) { Finish(false, failure.ToString()); yield break; }
            if (finished) stack.Pop();
            else if (next is IEnumerator nested) stack.Push(nested);
            else yield return next;
        }
        Finish(errors.Count == 0, string.Join("\n", errors));
    }

    void Capture(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
            if (trace.Contains("UnityEditor.Search.SearchDatabase")) editorDiagnostics.Add(message);
            else errors.Add(message + "\n" + trace);
        }
    }

    void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    void Pass(string text)
    {
        results.Add(text);
        Debug.Log("AUDIO_SCENE_PASS: " + text);
    }

    static AudioSource Source(Component target, string field) =>
        (AudioSource)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

    static bool PrivateBool(Component target, string field) =>
        (bool)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

    IEnumerator CheckAll()
    {
        yield return AuditAjustes();
        yield return null;
        yield return null;
        var doors = FindAnyObjectByType<HangarDoorTransition>();
        float deadline = Time.realtimeSinceStartup + 8f;
        var openingMenu = FindAnyObjectByType<AudioDeMenu>();
        Check(openingMenu != null && doors != null, "El menu necesita audio y puertas para esta prueba");
        yield return new WaitForSecondsRealtime(doors.holdSeconds + 0.1f);
        Check(Source(openingMenu, "fuenteEfectos").isPlaying, "FALTA AUDIO: las puertas del hangar se abren sin sonido");
        Pass("Puertas: efecto al comenzar apertura");
        while (doors != null && !doors.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
        var menu = FindAnyObjectByType<AudioDeMenu>();
        Check(menu != null, "Falta AudioDeMenu en la escena real de menú.");
        Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, "El menú necesita un solo AudioListener.");
        var music = Source(menu, "fuenteMusica");
        var effects = Source(menu, "fuenteEfectos");
        Check(music.isPlaying && music.loop && music.clip == menu.musica, "La música del menú no se está reproduciendo.");
        Pass("Menu: musica en bucle y AudioListener activos");
        var items = FindObjectsByType<MenuHoverUI>(FindObjectsSortMode.None);
        Check(items.Length == 5, "Se esperan cinco controles activos del menú.");
        foreach (var item in items)
        {
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            effects.Stop();
            item.OnPointerEnter(pointer);
            Check(effects.isPlaying, "Hover sin audio: " + item.transform.parent.name);
            item.OnPointerExit(pointer);
            effects.Stop();
            item.OnPointerClick(pointer);
            Check(effects.isPlaying, "Clic sin audio: " + item.transform.parent.name);
            Pass("Menu: hover y clic " + item.transform.parent.name);
        }

        effects.Stop();
        doors.CloseThenLoadScene("Assets/01_Interfaces/SeleccionNiveles/SeleccionNiveles.unity");
        Check(effects.isPlaying && !doors.IsReady, "El cierre de hangar debe reproducir su efecto");
        float closeDeadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name == "MenuPrincipal" && Time.realtimeSinceStartup < closeDeadline) yield return null;
        Check(SceneManager.GetActiveScene().name == "SeleccionNiveles", "El hangar no completo la transicion");
        Pass("Puertas: cierre con efecto y cambio de escena correcto");

        for (int level = 1; level <= 9; level++)
        {
            string path = $"Assets/02_Niveles/Nivel_0{level}/Nivel_0{level}.unity";
            Time.timeScale = 1f;
            ProgresoJugador.NuevaPartida();
            yield return SceneManager.LoadSceneAsync(path);
            var loadedPlane = FindAnyObjectByType<NaveJugador>();
            if (loadedPlane != null) { loadedPlane.Cuerpo.constraints = RigidbodyConstraints.FreezeAll; loadedPlane.Control.UsarEntradaExterna(0f,0f,false); }
            foreach (var automatico in FindObjectsByType<DisparadorAutomatico>(FindObjectsSortMode.None)) automatico.enabled = false;
            Time.timeScale = 1f;
            yield return null;
            yield return null;
            AudioListener.volume = 0f;
            var audio = FindAnyObjectByType<AudioDeNivel>();
            var manager = GestorDeNivel.Instancia;
            var plane = FindAnyObjectByType<NaveJugador>();
            Check(audio != null && manager != null && plane != null, "Faltan componentes de audio/juego en " + path + " escena="+SceneManager.GetActiveScene().name+" audio="+(audio!=null)+" gestor="+(manager!=null)+" nave="+(plane!=null));
            Check(manager.Estado == EstadoNivel.Jugando, "El nivel no se inicializó: " + path);
            foreach (var shooter in FindObjectsByType<DisparadorAutomatico>(FindObjectsSortMode.None)) shooter.enabled = false;
            plane.Cuerpo.constraints = RigidbodyConstraints.FreezeAll;
            plane.Control.UsarEntradaExterna(0f, 0f, false);
            Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, "AudioListener duplicado o ausente: " + path);
            music = Source(audio, "fuenteMusica");
            var ambient = Source(audio, "fuenteAmbiente");
            effects = Source(audio, "fuenteEfectos");
            Check(music.isPlaying && music.loop && music.clip == audio.musica, "Música detenida: " + path);
            Check(ambient.isPlaying && ambient.loop && ambient.clip == audio.ambiente, "Ambiente detenido: " + path);
            Pass($"Nivel {level}: musica y ambiente en reproduccion");
            Check(audio.musica.name == (level >= 6 ? "MUS_Combate" : "MUS_Nivel01_Tranquilo"), "Musica incorrecta en nivel " + level);
            Pass($"Nivel {level}: pista de musica correcta");

            var motor = plane.GetComponent<AudioSource>();
            Check(motor != null && motor.clip != null && motor.clip.name == "SFX_Avion_Motor_Loop" && motor.loop, "Motor sin clip/bucle: " + path);
            plane.Control.UsarEntradaExterna(1f, 0f, false);
            yield return new WaitForSecondsRealtime(0.35f);
            Check(plane.Control.MotorActivo && motor.isPlaying && motor.pitch > 0.8f, "Motor no responde a potencia: " + path);
            plane.Control.UsarEntradaExterna(-1f, 0f, false);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!plane.Control.MotorActivo && !motor.isPlaying, "Motor no se apaga al bajar potencia: " + path);
            plane.Control.UsarEntradaExterna(0f, 0f, false);
            Pass($"Nivel {level}: motor, tono segun potencia y apagado correctos");

            effects.Stop();
            int before = plane.Colisiones.Actuales;
            Check(plane.Colisiones.RegistrarImpacto(TipoColision.Peligrosa, gameObject), "No se registró impacto de prueba: " + path);
            Check(plane.Colisiones.Actuales == before + 1 && effects.isPlaying, "Impacto sin audio: " + path);
            effects.Stop();
            plane.Colisiones.RegistrarImpacto(TipoColision.Peligrosa, gameObject);
            Check(plane.Colisiones.Actuales == before + 1 && !effects.isPlaying, "La invulnerabilidad repite el impacto: " + path);
            Pass($"Nivel {level}: impacto e invulnerabilidad correctos");

            var pickup = FindAnyObjectByType<RecolectableCombustible>();
            Check(pickup != null, "No hay combustible recolectable: " + path);
            float beforeFuel = plane.Combustible.Actual;
            typeof(Recolectable).GetMethod("OnTriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(pickup, new object[] { plane.GetComponentInChildren<Collider>() });
            Check(plane.Combustible.Actual > beforeFuel && effects.isPlaying, "Recoger combustible sin audio: " + path);
            Pass($"Nivel {level}: combustible recogido con audio");

            effects.Stop();
            plane.Combustible.Consumir((plane.Combustible.Actual - 1f) / manager.reglas.consumoPorSegundo);
            Check(PrivateBool(audio, "avisoCombustibleEmitido") && effects.isPlaying, "Alarma de combustible no emitida: " + path);
            effects.Stop();
            plane.Combustible.Consumir(0.01f);
            Check(!effects.isPlaying, "La alarma se repite en cada consumo: " + path);
            Pass($"Nivel {level}: alarma de combustible sin repeticion continua");

            if (level >= 6)
            {
                foreach (var shooter in FindObjectsByType<Disparador>(FindObjectsSortMode.None))
                {
                    bool player = shooter.GetComponent<NaveJugador>() != null;
                    var playerInput = shooter.GetComponent<DisparoNave>();
                    if (player && (playerInput == null || !playerInput.enabled)) continue;
                    effects.Stop();
                    typeof(Disparador).GetField("proximoDisparo", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(shooter, 0f);
                    Check(shooter.Disparar(Vector3.up) && effects.isPlaying, "Disparo sin audio en nivel " + level + ": " + shooter.name);
                }
                Pass($"Nivel {level}: disparos reales de los emisores presentes con audio");
                var target = FindAnyObjectByType<Salud>();
                Check(target != null, "Faltan objetivos con salud en nivel " + level);
                effects.Stop();
                target.RecibirDanio(float.MaxValue, plane.gameObject);
                Check(effects.isPlaying, "Destruccion de enemigo/obstaculo sin audio en nivel " + level);
                Pass($"Nivel {level}: destruccion de objetivo con audio");
            }
            effects.Stop();
            bool previous = plane.Control.GravedadInvertida;
            plane.Control.InvertirGravedad();
            Check(plane.Control.GravedadInvertida != previous && effects.isPlaying, "La inversion de gravedad debe emitir audio en nivel " + level);
            effects.Stop();
            plane.Control.EstablecerGravedadInvertida(previous);
            Check(effects.isPlaying, "Restaurar gravedad debe emitir audio en nivel " + level);
            effects.Stop();
            plane.Control.EstablecerGravedadInvertida(previous);
            Check(!effects.isPlaying, "La gravedad no debe repetir el efecto sin cambiar de estado");
            Pass($"Nivel {level}: inversion/restauracion con audio y sin repeticion al mantener estado");

            manager.Completar();
            Check(manager.Estado == EstadoNivel.Completado && !music.isPlaying && !ambient.isPlaying && effects.isPlaying,
                "Victoria no detiene bucles o no reproduce jingle: " + path);
            Pass($"Nivel {level}: victoria con jingle y bucles detenidos");

            yield return SceneManager.LoadSceneAsync(path);
            yield return null;
            yield return null;
            manager = GestorDeNivel.Instancia;
            audio = FindAnyObjectByType<AudioDeNivel>();
            Check(FindObjectsByType<AudioDeNivel>(FindObjectsSortMode.None).Length == 1, "Audio duplicado al recargar: " + path);
            music = Source(audio, "fuenteMusica");
            ambient = Source(audio, "fuenteAmbiente");
            effects = Source(audio, "fuenteEfectos");
            manager.Fallar(MotivoDerrota.MaximoColisiones);
            Check(manager.Estado == EstadoNivel.Fallido && !music.isPlaying && !ambient.isPlaying && effects.isPlaying,
                "Derrota sin jingle o bucles activos: " + path);
            Pass($"Nivel {level}: derrota con jingle; recarga sin duplicados");
            yield return null;
            var resultadoScene = SceneManager.GetSceneByName("NivelFallido");
            if (resultadoScene.isLoaded) yield return SceneManager.UnloadSceneAsync(resultadoScene);
            Time.timeScale = 1f;
        }
        yield return AuditInterfaces();
        yield return AuditSecondChance();
    }

    IEnumerator AuditAjustes()
    {
        string[] keys = { "Audio.Musica", "Audio.Efectos" };
        bool[] had = { PlayerPrefs.HasKey(keys[0]), PlayerPrefs.HasKey(keys[1]) };
        float[] previous = { PlayerPrefs.GetFloat(keys[0], 1f), PlayerPrefs.GetFloat(keys[1], 1f) };
        var musical = gameObject.AddComponent<AudioSource>(); musical.volume = 0.4f;
        var fx = gameObject.AddComponent<AudioSource>(); fx.volume = 0.6f;
        try
        {
            AjustesSonido.Establecer(true, 1f); AjustesSonido.Establecer(false, 1f);
            AjustesSonido.Registrar(musical, true); AjustesSonido.Registrar(fx, false);
            yield return SceneManager.LoadSceneAsync("Assets/01_Interfaces/Configuracion/Configuracion.unity");
            yield return null;
            Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, "Configuracion abierta sola debe tener exactamente un AudioListener");
            var configAudio = FindAnyObjectByType<AudioDeMenu>();
            Check(configAudio != null && Source(configAudio, "fuenteMusica").isPlaying, "Configuracion debe reproducir musica de previsualizacion al entrar desde el menu");
            var needles = FindObjectsByType<OptionsNeedleMouseUI>(FindObjectsSortMode.None);
            OptionsNeedleMouseUI m = null, e = null;
            foreach (var n in needles) { if(n.name=="Aguja_Musica") m=n; if(n.name=="Aguja_Efectos") e=n; }
            Check(m!=null && e!=null, "Faltan controles reales de audio en Configuracion");
            Check(Mathf.Approximately(Mathf.DeltaAngle(0f, m.transform.localEulerAngles.z), -90f), "Con volumen 100%, la aguja debe apuntar a la derecha (100 = -90°)");
            m.EstablecerValor(0f); e.EstablecerValor(0.25f);
            Check(Mathf.Approximately(Mathf.DeltaAngle(0f, m.transform.localEulerAngles.z), 90f), "Con volumen 0%, la aguja debe apuntar a la izquierda (0 = +90°)");
            Check(Mathf.Approximately(musical.volume,0f) && Mathf.Approximately(fx.volume,0.15f), "Las agujas deben cambiar musica/efectos independientemente");
            Check(Mathf.Approximately(Source(configAudio, "fuenteMusica").volume, 0f) && Mathf.Approximately(Source(configAudio, "fuenteEfectos").volume, configAudio.volumenEfectos * 0.25f), "Configuracion debe reflejar volumen de musica y efectos al instante");
            m.EstablecerValor(0.5f);
            Check(Mathf.Approximately(Mathf.DeltaAngle(0f, m.transform.localEulerAngles.z), 0f), "Con volumen 50%, la aguja debe apuntar arriba (50 = 0°)");
            Check(Mathf.Approximately(musical.volume,0.2f), "Subir musica desde cero debe recuperar la mezcla original");
            AjustesSonido.Guardar(); AjustesSonido.Recargar();
            Check(Mathf.Approximately(AjustesSonido.Musica,0.5f) && Mathf.Approximately(AjustesSonido.Efectos,0.25f), "Los ajustes deben persistir al recargarlos");

            // Verificar apertura aditiva sobre un nivel en pausa (Time.timeScale == 0).
            yield return SceneManager.LoadSceneAsync("Assets/02_Niveles/Nivel_01/Nivel_01.unity");
            yield return null;
            var nivelAudio = FindAnyObjectByType<AudioDeNivel>();
            var nave = FindAnyObjectByType<NaveJugador>();
            var motor = nave != null ? nave.GetComponent<AudioSource>() : null;
            Check(nivelAudio != null && motor != null, "Nivel_01 necesita AudioDeNivel y motor para validar ajustes en pausa");
            Time.timeScale = 0f;
            yield return SceneManager.LoadSceneAsync("Assets/01_Interfaces/Configuracion/Configuracion.unity", LoadSceneMode.Additive);
            yield return null;
            int oyentesActivos = 0;
            foreach (var oyente in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (oyente.isActiveAndEnabled) oyentesActivos++;
            Check(oyentesActivos == 1, "Configuracion aditiva sobre nivel no debe duplicar AudioListener");
            var configAditivo = FindAnyObjectByType<AudioDeMenu>();
            Check(configAditivo != null && !Source(configAditivo, "fuenteMusica").isPlaying, "Configuracion desde pausa no debe iniciar una segunda pista musical");
            m = null; e = null;
            foreach (var n in FindObjectsByType<OptionsNeedleMouseUI>(FindObjectsSortMode.None)) { if(n.name=="Aguja_Musica") m=n; if(n.name=="Aguja_Efectos") e=n; }
            m.EstablecerValor(0.8f); e.EstablecerValor(0.4f);
            Check(Mathf.Approximately(Source(nivelAudio, "fuenteMusica").volume, nivelAudio.volumenMusica * 0.8f), "Ajustar musica en pausa debe actualizar el nivel en tiempo real");
            Check(Mathf.Approximately(Source(nivelAudio, "fuenteEfectos").volume, nivelAudio.volumenEfectos * 0.4f), "Ajustar efectos en pausa debe actualizar el nivel en tiempo real");
            Check(Mathf.Approximately(motor.volume, 0.35f * 0.4f), "Ajustar efectos en pausa debe actualizar el motor del avion");
            yield return SceneManager.UnloadSceneAsync("Configuracion");
            Time.timeScale = 1f;

            AjustesSonido.Establecer(true, 0.5f); AjustesSonido.Establecer(false, 0.25f); AjustesSonido.Guardar();
            yield return SceneManager.LoadSceneAsync("Assets/01_Interfaces/MenuPrincipal/MenuPrincipal.unity");
            yield return null;
            var menu=FindAnyObjectByType<AudioDeMenu>();
            Check(Mathf.Approximately(Source(menu,"fuenteMusica").volume,menu.volumenMusica*0.5f),"El menu nuevo debe respetar el volumen guardado");
            Check(Mathf.Approximately(Source(menu,"fuenteEfectos").volume,menu.volumenEfectos*0.25f),"El menu nuevo debe respetar el volumen de efectos guardado");
            Pass("Configuracion: agujas con direccion correcta (0 izq / 100 der), AudioListener unico, pausa aditiva y persistencia entre escenas");
        }
        finally
        {
            Time.timeScale = 1f;
            for(int i=0;i<keys.Length;i++) { if(had[i]) PlayerPrefs.SetFloat(keys[i],previous[i]); else PlayerPrefs.DeleteKey(keys[i]); }
            AjustesSonido.Recargar(); AjustesSonido.Guardar();
            Destroy(musical); Destroy(fx);
        }
    }

    IEnumerator AuditInterfaces()
    {
        foreach (string scene in new[]{"SeleccionNiveles","Creditos"})
        {
            yield return SceneManager.LoadSceneAsync("Assets/01_Interfaces/"+scene+"/"+scene+".unity");
            yield return null;
            yield return null;
            var doors=FindAnyObjectByType<HangarDoorTransition>();
            float deadline=Time.realtimeSinceStartup+8f;
            while(doors!=null && !doors.IsReady && Time.realtimeSinceStartup<deadline) yield return null;
            var menus=FindObjectsByType<AudioDeMenu>(FindObjectsSortMode.None);
            Check(menus.Length==1, scene+": debe haber un solo controlador de audio activo");
            var menu=menus[0];
            var music=Source(menu,"fuenteMusica");
            var effects=Source(menu,"fuenteEfectos");
            Check(music.isPlaying && music.loop && music.clip.name==(scene=="Creditos"?"MUS_Creditos":"MUS_Menu_Principal"),scene+": musica incorrecta o detenida");
            Check(menu.puertaAbrir!=null && menu.puertaCerrar!=null,scene+": clips de puerta sin asignar");
            Check(doors==null || doors.audioMenu==menu,scene+": hangar sin audio conectado");
            Pass(scene+": musica y puertas asignadas al controlador unico");
            var controls=FindObjectsByType<MenuHoverUI>(FindObjectsSortMode.None);
            Check(controls.Length==(scene=="Creditos"?1:11),scene+": numero inesperado de controles activos");
            foreach(var item in controls)
            {
                var linked=(AudioDeMenu)typeof(MenuHoverUI).GetField("audioMenu",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(item);
                Check(linked==menu,scene+": control sin audio asignado: "+item.name);
                var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
                effects.Stop(); item.OnPointerEnter(pointer);
                Check(effects.isPlaying,scene+": hover sin audio en "+item.name);
                item.OnPointerExit(pointer);
                effects.Stop(); item.OnPointerClick(pointer);
                Check(effects.isPlaying,scene+": clic sin audio en "+item.name);
            }
            Pass(scene+": hover y clic correctos en "+controls.Length+" controles");
        }
    }

    IEnumerator AuditSecondChance()
    {
        yield return SceneManager.LoadSceneAsync("Assets/02_Niveles/Nivel_00_Pruebas/PruebasSegundaOportunidad.unity");
        yield return null;
        yield return null;
        var probe = FindAnyObjectByType<ProbadorSegundaOportunidad>();
        var chance = FindAnyObjectByType<SegundaOportunidad>();
        Check(probe != null && chance != null && chance.Disponible, "No se puede comprobar la segunda oportunidad");
        Check(chance.latido != null && chance.pitido != null && chance.golpe != null, "Faltan clips generados de cabina");
        probe.SimularQuintoImpacto();
        Check(SegundaOportunidad.EnCurso && Source(chance, "fuenteEfectos").isPlaying, "Golpe de cabina no reproducido");
        yield return new WaitForSecondsRealtime(1.6f);
        Check(Source(chance, "fuentePitido").isPlaying, "Pitido de cabina no se reproduce");
        Pass("Segunda oportunidad: golpe, latido y pitido disponibles; golpe y pitido en reproduccion");
        float deadline = Time.realtimeSinceStartup + 4f;
        while (chance.Fase == FaseSegundaOportunidad.Despertando && Time.realtimeSinceStartup < deadline)
        {
            chance.Pulsar();
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.4f);
        Check(!SegundaOportunidad.EnCurso && !Source(chance, "fuentePitido").isPlaying, "El pitido no se detuvo al recuperar");
        Pass("Segunda oportunidad: audio restaurado tras recuperar");
    }

    [Serializable] class Report { public bool passed; public string unity; public string[] checks; public string failure; public string[] findings; public string[] editorDiagnostics; }
    void Finish(bool passed, string failure)
    {
        Application.logMessageReceived -= Capture;
        File.WriteAllText(Path.Combine(Application.dataPath, "../audio-scenes-result.json"),
            JsonUtility.ToJson(new Report { passed=passed, unity=Application.unityVersion, checks=results.ToArray(), failure=failure, findings=findings.ToArray(), editorDiagnostics=editorDiagnostics.ToArray() }, true));
        Debug.Log(passed ? "AUDIO_PLAYMODE_PASS" : "AUDIO_PLAYMODE_FAIL: " + failure);
#if UNITY_EDITOR
        EditorApplication.Exit(passed ? 0 : 1);
#endif
    }
}
