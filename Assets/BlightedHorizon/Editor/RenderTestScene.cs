using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon.EditorTools
{
    /// <summary>Scène témoin pour vérifier le rendu HDRP sur la machine de construction (non livrée).</summary>
    public static class RenderTestScene
    {
        const string Path = "Assets/BlightedHorizon/Scenes/TestRendu.unity";

        public static void BuildLinuxTest()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<HDAdditionalCameraData>();
            camGo.transform.position = new Vector3(0, 2, -8);
            camGo.transform.LookAt(new Vector3(0, 1, 0));
            var sunGo = new GameObject("Soleil");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            var hd = sunGo.AddComponent<HDAdditionalLightData>();
            sun.intensity = 100000f;
            sunGo.transform.rotation = Quaternion.Euler(40, 30, 0);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(5, 1, 5);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.position = new Vector3(0, 1, 0);
            var mat = new Material(Shader.Find("HDRP/Lit")); mat.SetColor("_BaseColor", new Color(0.8f, 0.3f, 0.2f));
            AssetDatabase.CreateAsset(mat, "Assets/BlightedHorizon/Scenes/TestRendu_mat.mat");
            cube.GetComponent<Renderer>().sharedMaterial = mat;
            var volGo = new GameObject("Volume");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/MonoBehaviour/PostTraitement.asset");
            var t = volGo.AddComponent<RenduTemoin>(); t.sceneVolume = vol; t.cube = cube.GetComponent<Renderer>();
            EditorSceneManager.SaveScene(scene, Path);
            string outPath = System.Environment.GetEnvironmentVariable("BH_OUT");
            if (string.IsNullOrEmpty(outPath)) outPath = "Builds/Test/Test.x86_64";
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Path }, locationPathName = outPath,
                target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone
            });
            Debug.Log("BH_BUILD " + r.summary.result);
            EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
