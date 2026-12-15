using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIslands.Editor
{
    public static class ProjectTools
    {
        [MenuItem("Ether/Create scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Prefabs");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var controller=new GameObject("Game Controller");controller.AddComponent<SkyGame>();
            var prefab=PrefabUtility.SaveAsPrefabAsset(controller,"Assets/Prefabs/GameController.prefab");UnityEngine.Object.DestroyImmediate(controller);PrefabUtility.InstantiatePrefab(prefab);
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Archipelago.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Archipelago.unity",true)};
            PlayerSettings.companyName="Torus Studio";PlayerSettings.productName="Эфир — Колонии";PlayerSettings.bundleVersion="0.4.0";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.torus.ether");
            PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;PlayerSettings.resizableWindow=true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        }
        public static void BuildRelease()
        {
            CreateScene();Directory.CreateDirectory("Verification");
            var sample=GameModel.New(42,new[]{false,true,true,true});var restored=JsonUtility.FromJson<GameModel>(JsonUtility.ToJson(sample));if(restored.Validate()!=null||restored.randomState!=sample.randomState)throw new Exception("Save round-trip failed");
            Build(BuildTarget.StandaloneOSX,"Builds/macOS/Ether.app");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))throw new Exception("Windows build module is not installed");
            Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Ether.exe");
            File.WriteAllText("Verification/release.txt","0.4.0: macOS ARM64 + Windows x64 builds succeeded. JSON round-trip validated.\n");
        }
        public static void BuildMac(){CreateScene();Build(BuildTarget.StandaloneOSX,"Builds/macOS/Ether.app");}
        public static void BuildWindows(){CreateScene();var sample=GameModel.New(42,new[]{false,true,true,true});var restored=JsonUtility.FromJson<GameModel>(JsonUtility.ToJson(sample));if(restored.Validate()!=null||restored.randomState!=sample.randomState)throw new Exception("Save round-trip failed");Debug.Log("ETHER SAVE ROUND-TRIP OK");Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Ether.exe");}
        static void Build(BuildTarget target,string path)
        {
            if(target==BuildTarget.StandaloneWindows64)
            {
                var settings=Type.GetType("UnityEditor.WindowsStandalone.UserBuildSettings, UnityEditor.WindowsStandalone.Extensions",true);
                var architecture=settings.GetProperty("architecture");architecture.SetValue(null,Enum.Parse(architecture.PropertyType,"x64"));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Archipelago.unity"},locationPathName=path,target=target,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(target+" build failed: "+report.summary.result);Debug.Log("ETHER BUILD OK: "+target);
        }
        public static void OpenAndPlay(){EditorSceneManager.OpenScene("Assets/Scenes/Archipelago.unity");EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;}
    }
}
