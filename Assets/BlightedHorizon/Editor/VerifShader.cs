using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon.EditorTools
{
    /// Compile un shader pour Windows et Linux et écrit ses erreurs. BH_SHADER = chemin.
    public static class VerifShader
    {
        public static void Run()
        {
            foreach (string chemin in System.Environment.GetEnvironmentVariable("BH_SHADER").Split(','))
            {
                AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
                Shader s = AssetDatabase.LoadAssetAtPath<Shader>(chemin);
                var d = ShaderUtil.GetShaderData(s);
                for (int i = 0; i < d.ActiveSubshader.PassCount; i++)
                {
                    var p = d.ActiveSubshader.GetPass(i);
                    foreach (var kw in new[] { new[] { "DECALS_3RT", "DECAL_SURFACE_GRADIENT" }, new[] { "DECALS_3RT" } })
                        foreach (var (c, t) in new[] { (ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64), (ShaderCompilerPlatform.Vulkan, BuildTarget.StandaloneLinux64) })
                            foreach (ShaderType st in new[] { ShaderType.Vertex, ShaderType.Fragment })
                            {
                                var r = p.CompileVariant(st, kw, c, t);
                                Debug.Log("BH_SHADER " + s.name + " " + p.Name + " " + c + " " + st + " " + (r.Success ? "OK " + r.ShaderData.Length : "ERREUR"));
                                foreach (ShaderMessage m in r.Messages) Debug.Log("BH_SHADER   " + m.severity + " " + m.file + ":" + m.line + " " + m.message);
                            }
                }
            }
        }
    }
}
