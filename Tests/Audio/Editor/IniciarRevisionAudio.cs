using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class IniciarRevisionAudio
{
    public static void Run()
    {
        var production=Enumerable.Range(1,9).Select(n=>$"Assets/02_Niveles/Nivel_{n:00}/Nivel_{n:00}.unity");
        var interfaces=new[]{"MenuPrincipal","SeleccionNiveles","Creditos","Configuracion","Pausa","NivelFallido"}.Select(n=>$"Assets/01_Interfaces/{n}/{n}.unity");
        var paths=interfaces.Concat(production).Concat(new[]{"Assets/02_Niveles/Nivel_00_Pruebas/PruebasSegundaOportunidad.unity"});
        EditorBuildSettings.scenes=paths.Where(File.Exists).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene("Assets/01_Interfaces/MenuPrincipal/MenuPrincipal.unity");
        SessionState.SetBool("AlasAudioSceneChecks",true);
        EditorApplication.EnterPlaymode();
    }
}
