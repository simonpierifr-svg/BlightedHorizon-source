using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Exporte des modèles du jeu pour la version Godot. BH_OUT = dossier, BH_LISTE = chemins sous Resources séparés par des virgules (dossier/ = tous les prefabs et modèles du dossier).
    public static class ExportGodot
    {
        public static void Run()
        {
            string d = System.Environment.GetEnvironmentVariable("BH_OUT");
            foreach (string q in System.Environment.GetEnvironmentVariable("BH_LISTE").Split(','))
            {
                var l = new List<string>(); string c = "Assets/Resources/" + q;
                if (q.EndsWith("/")) { foreach (string g in AssetDatabase.FindAssets("t:GameObject", new[] { c.TrimEnd('/') })) l.Add(AssetDatabase.GUIDToAssetPath(g)); }
                else foreach (string e in new[] { ".prefab", ".fbx" }) if (AssetDatabase.LoadAssetAtPath<GameObject>(c + e) != null) l.Add(c + e);
                if (l.Count == 0) Debug.Log("BH_GLTF absent " + q);
                foreach (string p in l)
                {
                    try
                    {
                        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p)); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); string nom = System.IO.Path.GetFileNameWithoutExtension(p); go.name = nom;
                        var clips = new List<AnimationClip>(); var an = go.GetComponentInChildren<Animation>(); if (an != null) foreach (AnimationState a in an) if (a.clip != null && !clips.Contains(a.clip)) clips.Add(a.clip);
                        // seulement le niveau le plus fin : Godot calcule les siens (le panneau lointain des arbres est gardé à part)
                        var lod = go.GetComponentInChildren<LODGroup>(); var fins = lod != null && lod.lodCount > 0 ? new HashSet<Renderer>(lod.GetLODs()[0].renderers) : null; var tous = new HashSet<Renderer>(); if (lod != null) foreach (var n in lod.GetLODs()) foreach (var r in n.renderers) if (r != null) tous.Add(r);
                        Debug.Log("BH_GLTF " + ExportGlb.Ecrire(go, d, nom, clips, r => fins == null || fins.Contains(r) || !tous.Contains(r), AssetDatabase.GetAssetPath));
                        Object.DestroyImmediate(go);
                    }
                    catch (System.Exception e) { Debug.Log("BH_GLTF ECHEC " + p + " " + e.Message); }
                }
            }
        }
    }
}
