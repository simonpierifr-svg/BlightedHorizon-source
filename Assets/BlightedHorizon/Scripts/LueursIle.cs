using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// Fenêtres encore éclairées la nuit hors de Harlow (qui a les siennes) : bougie, lampe à pétrole, bloc de secours. Une ou deux par bâtiment habité, jamais partout.
    /// Même image de pièce peinte que dans la rue, décalée selon l'œil ; aucune vraie lumière, donc presque rien à calculer.
    public sealed class LueursIle : MonoBehaviour
    {
        /// Part des bâtiments où quelqu'un veille, luminance des points les plus clairs (nits), distance d'affichage et distance du décalage selon l'œil.
        const float Habites = 0.75f, Nits = 5f, Loin = 260f, Pres = 45f, Clarte = 0.25f;
        const float Large = 1.1f, Haut = 1.35f, Devant = 0.0985f;

        /// Maisons et fermes : flammes derrière des rideaux ; hôpital, gare, bases : blocs de secours.
        static readonly (int cas, FenetresEclairees.Feu feu, bool rideau)[] Maison = { (0, FenetresEclairees.Feu.Flamme, true), (1, FenetresEclairees.Feu.Flamme, true), (6, FenetresEclairees.Feu.Flamme, true), (7, FenetresEclairees.Feu.Flamme, false), (14, FenetresEclairees.Feu.Flamme, true), (2, FenetresEclairees.Feu.Flamme, true), (5, FenetresEclairees.Feu.Fixe, true) };
        static readonly (int cas, FenetresEclairees.Feu feu, bool rideau)[] Service = { (4, FenetresEclairees.Feu.Secours, false), (10, FenetresEclairees.Feu.Secours, false), (9, FenetresEclairees.Feu.Fixe, false) };

        sealed class Lueur { public Transform t; public MeshRenderer rd; public Mesh m; public Vector2[] uv; public int cas; public float seuil; }
        sealed class Matiere { public Material m; public FenetresEclairees.Feu feu; public float alea; }

        readonly List<Lueur> tout = new List<Lueur>(); readonly List<Matiere> matieres = new List<Matiere>(); DayNightCycle jour; float prochain; Vector3 oeil;

        public static void Creer(WorldGenerator monde, Transform parent)
        {
            if (Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var atlas = Resources.Load<Texture2D>("Rue/FenetresEclairees/interieurs"); if (atlas == null) return;
            var o = new GameObject("Fenêtres éclairées de l'île"); o.transform.SetParent(parent, false); o.AddComponent<LueursIle>().Preparer(monde, atlas);
        }

        void Preparer(WorldGenerator monde, Texture2D atlas)
        {
            var h = new System.Random(monde.GeneratedSeed ^ 80817); var par = new Dictionary<Transform, List<(Vector3 bas, Vector3 dehors)>>();
            foreach ((Vector3 bas, Vector3 dehors, Transform b) in monde.Vitres) { if (b == null) continue; if (!par.TryGetValue(b, out var l)) par[b] = l = new List<(Vector3, Vector3)>(); l.Add((bas, dehors)); }
            foreach (var paire in par)
            {
                List<(Vector3 bas, Vector3 dehors)> l = paire.Value; Poi lieu = monde.PoiAt(l[0].bas, 12f); bool service = lieu != null && (lieu.id.StartsWith("hopital") || lieu.id.StartsWith("gare") || lieu.id.StartsWith("garde") || lieu.id.StartsWith("aerodrome") || lieu.id.StartsWith("terminal"));
                float tirage = (float)h.NextDouble(); int n = 1 + (int)(h.NextDouble() * Mathf.Clamp(l.Count / 5f, 1f, 4f));
                if (lieu != null && lieu.id.StartsWith("harlow") || tirage > Habites) continue;
                for (int k = 0; k < n && l.Count > 0; k++)
                {
                    int i = h.Next(l.Count); (Vector3 bas, Vector3 dehors) f = l[i]; l.RemoveAt(i);
                    Poser(f.bas, f.dehors, (service ? Service : Maison)[h.Next(service ? Service.Length : Maison.Length)], h, atlas);
                }
            }
            Debug.Log("ILE fenêtres éclairées : " + tout.Count + " sur " + monde.Vitres.Count);
        }

        void Poser(Vector3 bas, Vector3 dehors, (int cas, FenetresEclairees.Feu feu, bool rideau) p, System.Random h, Texture2D atlas)
        {
            var o = new GameObject("Fenêtre éclairée"); o.transform.SetParent(transform, false); o.transform.SetPositionAndRotation(bas + dehors * Devant, Quaternion.LookRotation(dehors));
            var d = new FenetresEclairees.Dessin { droite = -1f, vers = 1f }; d.Quad(0f, 0f, 0f, Large, Haut, Vector2.zero, Vector2.zero);
            if (p.rideau) FenetresEclairees.Rideaux(d, new FenetresEclairees.Trou { l = Large, h = Haut, entiere = true }, h);
            var m = new Mesh { name = "Fenêtre éclairée" }; m.SetVertices(d.V); m.SetNormals(d.N); m.SetTriangles(d.T, 0);
            var tan = new Vector4[d.V.Count]; for (int i = 0; i < tan.Length; i++) tan[i] = new Vector4(-1f, 0f, 0f, -1f); m.tangents = tan;
            var e = new Lueur { t = o.transform, m = m, uv = d.U.ToArray(), cas = p.cas, seuil = 0.2f + 0.5f * (float)h.NextDouble() };
            FenetresEclairees.Decaler(e.uv, e.cas, Large, Haut, 0f, 0f, 8f, -1f); m.SetUVs(0, e.uv); m.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh = m; e.rd = o.AddComponent<MeshRenderer>(); e.rd.shadowCastingMode = ShadowCastingMode.Off; e.rd.enabled = false;
            // trois rythmes par sorte de feu : deux voisines ne vacillent pas ensemble
            int phase = h.Next(3); Matiere a = matieres.Find(x => x.feu == p.feu && Mathf.Approximately(x.alea, phase * 7.31f + 0.4f));
            if (a == null)
            {
                Material modele = Resources.Load<Material>("Materiaux/LitLueur"), mat = modele != null ? new Material(modele) : Mats.Lit();
                mat.name = "Fenêtre éclairée"; Mats.Albedo(mat, atlas); mat.SetColor("_BaseColor", new Color(Clarte, Clarte, Clarte).gamma); mat.SetFloat("_Smoothness", 0.8f); mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_AlbedoAffectEmissive", 1f); mat.SetFloat("_UseEmissiveIntensity", 0f); mat.SetFloat("_EmissiveExposureWeight", 1f); mat.SetColor("_EmissiveColor", Color.black);
                matieres.Add(a = new Matiere { m = mat, feu = p.feu, alea = phase * 7.31f + 0.4f });
            }
            e.rd.sharedMaterial = a.m; tout.Add(e);
        }

        void Update()
        {
            if (tout.Count == 0) return;
            if (jour == null && (jour = FindAnyObjectByType<DayNightCycle>()) == null) return;
            Camera cam = Camera.main; float nuit = jour.Night01; if (cam == null) return;
            Vector3 c = cam.transform.position; bool tri = Time.time >= prochain; if (tri) prochain = Time.time + 0.4f;
            if (tri) foreach (Lueur e in tout) { bool v = nuit > e.seuil && (e.t.position - c).sqrMagnitude < Loin * Loin && Vector3.Dot(c - e.t.position, e.t.forward) > 0f; if (e.rd.enabled != v) e.rd.enabled = v; }
            if (nuit < 0.15f) return;
            foreach (Matiere a in matieres) { float n = (a.feu == FenetresEclairees.Feu.Secours ? 0.4f : 1f) * Nits / Clarte * FenetresEclairees.Vaciller(a.feu, a.alea, Time.time) * Mathf.Clamp01(nuit * 2f - 0.3f); a.m.SetColor("_EmissiveColor", new Color(n, n, n, 1f)); }
            if ((c - oeil).sqrMagnitude < 0.0009f) return;
            oeil = c;
            foreach (Lueur e in tout)
            {
                if (!e.rd.enabled || (e.t.position - c).sqrMagnitude > Pres * Pres) continue;
                Vector3 p = e.t.InverseTransformPoint(c); FenetresEclairees.Decaler(e.uv, e.cas, Large, Haut, -p.x, Haut / 2f - p.y, p.z, -1f); e.m.SetUVs(0, e.uv);
            }
        }

        void OnDestroy() { foreach (Matiere a in matieres) if (a.m != null) Destroy(a.m); foreach (Lueur e in tout) if (e.m != null) Destroy(e.m); }
    }
}
