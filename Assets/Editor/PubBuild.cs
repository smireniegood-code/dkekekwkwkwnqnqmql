using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class PubBuild {
    [MenuItem("Melody/Prepare pub")]
    public static void Scene() {
        MelodyImport.Prepare();
        ConfigureAndroidOrientation();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Midnight").AddComponent<Tavern>();
        if(!EditorSceneManager.SaveScene(scene, "Assets/Midnight.unity"))
            throw new IOException("Could not save Assets/Midnight.unity");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene("Assets/Midnight.unity", true)};
    }
    private static void ConfigureAndroidOrientation() {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }
    [MenuItem("Melody/Build Android")]
    public static void Android() {
        Scene();
        Directory.CreateDirectory("Build");
        PlayerSettings.productName = "Мелодия • Таверна";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"games.melody.unitytest");
        ConfigureAndroidOrientation();
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle=false;
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Midnight.unity"},"Build/Melody-Unity.apk",BuildTarget.Android,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Android build failed");
    }
}
