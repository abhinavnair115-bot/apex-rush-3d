#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ApexRush.Editor
{
    public static class BakeLightingAndBuild
    {
        [MenuItem("Apex Rush/Bake Lighting & Build Android APK")]
        public static void BakeAndBuildAndroidAPK()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("ApexRushBootstrap");
            root.AddComponent<RaceManager>();

            // Configure baked lighting settings (Progressive CPU Lightmapper + AO)
            var ls = new LightingSettings
            {
                bakedGI = true,
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                lightmapResolution = 24f,
                ao = true,
                aoMaxDistance = 2.0f
            };
            Lightmapping.lightingSettings = ls;
            Lightmapping.Bake();

            const string scenePath = "Assets/Scenes/SolsticeRidge.unity";
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);

            PlayerSettings.productName = "Apex Rush";
            PlayerSettings.companyName = "Abhinav";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.abhinav.apexrush");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            System.IO.Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = "Builds/apex-rush-unity.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android build failed: " + report.summary.result);
            Debug.Log("Apex Rush Unity APK built: " + opts.locationPathName);
        }
    }
}
#endif
