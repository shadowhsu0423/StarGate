using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using StarGate.Vault;

public static class VaultBuild
{
    public static void Windows()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game=new GameObject("Echo Vault").AddComponent<VaultGame>();
        game.chamber=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/Chamber.bytes");
        game.surface=Shader.Find("StarGate/VaultSurface");
        game.prism=Shader.Find("StarGate/Prism");
        if (!game.chamber || !game.surface || !game.prism) throw new System.Exception("Missing Vault data");
        if (!EditorSceneManager.SaveScene(scene,"Assets/EchoVault.unity")) throw new System.Exception("Scene save failed");
        PlayerSettings.companyName="StarGateStudio";
        PlayerSettings.productName="Echo Vault";
        PlayerSettings.runInBackground=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/EchoVault.unity"},
            "Builds/EchoVault.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
    }
}
