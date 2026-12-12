using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class ProfilingLabEnvironmentDiagnostic
{
    [MenuItem("Tools/Profiling Lab/Environment Diagnostic")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorUtility.DisplayDialog("Profiling Lab", "Diagnostic requires idle Edit Mode.", "OK"); return; }
        string result = "Application.productName=" + Application.productName + "\nApplication.companyName=" + Application.companyName + "\nApplication.persistentDataPath=" + Application.persistentDataPath + "\nApplication.dataPath=" + Application.dataPath + "\nApplication.identifier=" + Application.identifier + "\nApplication.unityVersion=" + Application.unityVersion + "\nPlayerSettings.productName=" + PlayerSettings.productName + "\nPlayerSettings.companyName=" + PlayerSettings.companyName + "\nisCompiling=" + EditorApplication.isCompiling + "\nisPlaying=" + EditorApplication.isPlaying + "\nenterPlayModeOptionsEnabled=" + EditorSettings.enterPlayModeOptionsEnabled + "\nenterPlayModeOptions=" + EditorSettings.enterPlayModeOptions + "\nrenderPipelineAsset=" + (GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.name : "null");
        for (int i = 0; i < SceneManager.sceneCount; i++) { var scene = SceneManager.GetSceneAt(i); result += "\nscene=" + scene.path + " dirty=" + scene.isDirty + " loaded=" + scene.isLoaded; }
        result += "\nVALIDATOR F45B11Slope.run=" + SessionState.GetBool("F45B11Slope.run", false) + " request=" + System.IO.File.Exists("Logs/F45B11Slope.request");
        result += "\nVALIDATOR EchoAfterlight.TripleRespawn.run=" + SessionState.GetBool("EchoAfterlight.TripleRespawn.run", false) + " request=" + System.IO.File.Exists("Logs/F41TripleRespawn.request");
        result += "\nVALIDATOR EchoAfterlight.BasicMemoryIntegration.run=" + SessionState.GetBool("EchoAfterlight.BasicMemoryIntegration.run", false) + " request=" + System.IO.File.Exists("Logs/F41BasicIntegration.request");
        Debug.Log("PROFILING_LAB_ENVIRONMENT_DIAGNOSTIC\n" + result);
        EditorUtility.DisplayDialog("Profiling Lab Environment", result, "OK");
    }
}