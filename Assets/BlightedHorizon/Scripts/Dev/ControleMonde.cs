using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Variable BH_CONTROLE=fichier : juste avant la fusion des maillages, écrit chaque mur, dalle et objet de l'île
    /// (place, taille, orientation, matières). L'analyse (faces confondues, vides, meubles dans les murs, objets en l'air)
    /// se fait ensuite hors du jeu.
    /// </summary>
    public static class ControleMonde
    {
        static readonly string fichier = Environment.GetEnvironmentVariable("BH_CONTROLE");
        public static bool On => !string.IsNullOrEmpty(fichier);
        public static readonly List<string> Refus = new List<string>();
        public static readonly List<(GameObject go, string id)> Objets = new List<(GameObject, string)>();

        static string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
        static string V(Vector3 v) => F(v.x) + "\t" + F(v.y) + "\t" + F(v.z);

        public static void Ecrire(Transform racine, WorldGenerator w)
        {
            var sb = new StringBuilder();
            sb.Append("graine\t").Append(w.seed).Append('\n');
            foreach (Poi p in w.Pois) sb.Append("lieu\t").Append(p.id).Append('\t').Append(p.displayName).Append('\t').Append(V(p.position)).Append('\t').Append(F(p.radius)).Append('\n');
            foreach (string r in Refus) sb.Append("refus\t").Append(r).Append('\n');
            var dansObjet = new HashSet<Transform>();
            foreach (var (go, id) in Objets)
            {
                if (go == null) continue;
                Quaternion q = go.transform.rotation, inv = Quaternion.Inverse(Quaternion.Euler(0f, 0f, 0f));
                // boîte englobante dans le repère du lacet : on tourne les sommets, pas la boîte du monde
                float lacet = Mathf.Atan2((q * Vector3.right).z, (q * Vector3.right).x) * -Mathf.Rad2Deg;
                Quaternion ry = Quaternion.Euler(0f, lacet, 0f); inv = Quaternion.Inverse(ry);
                bool a = false; Bounds b = default; string mats = "";
                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    dansObjet.Add(mf.transform);
                    Mesh m = mf.sharedMesh; if (m == null) continue;
                    MeshRenderer mr = mf.GetComponent<MeshRenderer>(); if (mr == null) continue;
                    if (mats == "" && mr.sharedMaterial != null) mats = mr.sharedMaterial.name;
                    if (m.isReadable)
                    {
                        var vs = m.vertices; int pas = Mathf.Max(1, vs.Length / 4000);
                        for (int i = 0; i < vs.Length; i += pas) { Vector3 v = inv * (mf.transform.TransformPoint(vs[i]) - go.transform.position); if (!a) { b = new Bounds(v, Vector3.zero); a = true; } else b.Encapsulate(v); }
                    }
                    else
                    {
                        Bounds mb = m.bounds;
                        for (int i = 0; i < 8; i++) { Vector3 v = inv * (mf.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1))) - go.transform.position); if (!a) { b = new Bounds(v, Vector3.zero); a = true; } else b.Encapsulate(v); }
                    }
                }
                if (!a) continue;
                Vector3 c = go.transform.position + ry * b.center;
                sb.Append("objet\t").Append(id).Append('\t').Append(go.name).Append('\t').Append(Chemin(go.transform, racine)).Append('\t').Append(V(c)).Append('\t').Append(V(b.size)).Append('\t').Append(F(lacet)).Append('\t').Append(F(w.HeightAt(c.x, c.z))).Append('\t').Append(go.GetComponentInChildren<Collider>() != null ? 1 : 0).Append('\t').Append(mats).Append('\n');
            }
            foreach (MeshFilter mf in racine.GetComponentsInChildren<MeshFilter>(true))
            {
                if (dansObjet.Contains(mf.transform)) continue;
                Mesh m = mf.sharedMesh; MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (m == null || mr == null) continue;
                bool boite = m.name == "Bloc";
                if (!boite && m.vertexCount > 20000) continue;
                sb.Append(boite ? "bloc\t" : "forme\t").Append(mf.name).Append('\t').Append(Chemin(mf.transform, racine)).Append('\t').Append(V(mf.transform.TransformPoint(m.bounds.center))).Append('\t').Append(V(Vector3.Scale(m.bounds.size, mf.transform.lossyScale))).Append('\t');
                Quaternion r = mf.transform.rotation;
                sb.Append(F(r.x)).Append('\t').Append(F(r.y)).Append('\t').Append(F(r.z)).Append('\t').Append(F(r.w)).Append('\t').Append(mr.enabled ? 1 : 0).Append('\t').Append(mf.GetComponent<Collider>() != null ? 1 : 0);
                // écart entre le bas du bloc et le terrain, au coin le plus en l'air
                float vide = -99f;
                for (int i = 0; i < 9; i++)
                {
                    Vector3 k = mf.transform.TransformPoint(m.bounds.center + Vector3.Scale(m.bounds.extents, new Vector3(i % 3 - 1, -1f, i / 3 - 1)));
                    vide = Mathf.Max(vide, k.y - w.HeightAt(k.x, k.z));
                }
                sb.Append('\t').Append(F(vide));
                foreach (Material mat in mr.sharedMaterials) sb.Append('\t').Append(mat != null ? mat.name + "#" + mat.GetEntityId() : "vide");
                sb.Append('\n');
            }
            File.WriteAllText(fichier, sb.ToString());
            Debug.Log("CONTROLE_ECRIT " + fichier + " " + sb.Length);
            Application.Quit();
        }

        static string Chemin(Transform t, Transform racine)
        {
            string s = "";
            for (Transform p = t.parent; p != null && p != racine; p = p.parent) s = p.name + (p.parent != racine ? "@" + F(p.position.x) + ";" + F(p.position.z) : "") + (s == "" ? "" : "/" + s);
            return s;
        }
    }
}
