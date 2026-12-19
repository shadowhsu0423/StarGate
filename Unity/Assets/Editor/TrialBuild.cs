using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TrialBuild
{
    public static void Prepare()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sceneView = new GameObject("StarGate P0").AddComponent<ValleyView>();
        sceneView.terrainShader = Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard");
        sceneView.landscape = Shader.Find("StarGate/Highland");
        if (!sceneView.landscape) throw new System.Exception("Missing landscape shader");
        if (!sceneView.terrainShader) throw new System.Exception("Missing built-in lighting shader");
        if (!EditorSceneManager.SaveScene(scene, "Assets/Valley.unity"))
            throw new System.Exception("Could not save scene");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Valley.unity", true) };
    }

    public static void Windows()
    {
        Prepare();
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Valley.unity" },
            "Builds/StarGate.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed");
    }
}
