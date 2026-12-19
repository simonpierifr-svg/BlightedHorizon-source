using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Captures d'écran automatiques pour vérifier le rendu (inactif sans l'option).
    /// Lancement : -solo -marche-auto -captures &lt;dossier&gt; [-captures-n 8] [-captures-dt 6] [-captures-attente 30]
    ///             [-heure &lt;temps du cycle&gt;] [-sans-arcade] [-sans-nuages] [-regard-soleil] [-inventaire] [-expo-fixe &lt;EV&gt;]
    /// </summary>
    public class CaptureAuto : MonoBehaviour
    {
        string dir; int count = 8; float dt = 6f, wait = 30f, time = -1f, fixedEv = float.NaN; bool noArcade, noClouds, lookSun, inventory;

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] a = Environment.GetCommandLineArgs();
            string d = null; int n = 8; float step = 6f, w = 30f, t = -1f, ev = float.NaN; bool na = false, nc = false, ls = false, inv = false;
            for (int i = 0; i < a.Length; i++)
            {
                bool more = i + 1 < a.Length;
                if (a[i] == "-captures" && more) d = a[i + 1];
                else if (a[i] == "-captures-n" && more) int.TryParse(a[i + 1], out n);
                else if (a[i] == "-captures-dt" && more) step = F(a[i + 1]);
                else if (a[i] == "-captures-attente" && more) w = F(a[i + 1]);
                else if (a[i] == "-heure" && more) t = F(a[i + 1]);
                else if (a[i] == "-expo-fixe" && more) ev = F(a[i + 1]);
                else if (a[i] == "-sans-arcade") na = true;
                else if (a[i] == "-sans-nuages") nc = true;
                else if (a[i] == "-regard-soleil") ls = true;
                else if (a[i] == "-inventaire") inv = true;
                else if (a[i] == "-sans-ombres") noShadows = true;
                else if (a[i] == "-diag-ombres") diagShadows = true;
                else if (a[i] == "-masquer" && more) hide.Add(a[i + 1]);
                else if (a[i] == "-sans-eau") hide.Add("#eau");
                else if (a[i] == "-terrain-classique") hide.Add("#classique");
                else if (a[i] == "-sans-brouillard") hide.Add("#brouillard");
                else if (a[i] == "-ciel-degrade") hide.Add("#ciel");
                else if (a[i] == "-ciel-pbs") hide.Add("#pbs");
                else if (a[i] == "-diag-cube") diagCube = true;
                else if (a[i] == "-off" && more) hide.Add("#off:" + a[i + 1]);
                else if (a[i] == "-foret") { foret = true; if (more && !a[i + 1].StartsWith("-")) foretCible = a[i + 1]; }
                else if (a[i] == "-arme" && more) arme = a[i + 1];
                else if (a[i] == "-sans-masque-arme") HeldModels.SansMasque = true;
                else if (a[i] == "-trace-icones") IconFactory.Trace = true;
                else if (a[i] == "-pos" && more) { var q = a[i + 1].Split(','); tp = new Vector2(F(q[0]), F(q[1])); hasTp = true; }
                else if (a[i] == "-interieur" && more) { var q = a[i + 1].Split(':'); interieur = (int)F(q[0]); if (q.Length > 1) intCoin = (int)F(q[1]); }
                else if (a[i] == "-sans-hud") sansHud = true;
                else if (a[i] == "-planche-icones") planche = true;
                else if (a[i] == "-diag-rendu") diagRendu = true;
                else if (a[i] == "-ab-rendu") abRendu = true;
                else if (a[i] == "-qualite" && more) { var q = a[i + 1].Split(':'); forceQ = (int)F(q[0]); if (q.Length > 1) forceD = (int)F(q[1]); }
                else if (a[i] == "-lieu" && more) { var q = a[i + 1].Split(':'); lieu = q[0]; if (q.Length > 1) lieuDist = F(q[1]); if (q.Length > 2) camHaut = F(q[2]); }
            }
            if (string.IsNullOrEmpty(d)) return;
            if (diagRendu) TreeImpostor.Dump = d;
            RenderStats.Start();
            var go = new GameObject("CaptureAuto");
            DontDestroyOnLoad(go);
            var c = go.AddComponent<CaptureAuto>();
            c.dir = d; c.count = n; c.dt = step; c.wait = w; c.time = t; c.fixedEv = ev; c.noArcade = na; c.noClouds = nc; c.lookSun = ls; c.inventory = inv;
        }

        static bool noShadows, diagShadows, hasTp, diagCube, foret;
        static bool lieuVise;
        static float lieuDist = -1f, camHaut = -1f;
        static bool camLibre;
        static int interieur = -1, intCoin;
        static bool sansHud, planche;

        // planche de contrôle : toutes les icônes d'objets dans une seule image (+ index des ids)
        void Planche()
        {
            var ids = new System.Collections.Generic.List<string>();
            foreach (var d0 in Items.All) if (d0 != null && !string.IsNullOrEmpty(d0.id)) ids.Add(d0.id);
            ids.Sort();
            const int S = 192, C = 14;
            int R = (ids.Count + C - 1) / C;
            var sheet = new Texture2D(C * S, R * S, TextureFormat.RGBA32, false);
            var fond = new Color32[C * S * R * S];
            for (int k = 0; k < fond.Length; k++) fond[k] = new Color32(20, 20, 20, 255);
            sheet.SetPixels32(fond);
            var idx = new System.Text.StringBuilder();
            for (int k = 0; k < ids.Count; k++)
            {
                var t = IconFactory.Get(ids[k]);
                int cx = k % C, cy = R - 1 - k / C;
                idx.AppendLine(k + " " + ids[k] + (t == null ? " (aucune)" : ""));
                if (t == null || t.width != S || t.height != S) continue;
                sheet.SetPixels(cx * S, cy * S, S, S, t.GetPixels());
            }
            sheet.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "planche.png"), sheet.EncodeToPNG());
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "planche.txt"), idx.ToString());
            Log("planche d'icônes : " + ids.Count + " objets");
        }
        readonly System.Collections.Generic.List<(float, Transform, Bounds)> bats = new System.Collections.Generic.List<(float, Transform, Bounds)>();

        void PlaceInterieur(int k)
        {
            if (bats.Count == 0) return;
            var (_, bt, bb) = bats[k % bats.Count];
            float y0 = bt.position.y;
            int coin = intCoin + k / bats.Count;
            float sx = (coin & 1) == 0 ? 1f : -1f, sz = (coin & 2) == 0 ? 1f : -1f;
            Vector3 c0 = new Vector3(sx > 0 ? bb.min.x + 0.6f : bb.max.x - 0.6f, y0 + 1.6f, sz > 0 ? bb.min.z + 0.6f : bb.max.z - 0.6f);
            Vector3 c1 = new Vector3(bb.center.x - sx * bb.extents.x * 0.2f, y0 + 1.0f, sz > 0 ? bb.max.z : bb.min.z);
            // le rendu suit le joueur : on le place dans le coin de la pièce, tourné vers le coin opposé
            var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (me != null)
            {
                me.Teleport(new Vector3(c0.x, y0 + 0.05f, c0.z));
                Vector3 dl = c1 - c0;
                me.SetLook(Mathf.Atan2(dl.x, dl.z) * Mathf.Rad2Deg, 8f);
            }
            var noms = new System.Collections.Generic.SortedSet<string>();
            foreach (Transform t in bt) noms.Add(t.name);
            Log("intérieur " + k + " : " + bt.name + " taille " + bb.size.ToString("F1") + " caméra " + c0.ToString("F1") + " éléments : " + string.Join(", ", noms));
        }
        static Vector3 camPos;
        static Quaternion camRot;
        static string arme, lieu, foretCible = "pine_roots";
        static Vector2 tp;

        static readonly System.Collections.Generic.List<string> hide = new System.Collections.Generic.List<string>();

        void Masquer()
        {
            if (hide.Count == 0) return;
            int n = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (string h in hide)
                    if (r.enabled && (r.name.Contains(h) || (r.sharedMaterial != null && r.sharedMaterial.name.Contains(h)))) { r.enabled = false; n++; break; }
            foreach (var t in Terrain.activeTerrains)
            {
                if (hide.Contains("Terrain")) t.drawHeightmap = false;
                if (hide.Contains("Details")) t.detailObjectDistance = 0f;
                Log("terrain avant : instancié=" + t.drawInstanced + " normales=" + (t.normalmapTexture != null ? t.normalmapTexture.width + "x" + t.normalmapTexture.height + " " + t.normalmapTexture.format + " " + t.normalmapTexture.GetType().Name : "aucune") + " gabarit=" + (t.materialTemplate != null ? string.Join(" ", t.materialTemplate.shaderKeywords) : "?"));
                if (hide.Contains("#classique")) t.drawInstanced = false;
                Log("terrain : instancié=" + t.drawInstanced + " carte des normales=" + (t.normalmapTexture != null ? t.normalmapTexture.width + "x" + t.normalmapTexture.height + " " + t.normalmapTexture.format : "aucune"));
                var protos = t.terrainData.detailPrototypes;
                for (int k = 0; k < protos.Length; k++)
                {
                    Log("détail " + k + " : " + (protos[k].prototype != null ? protos[k].prototype.name : (protos[k].prototypeTexture != null ? protos[k].prototypeTexture.name : "?")) + " mode=" + protos[k].renderMode);
                    if (hide.Contains("Detail" + k))
                    {
                        int res = t.terrainData.detailResolution;
                        t.terrainData.SetDetailLayer(0, 0, k, new int[res, res]);
                    }
                }
            }
            if (hide.Contains("#eau"))
                foreach (var w in FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None)) { w.enabled = false; n++; }
            bool anyOff = false;
            foreach (string h in hide) if (h.StartsWith("#off:")) anyOff = true;
            if (hide.Contains("#brouillard") || hide.Contains("#ciel") || hide.Contains("#pbs") || anyOff)
            {
                var v = gameObject.GetComponent<Volume>() ?? gameObject.AddComponent<Volume>();
                v.isGlobal = true; v.priority = 1001f;
                if (v.profile == null) v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                if (hide.Contains("#brouillard") && !v.profile.Has<UnityEngine.Rendering.HighDefinition.Fog>())
                    v.profile.Add<UnityEngine.Rendering.HighDefinition.Fog>(true).enabled.Override(false);
                if (hide.Contains("#ciel") && !v.profile.Has<UnityEngine.Rendering.HighDefinition.VisualEnvironment>())
                {
                    v.profile.Add<UnityEngine.Rendering.HighDefinition.VisualEnvironment>(true).skyType.Override(3);
                    var g = v.profile.Add<UnityEngine.Rendering.HighDefinition.GradientSky>(true);
                    g.top.Override(new Color(0.16f, 0.45f, 0.95f)); g.middle.Override(new Color(0.5f, 0.78f, 1f)); g.bottom.Override(new Color(0.95f, 0.92f, 0.8f));
                    g.skyIntensityMode.Override(UnityEngine.Rendering.HighDefinition.SkyIntensityMode.Lux); g.desiredLuxValue.Override(26000f);
                }
                if (hide.Contains("#pbs") && !v.profile.Has<UnityEngine.Rendering.HighDefinition.VisualEnvironment>())
                    v.profile.Add<UnityEngine.Rendering.HighDefinition.VisualEnvironment>(true).skyType.Override(4);
                if (hide.Contains("#off:contact") && !v.profile.Has<ContactShadows>()) v.profile.Add<ContactShadows>(true).enable.Override(false);
                if (hide.Contains("#off:micro") && !v.profile.Has<MicroShadowing>()) v.profile.Add<MicroShadowing>(true).enable.Override(false);
                if (hide.Contains("#off:ao") && !v.profile.Has<ScreenSpaceAmbientOcclusion>()) v.profile.Add<ScreenSpaceAmbientOcclusion>(true).intensity.Override(0f);
                if (hide.Contains("#off:ssr") && !v.profile.Has<ScreenSpaceReflection>()) v.profile.Add<ScreenSpaceReflection>(true).enabled.Override(false);
                if (hide.Contains("#off:indirect") && !v.profile.Has<IndirectLightingController>()) v.profile.Add<IndirectLightingController>(true).indirectDiffuseLightingMultiplier.Override(0f);
                n++;
            }
            Log("masqués : " + n);
        }

        void LateUpdate()
        {
            if (noShadows && RenderSettings.sun != null) RenderSettings.sun.shadows = LightShadows.None;
            if (camLibre && Camera.main != null) Camera.main.transform.SetPositionAndRotation(camPos, camRot);
        }

        void OnEnable() { RenderPipelineManager.beginCameraRendering += AvantRendu; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= AvantRendu; }

        // caméra libre (vue d'ensemble d'un lieu) : imposée juste avant chaque rendu
        static void AvantRendu(ScriptableRenderContext ctx, Camera cam)
        {
            if (camLibre && cam == Camera.main) cam.transform.SetPositionAndRotation(camPos, camRot);
        }

        static bool diagRendu, abRendu;
        static float abDetail = -1f, abTree = -1f;
        static int forceQ = -1, forceD = -1;

        // simule la sélection de LOD d'Unity : dessins et triangles réellement envoyés (vue + ombres du soleil)
        void DiagLod(Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            float k = 1f / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * QualitySettings.lodBias;
            float shadowDist = 210f;
            var fam = new System.Collections.Generic.Dictionary<string, long[]>();
            long dv = 0, tv = 0, ds = 0, ts = 0;
            Vector3 cp = cam.transform.position;
            void Add(string name, long draws, long tris, bool vis, bool shadow)
            {
                int u = name.IndexOf("_LOD"); if (u > 0) name = name.Substring(0, u);
                if (!fam.TryGetValue(name, out var a)) fam[name] = a = new long[5];
                a[0]++; if (vis) { a[1] += draws; a[2] += tris; dv += draws; tv += tris; }
                if (shadow) { a[3] += draws; a[4] += tris; ds += draws; ts += tris; }
            }
            foreach (var lg in FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!lg.enabled) continue;
                var lods = lg.GetLODs(); if (lods.Length == 0) continue;
                Vector3 c = lg.transform.TransformPoint(lg.localReferencePoint);
                Vector3 ls = lg.transform.lossyScale;
                float size = lg.size * Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                float d = Mathf.Max(0.01f, (c - cp).magnitude);
                float rel = size / d * k;
                int li = -1; for (int i = 0; i < lods.Length; i++) if (rel >= lods[i].screenRelativeTransitionHeight) { li = i; break; }
                if (li < 0) continue;
                foreach (var r in lods[li].renderers)
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null);
                    if (m == null) continue;
                    long t = 0; for (int q = 0; q < m.subMeshCount; q++) t += (long)m.GetIndexCount(q) / 3;
                    bool vis = GeometryUtility.TestPlanesAABB(planes, r.bounds);
                    bool sh = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && d < shadowDist + size;
                    Add(m.name, m.subMeshCount, t, vis, sh);
                }
            }
            foreach (var ter in Terrain.activeTerrains)
            {
                var td = ter.terrainData; var protos = td.treePrototypes;
                var pl = new LOD[protos.Length][]; var pm = new long[protos.Length][]; var pn = new string[protos.Length]; var psz = new float[protos.Length];
                for (int i = 0; i < protos.Length; i++)
                {
                    var go = protos[i].prefab; pn[i] = go != null ? go.name : "?";
                    var lg = go != null ? go.GetComponent<LODGroup>() : null;
                    pl[i] = lg != null ? lg.GetLODs() : null; psz[i] = lg != null ? lg.size : 12f;
                    if (pl[i] != null)
                    {
                        pm[i] = new long[pl[i].Length];
                        for (int j = 0; j < pl[i].Length; j++) foreach (var r in pl[i][j].renderers)
                            if (r != null && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) for (int q = 0; q < mf.sharedMesh.subMeshCount; q++) pm[i][j] += (long)mf.sharedMesh.GetIndexCount(q) / 3;
                    }
                }
                foreach (var inst in td.treeInstances)
                {
                    Vector3 wp = ter.transform.position + Vector3.Scale(inst.position, td.size);
                    float d = (wp - cp).magnitude; if (d > ter.treeDistance) continue;
                    int pi = inst.prototypeIndex; if (pl[pi] == null) { Add("arbre " + pn[pi] + " (sans LOD)", 1, 0, true, false); continue; }
                    float size = psz[pi] * inst.heightScale;
                    float rel = size / Mathf.Max(0.01f, d) * k;
                    int li = -1; for (int i = 0; i < pl[pi].Length; i++) if (rel >= pl[pi][i].screenRelativeTransitionHeight) { li = i; break; }
                    if (li < 0) continue;
                    bool vis = GeometryUtility.TestPlanesAABB(planes, new Bounds(wp + Vector3.up * size * 0.5f, Vector3.one * size));
                    Add("arbre " + pn[pi] + " L" + li, pl[pi][li].renderers.Length, pm[pi][li], vis, ter.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && d < shadowDist);
                }
            }
            Log("imposteurs d'arbres : " + TreeImpostor.Made);
            Log("diag LOD : biais=" + QualitySettings.lodBias.ToString("0.00") + " vue dessins=" + dv + " tri=" + tv + " | ombres (1 cascade) dessins=" + ds + " tri=" + ts);
            var lf = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long[]>>(fam);
            lf.Sort((x, y) => (y.Value[2] + y.Value[4]).CompareTo(x.Value[2] + x.Value[4]));
            for (int i = 0; i < Mathf.Min(30, lf.Count); i++) Log("diag LOD famille : " + lf[i].Key + " objets=" + lf[i].Value[0] + " vue=" + lf[i].Value[1] + "/" + lf[i].Value[2] + " ombre=" + lf[i].Value[3] + "/" + lf[i].Value[4]);
            lf.Sort((x, y) => (y.Value[1] + y.Value[3]).CompareTo(x.Value[1] + x.Value[3]));
            for (int i = 0; i < Mathf.Min(15, lf.Count); i++) Log("diag LOD dessins : " + lf[i].Key + " vue=" + lf[i].Value[1] + " ombre=" + lf[i].Value[3]);
        }

        // inventaire de ce qui est dessiné : nombre de rendus et triangles par famille d'objets, visibles ou non
        void DiagRendu(Camera cam)
        {
            if (cam == null) return;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var fam = new System.Collections.Generic.Dictionary<string, long[]>();
            var mesh = new System.Collections.Generic.Dictionary<string, long[]>();
            long n = 0, nv = 0, tri = 0, triv = 0, ombre = 0, lod = 0, sub = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null);
                if (m == null) continue;
                long t = 0; for (int k = 0; k < m.subMeshCount; k++) t += (long)m.GetIndexCount(k) / 3;
                bool vis = GeometryUtility.TestPlanesAABB(planes, r.bounds) && (r.bounds.center - cam.transform.position).magnitude < cam.farClipPlane;
                n++; tri += t; sub += m.subMeshCount; if (vis) { nv++; triv += t; }
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) ombre++;
                if (r.GetComponentInParent<LODGroup>() != null) lod++;
                Transform tr = r.transform; string f = tr.name; int d = 0;
                while (tr.parent != null && d < 12) { tr = tr.parent; d++; }
                f = tr.name;
                Transform c = r.transform; var chain = new System.Collections.Generic.List<string>();
                while (c != null) { chain.Insert(0, c.name); c = c.parent; }
                f = string.Join("/", chain.GetRange(0, Mathf.Min(2, chain.Count)));
                if (!fam.TryGetValue(f, out var a)) fam[f] = a = new long[4];
                a[0]++; a[1] += t; if (vis) { a[2]++; a[3] += t; }
                string mn = m.name;
                if (!mesh.TryGetValue(mn, out var b)) mesh[mn] = b = new long[3];
                b[0]++; b[1] += t; if (vis) b[2]++;
            }
            Log("diag rendu : rendus=" + n + " visibles=" + nv + " sous-maillages=" + sub + " triangles=" + tri + " visibles=" + triv + " ombres=" + ombre + " dansLOD=" + lod);
            var lf = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long[]>>(fam);
            lf.Sort((x, y) => y.Value[2].CompareTo(x.Value[2]));
            for (int k = 0; k < Mathf.Min(25, lf.Count); k++) Log("diag famille : " + lf[k].Key + " n=" + lf[k].Value[0] + " tri=" + lf[k].Value[1] + " vis=" + lf[k].Value[2] + " triVis=" + lf[k].Value[3]);
            var lm = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long[]>>(mesh);
            lm.Sort((x, y) => (y.Value[2] * 1000 + y.Value[0]).CompareTo(x.Value[2] * 1000 + x.Value[0]));
            for (int k = 0; k < Mathf.Min(25, lm.Count); k++) Log("diag maillage : " + lm[k].Key + " n=" + lm[k].Value[0] + " tri/u=" + (lm[k].Value[1] / Mathf.Max(1, lm[k].Value[0])) + " vis=" + lm[k].Value[2]);
            int lights = 0, sl = 0;
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (!l.enabled) continue; lights++; if (l.shadows != LightShadows.None) sl++; }
            Log("diag lumières : " + lights + " dont ombrées " + sl + " lodBias=" + QualitySettings.lodBias + " far=" + cam.farClipPlane);
            foreach (var t in Terrain.activeTerrains)
                Log("diag terrain : arbres=" + t.terrainData.treeInstanceCount + " distArbres=" + t.treeDistance + " billboard=" + t.treeBillboardDistance + " détails=" + t.detailObjectDistance + " densité=" + t.detailObjectDensity + " erreur=" + t.heightmapPixelError + " ombresArbres=" + t.shadowCastingMode);
        }

        void DiagOmbres(Camera cam)
        {
            Light sun = RenderSettings.sun;
            if (sun == null || cam == null) { Log("diag : pas de soleil"); return; }
            Log("diag soleil : actif=" + sun.enabled + " intensité=" + sun.intensity.ToString("0") + " ombres=" + sun.shadows + " dir=" + (-sun.transform.forward).ToString("F2"));
            var ray = new Ray(cam.transform.position + Vector3.up * 0.2f, -sun.transform.forward);
            var hits = new System.Collections.Generic.List<(float, string)>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off || !r.enabled) continue;
                if (r.bounds.IntersectRay(ray, out float dist) && dist < 3000f)
                    hits.Add((r.bounds.size.magnitude, r.name + " (" + r.GetType().Name + ", taille " + r.bounds.size.ToString("F0") + ", à " + dist.ToString("0") + " m, ombre " + r.shadowCastingMode + ")"));
            }
            hits.Sort((x, y) => y.Item1.CompareTo(x.Item1));
            for (int k = 0; k < Mathf.Min(12, hits.Count); k++) Log("diag occultant : " + hits[k].Item2);
            if (Physics.Raycast(cam.transform.position, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
                Log("diag sol : " + hit.collider.name + " (" + hit.collider.GetType().Name + ") à " + hit.distance.ToString("0.0") + " m");
            Vector3 under = cam.transform.position + Vector3.down * 1.6f;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds; b.Expand(0.6f);
                if (b.Contains(under) && b.size.magnitude > 4f)
                    Log("diag sous le joueur : " + r.name + " (" + r.GetType().Name + ", taille " + r.bounds.size.ToString("F0") + ", mat " + (r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "aucun") + ")");
            }
            foreach (var t in Terrain.activeTerrains)
            {
                Material m = t.materialTemplate;
                Log("diag matériau terrain : " + (m != null ? m.shader.name + " supporté=" + m.shader.isSupported + " mots-clés=" + string.Join(" ", m.shaderKeywords) : "aucun") + " couches=" + t.terrainData.terrainLayers.Length + " dessin=" + t.drawHeightmap + " instancié=" + t.drawInstanced);
                foreach (var l in t.terrainData.terrainLayers)
                    if (l != null) Log("diag couche : " + (l.diffuseTexture != null ? l.diffuseTexture.name + " " + l.diffuseTexture.width : "sans couleur") + " / " + (l.normalMapTexture != null ? l.normalMapTexture.name : "sans relief") + " / " + (l.maskMapTexture != null ? l.maskMapTexture.name : "sans masque") + " tuile=" + l.tileSize.x.ToString("0.0") + " remap=" + l.diffuseRemapMax.ToString("F2"));
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var hd = l.GetComponent<HDAdditionalLightData>();
                Log("diag lumière : " + l.name + " type=" + l.type + " actif=" + l.enabled + " intensité=" + l.intensity.ToString("0") + " ombres=" + l.shadows + " couches=" + l.renderingLayerMask + " culling=" + l.cullingMask + (hd != null ? " hdCouches=" + hd.lightlayersMask + " affecteDiffus=" + hd.affectDiffuse + " cookie=" + (l.cookie != null) + " surfaceTex=" + (hd.surfaceTexture != null) : ""));
            }
            int so = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (r.enabled && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && so++ < 15)
                    Log("diag ombre seule : " + r.name + " taille " + r.bounds.size.ToString("F0") + " centre " + r.bounds.center.ToString("F0"));
            Log("diag ombre seule total : " + so);
            foreach (var t in Terrain.activeTerrains)
                Log("diag terrain couches rendu=" + t.renderingLayerMask + " layer=" + t.gameObject.layer + " sondes=" + t.reflectionProbeUsage + " basemap=" + t.basemapDistance);
            foreach (var t in Terrain.activeTerrains)
                Log("diag terrain : " + t.name + " ombre=" + t.shadowCastingMode + " pos=" + t.transform.position.ToString("F0") + " taille=" + t.terrainData.size.ToString("F0") + " hauteur sous caméra=" + t.SampleHeight(cam.transform.position).ToString("F1"));
        }

        void Log(string s) => File.AppendAllText(Path.Combine(dir, "journal.txt"), s + "\n");

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                    File.AppendAllText(Path.Combine(dir, "erreurs.txt"), type + ": " + msg + "\n" + st + "\n");
            };
            if (!float.IsNaN(fixedEv) || noClouds)
            {
                var v = gameObject.AddComponent<Volume>();
                v.isGlobal = true; v.priority = 1000f;
                var prof = ScriptableObject.CreateInstance<VolumeProfile>();
                if (!float.IsNaN(fixedEv))
                {
                    var ex = prof.Add<Exposure>(true);
                    ex.mode.Override(ExposureMode.Fixed);
                    ex.fixedExposure.Override(fixedEv);
                }
                if (noClouds) prof.Add<VolumetricClouds>(true).enable.Override(false);
                v.sharedProfile = prof;
            }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < wait) yield return null;
            if (forceQ >= 0 && GraphicsOptions.I != null)
            {
                GraphicsOptions.I.quality = Mathf.Clamp(forceQ, 0, GraphicsOptions.QualityNames.Length - 1);
                if (forceD >= 0) GraphicsOptions.I.distance = Mathf.Clamp(forceD, 0, 3);
                GraphicsOptions.I.Apply();
                Log("qualité imposée : " + GraphicsOptions.QualityNames[GraphicsOptions.I.quality] + " distance " + GraphicsOptions.I.distance);
            }
            Vector3 cible = Vector3.zero;
            if (foret)
            {
                // un pied d'arbre du sol forestier, vu de quelques mètres
                foreach (Transform g in Resources.FindObjectsOfTypeAll<Transform>())
                {
                    if (g.name != "Sol forestier" || !g.gameObject.scene.IsValid() || g.childCount == 0) continue;
                    Transform c = g.GetChild(g.childCount / 3);
                    for (int k = g.childCount / 3; k < g.childCount; k++)
                        if (g.GetChild(k).name.StartsWith(foretCible)) { c = g.GetChild(k); break; }
                    cible = c.position;
                    tp = new Vector2(cible.x + 3.2f, cible.z + 2.4f);
                    hasTp = true;
                    Log("forêt : " + c.name + " en " + cible.ToString("F1") + " (" + g.childCount + " éléments)");
                    break;
                }
            }
            if (!string.IsNullOrEmpty(lieu))
            {
                // un lieu nommé (ville, village…) : on se place en bordure, tourné vers le centre
                var wg = FindFirstObjectByType<WorldGenerator>();
                if (wg != null)
                    foreach (Poi p0 in wg.Pois)
                        if (p0.id == lieu)
                        {
                            cible = p0.position;
                            float rr = lieuDist >= 0f ? p0.radius * lieuDist : Mathf.Max(24f, p0.radius * 1.05f + 6f);
                            tp = new Vector2(p0.position.x + rr * 0.8f, p0.position.z - rr * 0.6f);
                            hasTp = true; foret = false; lieuVise = true;
                            Log("lieu : " + p0.displayName + " en " + p0.position.ToString("F1") + " rayon " + p0.radius);
                        }
            }
            if (hasTp && GameManager.I != null && GameManager.I.LocalPlayer != null)
            {
                float y = 50f;
                if (Physics.Raycast(new Vector3(tp.x, 500f, tp.y), Vector3.down, out RaycastHit hit, 1000f)) y = hit.point.y + 0.2f;
                GameManager.I.LocalPlayer.Teleport(new Vector3(tp.x, y, tp.y));
                Log("téléporté en " + new Vector3(tp.x, y, tp.y).ToString("F1"));
                for (int f = 0; f < 5; f++) yield return null;
                if (lieuVise && camHaut > 0f)
                {
                    Vector3 eye = new Vector3(tp.x, y + camHaut, tp.y);
                    Vector3 look = new Vector3(cible.x, cible.y + 3f, cible.z) - eye;
                    camPos = eye; camRot = Quaternion.LookRotation(look.normalized, Vector3.up); camLibre = true;
                    Log("caméra libre en " + eye.ToString("F1"));
                }
                if (lieuVise && interieur >= 0)
                {
                    // intérieurs de bâtiments intacts proches du lieu (une capture par bâtiment)
                    foreach (Transform g in Resources.FindObjectsOfTypeAll<Transform>())
                    {
                        if (g.name != "Plafond" || !g.gameObject.scene.IsValid() || g.parent == null) continue;
                        var col = g.GetComponent<Collider>();
                        if (col == null || col.bounds.size.x * col.bounds.size.z < 28f) continue;
                        bats.Add((Vector2.Distance(new Vector2(g.position.x, g.position.z), new Vector2(cible.x, cible.z)), g.parent, col.bounds));
                    }
                    bats.Sort((u, v) => u.Item1.CompareTo(v.Item1));
                    Log("intérieurs intacts : " + bats.Count);
                    PlaceInterieur(interieur);
                }
                if ((foret || lieuVise) && interieur < 0)
                {
                    Vector3 d0 = cible - new Vector3(tp.x, cible.y, tp.y);
                    GameManager.I.LocalPlayer.SetLook(Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg, lieuVise ? 3f : 14f);
                }
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sans-details") >= 0)
                foreach (Terrain t in Terrain.activeTerrains) { t.detailObjectDistance = 0f; Log("détails coupés"); }
            if (!string.IsNullOrEmpty(arme) && GameManager.I != null && GameManager.I.LocalPlayer != null)
            {
                var pinv = GameManager.I.LocalPlayer.Inventory;
                // plusieurs armes séparées par des virgules : une par capture
                foreach (string a0 in arme.Split(',')) { Log("don de l'arme : " + a0); pinv.Give(a0, 1, 1f); }
                Log("arme donnée");
                for (int f = 0; f < 30; f++) yield return null;
                string a1 = arme.Split(',')[0];
                for (int k = 0; k < 6; k++)
                    if (pinv.inv.slots[24 + k].id == a1) { pinv.selected = k; Log("arme en main : " + a1); }
                for (int f = 0; f < 30; f++) yield return null;
            }
            if (diagCube && Camera.main != null)
            {
                // témoins : un pavé gris à plat et un pavé blanc, devant la caméra, posés au sol
                Transform ct = Camera.main.transform;
                Vector3 fw = Vector3.ProjectOnPlane(ct.forward, Vector3.up).normalized;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 c0 = ct.position + fw * 5f + Vector3.Cross(Vector3.up, fw) * (k == 0 ? -1.6f : 1.6f);
                    if (Terrain.activeTerrain != null) c0.y = Terrain.activeTerrain.SampleHeight(c0) + Terrain.activeTerrain.transform.position.y;
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "Témoin " + k;
                    Destroy(cube.GetComponent<Collider>());
                    cube.transform.position = c0 + Vector3.up * 0.15f;
                    cube.transform.localScale = new Vector3(2.5f, 0.3f, 2.5f);
                    var m = new Material(Shader.Find("HDRP/Lit"));
                    m.SetColor("_BaseColor", k == 0 ? new Color(0.5f, 0.5f, 0.5f) : Color.white);
                    m.SetFloat("_Smoothness", 0.1f);
                    cube.GetComponent<Renderer>().sharedMaterial = m;
                }
                Log("témoins posés devant " + ct.position.ToString("F1"));
            }
            if (hide.Count > 0 || hasTp || diagCube)
            {
                Masquer();
                float tA = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tA < 12f) yield return null;
            }
            if (planche) { try { Planche(); } catch (System.Exception e) { Log("planche : " + e.Message); } }
            for (int i = 0; i < count; i++)
            {
                if (noArcade) Arcade.Outlines = false;
                if (abRendu)
                {
                    // 0 normal, 1 sans herbe ni débris, 2 sans ombres du soleil, 3 sans arbres, 4 normal (contrôle)
                    Terrain ter = Terrain.activeTerrain;
                    Light sun = RenderSettings.sun;
                    if (ter != null && abDetail < 0f) { abDetail = ter.detailObjectDistance; abTree = ter.treeDistance; }
                    if (ter != null) { ter.detailObjectDistance = i == 1 ? 0f : abDetail; ter.treeDistance = i == 3 ? 0f : abTree; }
                    if (sun != null) sun.shadows = i == 2 ? LightShadows.None : LightShadows.Soft;
                    for (int f = 0; f < 12; f++) yield return null;
                    Log("A/B " + (new[] { "normal", "sans herbe", "sans ombres soleil", "sans arbres", "normal" })[Mathf.Min(i, 4)] + " : " + RenderStats.Log());
                }
                string[] armes = string.IsNullOrEmpty(arme) ? new string[0] : arme.Split(',');
                if (i > 0 && i < armes.Length && GameManager.I != null && GameManager.I.LocalPlayer != null)
                {
                    var pinv2 = GameManager.I.LocalPlayer.Inventory;
                    for (int k = 0; k < 6; k++)
                        if (pinv2.inv.slots[24 + k].id == armes[i]) { pinv2.selected = k; Log("arme en main : " + armes[i]); }
                    for (int f = 0; f < 30; f++) yield return null;
                }
                var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
                if (lookSun && me != null && RenderSettings.sun != null)
                {
                    Vector3 f = RenderSettings.sun.transform.forward;
                    me.SetLook(Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg + 12f, -Mathf.Asin(Mathf.Clamp(-f.y, -1f, 1f)) * Mathf.Rad2Deg + 14f);
                }
                if (inventory && i == count - 1 && InventoryUI.I != null && !InventoryUI.I.IsOpen)
                {
                    InventoryUI.I.Open();
                    float tInv = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tInv < 6f) yield return null;
                }
                if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time;
                if (sansHud) foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
                yield return new WaitForEndOfFrame();
                string p = Path.Combine(dir, "capture_" + i.ToString("00") + ".png");
                Camera cam = Camera.main;
                if (Application.isEditor)
                {
                    // éditeur en mode batch : pas d'écran, on rend la caméra dans une texture
                    if (cam != null)
                    {
                        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                        var old = cam.targetTexture;
                        cam.targetTexture = rt;
                        yield return null; yield return null;
                        yield return new WaitForEndOfFrame();
                        for (int k = 0; k < 3; k++) cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                        RenderTexture.active = prev; cam.targetTexture = old;
                        File.WriteAllBytes(p, tex.EncodeToPNG());
                        Destroy(tex); rt.Release(); Destroy(rt);
                    }
                }
                else ScreenCapture.CaptureScreenshot(p);
                Masquer();
                if (diagShadows) DiagOmbres(cam);
                if (diagRendu && i == 0) { DiagRendu(cam); DiagLod(cam); }
                string where = cam != null ? cam.transform.position.ToString("F1") + " rot " + cam.transform.eulerAngles.ToString("F0") : "pas de caméra";
                Log(p + " t=" + Time.realtimeSinceStartup.ToString("0.0") + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0.0")
                    + " cam=" + where + " heure=" + (DayNightCycle.Instance != null ? DayNightCycle.Instance.Hours.ToString("0.0") : "?")
                    + " arcade=" + Arcade.Outlines + " " + RenderStats.Log());
                if (interieur >= 0 && i + 1 < count) PlaceInterieur(interieur + i + 1);
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < dt) yield return null;
            }
            yield return null;
#if UNITY_EDITOR
            if (Application.isBatchMode) { UnityEditor.EditorApplication.Exit(0); yield break; }
#endif
            Application.Quit();
            // si la fermeture est retenue (sauvegarde, confirmation), on force la sortie
            float t2 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t2 < 20f) yield return null;
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }
    }
}
