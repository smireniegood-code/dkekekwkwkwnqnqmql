using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class PubBuild {
    [MenuItem("Melody/Prepare pub")]
    public static void Scene() {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Midnight").AddComponent<Tavern>();
        if(!EditorSceneManager.SaveScene(scene, "Assets/Midnight.unity"))
            throw new IOException("Could not save Assets/Midnight.unity");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene("Assets/Midnight.unity", true)};
    }
    [MenuItem("Melody/Build Linux preview")]
    public static void Preview() {
        Scene();
        Directory.CreateDirectory("build/StandaloneLinux64");
        PlayerSettings.productName="Melody Preview";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore});
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Midnight.unity"},"build/StandaloneLinux64/Melody.x86_64",BuildTarget.StandaloneLinux64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Linux preview build failed");
    }
    public static void CloudPrepare() {
        Scene();
        ConfigureAndroid();
        AssetDatabase.SaveAssets();
    }
    static void ConfigureAndroid() {
        PlayerSettings.productName = "Мелодия • Таверна";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"games.melody.unitytest");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle=false;
    }
    [MenuItem("Melody/Build Android")]
    public static void Android() {
        CloudPrepare();
        Directory.CreateDirectory("Build");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Midnight.unity"},"Build/Melody-Unity.apk",BuildTarget.Android,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Android build failed");
    }
}
