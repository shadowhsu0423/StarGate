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
        game.echoShard=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoShard.bytes");
        if (!game.echoShard) throw new System.Exception("Missing EchoShard.bytes");
        game.echoSeal=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoSeal.bytes");
        game.echoCrown=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoCrown.bytes");
        if(!game.echoCrown)throw new System.Exception("Missing EchoCrown.bytes");
        game.echoStand=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoStand.bytes");
        if (!game.echoStand) throw new System.Exception("Missing EchoStand.bytes");
        game.echoWisp=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoWisp.bytes");
        if(!game.echoWisp) throw new System.Exception("Missing EchoWisp.bytes");
        game.echoOre=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoOre.bytes");
        if(!game.echoOre) throw new System.Exception("Missing EchoOre.bytes");
        if (!game.echoSeal) throw new System.Exception("Missing EchoSeal.bytes");
        game.echoCore=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoCore.bytes");
        game.echoRings=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoRings.bytes");
        game.echoChips=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vault/EchoChips.bytes");
        if (!game.echoCore || !game.echoRings || !game.echoChips) throw new System.Exception("Missing guard meshes");
        game.wild=Shader.Find("StarGate/Wild");
        if(!game.wild || ShaderUtil.ShaderHasError(game.wild))throw new System.Exception("Wild shader");
        game.surface=Shader.Find("StarGate/VaultSurface");
        game.prism=Shader.Find("StarGate/Prism");
        game.impactShader=Shader.Find("slashfx/Flipbook");
        if (!game.impactShader || ShaderUtil.ShaderHasError(game.impactShader))
            throw new System.Exception("Invalid SlashFX shader");
        if (!game.chamber || !game.surface || !game.prism) throw new System.Exception("Missing Vault data");
        if (!EditorSceneManager.SaveScene(scene,"Assets/EchoVault.unity")) throw new System.Exception("Scene save failed");
        PlayerSettings.companyName="StarGateStudio";
        PlayerSettings.productName="Echo Vault";
        PlayerSettings.enableFrameTimingStats=true;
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
        System.IO.File.Copy("Assets/Vault/SlashFX-LICENSE.txt","Builds/SlashFX-LICENSE.txt",true);
    }
}
