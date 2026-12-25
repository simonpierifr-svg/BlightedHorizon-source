using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Codex du jeu : photographie en studio de tout le contenu (objets, créatures, plantes, décor, construction)
    /// et relevé des données (caractéristiques, recettes, butin, prix). Inactif sans l'option.
    /// -codex &lt;dossier&gt;          au menu : studio et données
    /// -codex-monde &lt;dossier&gt;    avec -solo -marche-auto : une vue par lieu et par biome, et le compte des exemplaires
    /// </summary>
    public class Codex : MonoBehaviour
    {
        const int Couche = 31;
        static readonly int Px = int.TryParse(Environment.GetEnvironmentVariable("BH_CODEX_PX"), out int px0) ? px0 : 900;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        string dir;
        bool monde;
        Camera cam;
        Transform plateau;
        Light cle, appoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] == "-codex" || a[i] == "-codex-monde")
                {
                    var go = new GameObject("Codex");
                    Cinematique.Muette = true; DontDestroyOnLoad(go);
                    var c = go.AddComponent<Codex>();
                    c.dir = a[i + 1];
                    c.monde = a[i] == "-codex-monde";
                    return;
                }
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
            if (monde) yield return Monde();
            else yield return Tout();
            Log("CODEX_FINI " + Time.realtimeSinceStartup.ToString("0", Inv) + " s");
            Application.Quit();
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 15f) yield return null;
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        // ------------------------------------------------------------------ studio

        void Studio()
        {
            foreach (Camera c in Camera.allCameras) c.enabled = false;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) l.enabled = false;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.enabled = false;

            var go = new GameObject("Appareil photo du codex") { layer = Couche };
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << Couche;
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            var hd = go.AddComponent<HDAdditionalCameraData>();
            hd.volumeLayerMask = 1 << Couche;
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.02f, 0.022f, 0.025f);
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            hd.stopNaNs = true;
            hd.customRenderingSettings = true;
            foreach (string f in new[] { "MotionBlur", "DepthOfField", "AtmosphericScattering", "Volumetrics", "FilmGrain", "ChromaticAberration", "LensDistortion", "Vignette", "SSGI", "SSR", "ContactShadows", "ScreenSpaceShadows", "VolumetricClouds", "ReprojectionForVolumetrics", "LensFlareDataDriven", "LensFlareScreenSpace", "Water" })
                if (Enum.TryParse<FrameSettingsField>(f, out var r))
                {
                    hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)r] = true;
                    hd.renderingPathCustomFrameSettings.SetEnabled(r, false);
                }

            var vg = new GameObject("Réglages du studio") { layer = Couche };
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 5000f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var ex = p.Add<Exposure>(true);
            ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(13.6f);
            p.Add<VisualEnvironment>(true).skyType.Override(3);
            var g = p.Add<GradientSky>(true);
            g.top.Override(new Color(0.78f, 0.84f, 0.95f)); g.middle.Override(new Color(0.62f, 0.64f, 0.68f)); g.bottom.Override(new Color(0.34f, 0.33f, 0.32f));
            g.skyIntensityMode.Override(SkyIntensityMode.Lux); g.desiredLuxValue.Override(13000f);
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var sh = p.Add<HDShadowSettings>(true); sh.maxShadowDistance.Override(16f);
            var ao = p.Add<ScreenSpaceAmbientOcclusion>(true); ao.intensity.Override(0.9f); ao.radius.Override(0.25f);
            v.sharedProfile = p;

            plateau = new GameObject("Plateau") { layer = Couche }.transform;
            plateau.position = new Vector3(0f, 2000f, 0f);
            var fond = new GameObject("Fond") { layer = Couche };
            fond.transform.SetParent(plateau, false);
            fond.AddComponent<MeshFilter>().sharedMesh = Cyclo();
            Material mf = Mats.Lit(new Color(0.23f, 0.235f, 0.24f), 0.12f);
            Mats.DoubleSided(mf);
            fond.AddComponent<MeshRenderer>().sharedMaterial = mf;

            cle = Lampe(new Color(1f, 0.95f, 0.88f), 46000f, Quaternion.Euler(46f, 42f, 0f), true);
            appoint = Lampe(new Color(0.8f, 0.88f, 1f), 9000f, Quaternion.Euler(22f, -118f, 0f), false);
        }

        Light Lampe(Color c, float lux, Quaternion q, bool ombres)
        {
            var go = new GameObject("Lampe") { layer = Couche };
            Light l = Lights.Sun(go, c, lux);
            l.shadows = ombres ? LightShadows.Soft : LightShadows.None;
            go.transform.rotation = q;
            return l;
        }

        // fond de studio : sol plat relié au mur par un arrondi
        static Mesh Cyclo()
        {
            var prof = new List<Vector2> { new Vector2(-9f, 0f), new Vector2(2.2f, 0f) };
            for (int i = 1; i <= 14; i++) { float a = i / 14f * Mathf.PI * 0.5f; prof.Add(new Vector2(2.2f + 3f * Mathf.Sin(a), 3f - 3f * Mathf.Cos(a))); }
            prof.Add(new Vector2(5.2f, 14f));
            int n = prof.Count;
            var vs = new Vector3[n * 2]; var ts = new List<int>();
            for (int i = 0; i < n; i++)
            {
                vs[i * 2] = new Vector3(-16f, prof[i].y, prof[i].x);
                vs[i * 2 + 1] = new Vector3(16f, prof[i].y, prof[i].x);
                if (i + 1 < n) ts.AddRange(new[] { i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3 });
            }
            var m = new Mesh { name = "Fond de studio", vertices = vs, triangles = ts.ToArray() };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Bounds Boite(GameObject go)
        {
            var l = new List<Renderer>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (r.enabled && !(r is ParticleSystemRenderer)) l.Add(r);
            return CharacterRig.MeasuredBounds(l.ToArray());
        }

        /// Photographie un modèle posé sur le plateau, ramené à une taille d'un mètre. portrait : cadre la tête (haut de la silhouette).
        void Photo(string cat, string id, GameObject go, float tour = 32f, float plongee = 13f, float portrait = 0f, Transform tete = null, bool fige = false)
        {
            try
            {
                if (go == null) { Log("absent " + cat + "/" + id); return; }
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (LODGroup lg in go.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0);
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Couche;
                // la boîte de visibilité d'un modèle animé ne suit pas le changement d'échelle : sans cela le gros plan du visage est vide
                foreach (SkinnedMeshRenderer sk in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { sk.updateWhenOffscreen = false; sk.localBounds = new Bounds(Vector3.zero, Vector3.one * 1000f); }
                Quaternion q0 = go.transform.rotation;
                Bounds b0 = Boite(go);
                Vector3 taille = b0.size;
                go.transform.rotation = Quaternion.Euler(0f, tour, 0f) * q0;
                if (fige) go.transform.rotation = q0;   // modèle animé : la peau affichée a une image de retard sur tout changement de pose ou d'échelle
                float k = fige ? 1f : 1f / Mathf.Max(0.0001f, Mathf.Max(taille.x, Mathf.Max(taille.y, taille.z)));
                go.transform.localScale *= k;
                Physics.SyncTransforms();
                Bounds b = Boite(go);
                if (!fige) go.transform.position += plateau.position - new Vector3(b.center.x, b.min.y, b.center.z);
                b = Boite(go);
                if (portrait > 0f)
                {
                    float h = b.size.y * portrait;
                    Vector3 ct = tete != null ? tete.position + Vector3.up * h * 0.2f : new Vector3(b.center.x, b.max.y - h * 0.5f, b.center.z);
                    b = new Bounds(ct, new Vector3(h, h, h));
                }
                Quaternion rc = Quaternion.Euler(plongee, 0f, 0f);
                float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), d = 0f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = Quaternion.Inverse(rc) * Vector3.Scale(b.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1));
                    d = Mathf.Max(d, Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.y)) / tan - c.z);
                }
                cam.transform.SetPositionAndRotation(b.center - rc * Vector3.forward * (d * 1.06f), rc);
                Declencher(Path.Combine(dir, cat, id + ".jpg"));
                Log("photo\t" + cat + "\t" + id + "\t" + taille.x.ToString("0.###", Inv) + "\t" + taille.y.ToString("0.###", Inv) + "\t" + taille.z.ToString("0.###", Inv) + "\t" + Tris(go));
            }
            catch (Exception e) { Log("échec " + cat + "/" + id + " : " + e.Message); }
            finally { if (go != null && !fige) DestroyImmediate(go); }
        }

        static long Tris(GameObject go)
        {
            long n = 0;
            var gardes = new HashSet<Renderer>(); bool lod = false;
            foreach (LODGroup lg in go.GetComponentsInChildren<LODGroup>())
            {
                var l = lg.GetLODs(); if (l.Length == 0) continue; lod = true;
                foreach (Renderer r in l[0].renderers) if (r != null) gardes.Add(r);
            }
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (lod && !gardes.Contains(r)) continue;
                Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null);
                if (m == null) continue;
                for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) / 3;
            }
            return n;
        }

        void Declencher(string fichier)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            var rt = RenderTexture.GetTemporary(Px, Px, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            var avant = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(Px, Px, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Px, Px), 0, 0); t.Apply();
            RenderTexture.active = avant;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(fichier, t.EncodeToJPG(92));
            DestroyImmediate(t);
        }

        static string[] Noms(string env) => (Environment.GetEnvironmentVariable(env) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        IEnumerator Tout()
        {
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 8f) yield return null;
            Donnees();
            Log("données écrites");
            // objets : même modèle et même pose que dans l'inventaire
            IconFactory.Taille = 640;
            foreach (ItemDef d in new List<ItemDef>(Items.All))
            {
                if (d == null || string.IsNullOrEmpty(d.id)) continue;
                Texture2D t = null;
                try { t = IconFactory.Get(d.id); } catch (Exception e) { Log("icône " + d.id + " : " + e.Message); }
                if (t == null) { Log("sans icône " + d.id); continue; }
                Directory.CreateDirectory(Path.Combine(dir, "objets"));
                File.WriteAllBytes(Path.Combine(dir, "objets", d.id + ".jpg"), t.EncodeToJPG(92));
            }
            Log("objets photographiés " + Time.realtimeSinceStartup.ToString("0", Inv) + " s");
            yield return null;

            Studio();
            yield return null;
            for (int i = 0; i < 4; i++) { var c0 = GameObject.CreatePrimitive(PrimitiveType.Cube); c0.GetComponent<Renderer>().sharedMaterial = Mats.Lit(Color.gray, 0.2f); Photo("essai", "chauffe", c0); yield return null; }

            // créatures et personnages
            foreach (string m in new[] { "Infecte_Rodeur", "Infecte_Hazmat", "Infecte_Ecorche", "Infecte_Soldat", "Infecte_Femme", "Infecte_Ouvrier", "Soldat_Garde", "Soldat_Mercenaire", "Soldat_Garde:bleu", "Soldat_Garde:ocre", "Soldat_Garde:vert", "Soldat_Mercenaire:brun", "Soldat_Mercenaire:gris", "Soldat_Mercenaire:noir" })
            {
                string[] mt = m.Split(':');
                var racine = new GameObject("Créature").transform;
                racine.position = plateau.position;
                CharacterRig r = CharacterRig.Spawn(mt[0], racine, 1.75f, null, mt.Length > 1 ? mt[1] : null);
                racine.rotation = Quaternion.Euler(0f, 158f, 0f);
                foreach (SkinnedMeshRenderer sk in racine.GetComponentsInChildren<SkinnedMeshRenderer>()) { sk.updateWhenOffscreen = false; sk.localBounds = new Bounds(Vector3.zero, Vector3.one * 1000f); }
                for (int i = 0; i < 12; i++) yield return null;
                if (r == null) { Log("absent creatures/" + m); continue; }
                foreach (Renderer x in racine.GetComponentsInChildren<Renderer>()) x.enabled = true;
                Photo("creatures", m.Replace(':', '_'), racine.gameObject, 158f, 6f, fige: true);
                Photo("creatures", m.Replace(':', '_') + "_visage", racine.gameObject, 158f, 4f, 0.2f, r.head, true);
                DestroyImmediate(racine.gameObject);
                yield return null;
            }
            foreach (string an in new[] { "biche", "cerf", "sanglier", "loup", "ane" }) { yield return Bete(an); }

            foreach (string id in Noms("BH_CODEX_PLANTES"))
            {
                Photo("plantes", id, Vegetation.Prefab(id, null), 20f, 7f);
                yield return null;
            }
            foreach (string id in Noms("BH_CODEX_DECOR"))
            {
                Vector3 n = PropLibrary.NativeDims(id);
                Photo("decor", id, PropLibrary.Spawn(id, plateau.position, 0f, Mathf.Max(0.01f, Mathf.Max(n.x, n.z)), null, collider: false), 148f, 16f);
                yield return null;
            }
            Resources.UnloadUnusedAssets();
            foreach (string id in Noms("BH_CODEX_KIT"))
            {
                GameObject pf = Resources.Load<GameObject>("Kit/" + id);
                GameObject go = pf != null ? Instantiate(pf) : null;
                if (go != null) foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>())
                {
                    Material[] ms = mr.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = RoleKit(ms[i] != null ? ms[i].name.Split(' ', '.')[0].ToLowerInvariant() : "pierre");
                    mr.sharedMaterials = ms;
                }
                Photo("facades", id, go, 148f, 10f);
                yield return null;
            }
            for (int p = 0; p < BuildingBlock.PieceNames.Length; p++)
            {
                Photo("construction", "piece_" + p, BuildingBlock.BuildGeometry((Piece)p, BuildingBlock.TierMat(1), null, false), 148f, 18f);
                yield return null;
            }
            for (int t = 0; t < 5; t++)
            {
                Photo("construction", "niveau_" + t, BuildingBlock.BuildGeometry(Piece.Encadrement, BuildingBlock.TierMat(t), null, false), 150f, 10f);
                yield return null;
            }
            var bras = Resources.Load<GameObject>("FirstPerson/Bras");
            if (bras != null) {
                var gb = Instantiate(bras);
                foreach (SkinnedMeshRenderer sk in gb.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Material[] ms = sk.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        string n = ms[i] != null ? ms[i].name.Split(' ')[0].ToLowerInvariant() : "bras";
                        ms[i] = Mats.Lit(Color.white, n == "gant" ? 0.25f : 0.08f);
                        Mats.Albedo(ms[i], Resources.Load<Texture2D>("FirstPerson/Bras_" + n + "_diff"));
                        Mats.Normal(ms[i], Resources.Load<Texture2D>("FirstPerson/Bras_" + n + "_normal"));
                    }
                    sk.sharedMaterials = ms;
                }
                yield return null; yield return null; Photo("creatures", "Bras", gb, 200f, 25f); }
        }

        static Material kPierre, kPlanche, kCadre, kVerre, kFond;

        static Material RoleKit(string r)
        {
            Material M(string tex, float s)
            {
                Material m = Mats.Lit(Color.white, s);
                Mats.Albedo(m, Resources.Load<Texture2D>("Textures/" + tex));
                Mats.Normal(m, Resources.Load<Texture2D>("Textures/" + tex + "_nor"));
                return m;
            }
            if (kPierre == null)
            {
                kPierre = M("W_enduit", 0.12f); kPlanche = M("M_planks", 0.1f);
                kCadre = Mats.Lit(new Color(0.72f, 0.7f, 0.66f), 0.25f); kVerre = Mats.Lit(new Color(0.06f, 0.08f, 0.09f), 0.9f); kFond = Mats.Lit(new Color(0.02f, 0.02f, 0.02f), 0.1f);
            }
            switch (r) { case "planche": return kPlanche; case "cadre": return kCadre; case "verre": return kVerre; case "fond": return kFond; default: return kPierre; }
        }

        // animal : le composant du jeu fabrique lui-même son modèle ; ici, sans réseau, on reprend le modèle et ses textures
        IEnumerator Bete(string an)
        {
            string dos = an == "biche" ? "cerf" : an;
            GameObject pf = Resources.Load<GameObject>("Animals/" + dos + "/" + dos);
            if (pf == null) { Log("absent creatures/" + an); yield break; }
            GameObject go = Instantiate(pf);
            Texture2D[] tex = Resources.LoadAll<Texture2D>("Animals/" + dos);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                string nr = r.name.ToLowerInvariant();
                if (an == "biche" && (nr.Contains("horn") || nr.Contains("chifre"))) { r.gameObject.SetActive(false); continue; }
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    string n = ms[i] != null ? ms[i].name.ToLowerInvariant().Split(' ')[0] : "";
                    Texture2D td = null, tn = null;
                    foreach (Texture2D t in tex)
                    {
                        string nt = t.name.ToLowerInvariant();
                        if ((n.Length > 0 && nt.Contains(n)) || (tex.Length <= 2 && nt.EndsWith("_diff"))) { if (nt.Contains("normal")) tn = t; else td = t; }
                    }
                    Color c = n.Contains("eye") ? new Color(0.05f, 0.04f, 0.03f) : n.Contains("claw") ? new Color(0.12f, 0.1f, 0.08f) : n.Contains("teeth") ? new Color(0.75f, 0.7f, 0.6f) : Color.white;
                    Material m = Mats.Lit(c, 0.2f);
                    if (td != null) Mats.Albedo(m, td);
                    if (tn != null) Mats.Normal(m, tn);
                    if (n.Contains("fur")) Mats.Cutout(m, 0.35f);
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
                if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true;
            }
            Animation a = go.GetComponentInChildren<Animation>();
            if (a != null)
            {
                string clip = null;
                foreach (AnimationState s in a) { string l = s.name.ToLowerInvariant(); bool repos = l.Contains("idle") || l.Contains("default"); if (clip == null || repos) clip = s.name; if (repos) break; }
                if (clip != null) { a.Play(clip); a[clip].time = 0.3f; a.Sample(); }
            }
            for (int i = 0; i < 4; i++) yield return null;
            Photo("creatures", an, go, 118f, 7f);
            yield return null;
        }

        // ------------------------------------------------------------------ données du jeu

        static string J(string s) => s == null ? "null" : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", "") + "\"";
        static string N(float f) => f.ToString("0.####", Inv);

        void Donnees()
        {
            var o = new StringBuilder("{\n\"objets\":[\n");
            bool un = true;
            foreach (ItemDef d in Items.All)
            {
                if (d == null) continue;
                if (!un) o.Append(",\n"); un = false;
                o.Append("{\"id\":" + J(d.id) + ",\"nom\":" + J(d.name) + ",\"genre\":" + J(d.kind.ToString()) + ",\"desc\":" + J(d.desc) + ",\"pile\":" + d.stack
                    + ",\"usure\":" + N(d.maxCondition) + ",\"degats\":" + N(d.damage) + ",\"portee\":" + N(d.range) + ",\"cadence\":" + N(d.cooldown) + ",\"bois\":" + N(d.woodPower) + ",\"pierre\":" + N(d.stonePower)
                    + ",\"bruit\":" + N(d.noise) + ",\"faim\":" + N(d.hunger) + ",\"soif\":" + N(d.thirst) + ",\"soin\":" + N(d.heal) + ",\"infection\":" + N(d.infection)
                    + ",\"munition\":" + J(d.ammo) + ",\"chargeur\":" + d.mag + ",\"plombs\":" + d.pellets + ",\"auto\":" + (d.auto ? "true" : "false") + ",\"rechargement\":" + N(d.reload)
                    + ",\"emplacement\":" + d.wearSlot + ",\"armure\":" + N(d.armor) + ",\"morsure\":" + N(d.biteProtect) + ",\"chaleur\":" + N(d.warmth) + ",\"toxique\":" + N(d.toxic) + ",\"lumiere\":" + N(d.light)
                    + ",\"souffle\":" + N(d.blastRadius) + ",\"feu\":" + N(d.fireRadius) + ",\"modele\":" + J(IconFactory.ModelOf(d.id)) + "}");
            }
            o.Append("\n],\n\"recettes\":[\n"); un = true;
            foreach (Recipe r in Crafting.All)
            {
                if (!un) o.Append(",\n"); un = false;
                var c = new List<string>();
                foreach (var x in r.cost) c.Add("[" + J(x.id) + "," + x.n + "]");
                o.Append("{\"id\":" + J(r.result) + ",\"onglet\":" + J(r.tab) + ",\"n\":" + r.amount + ",\"temps\":" + N(r.time) + ",\"etabli\":" + r.tier + ",\"cout\":[" + string.Join(",", c) + "]}");
            }
            o.Append("\n],\n\"butin\":{\n"); un = true;
            foreach (string t in Enum.GetNames(typeof(LootTable)))
            {
                FieldInfo f = typeof(LootCrate).GetField(t, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public);
                if (f == null || !(f.GetValue(null) is ValueTuple<string, int, int, int>[] l)) continue;
                if (!un) o.Append(",\n"); un = false;
                var c = new List<string>();
                foreach (var x in l) c.Add("[" + J(x.Item1) + "," + x.Item2 + "," + x.Item3 + "," + x.Item4 + "]");
                o.Append(J(t) + ":[" + string.Join(",", c) + "]");
            }
            o.Append("\n},\n\"vend\":["); un = true;
            foreach (var x in Economy.Sells) { if (!un) o.Append(","); un = false; o.Append("[" + J(x.id) + "," + x.n + "," + x.price + "]"); }
            o.Append("],\n\"achete\":["); un = true;
            foreach (var x in Economy.Buys) { if (!un) o.Append(","); un = false; o.Append("[" + J(x.id) + "," + x.n + "," + x.price + "]"); }
            o.Append("],\n\"construction\":["); un = true;
            for (int t = 0; t < BuildingRules.Count; t++) { if (!un) o.Append(","); un = false; o.Append("[" + J(BuildingRules.Names[t]) + "," + N(BuildingRules.Health[t]) + "," + J(BuildingRules.UpgradeCost[t].id) + "," + BuildingRules.UpgradeCost[t].n + "]"); }
            o.Append("]\n}\n");
            File.WriteAllText(Path.Combine(dir, "jeu.json"), o.ToString());
        }

        // ------------------------------------------------------------------ tour de l'île

        static bool libre;
        static Vector3 camPos;
        static Quaternion camRot;

        void OnEnable() { RenderPipelineManager.beginCameraRendering += AvantRendu; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= AvantRendu; }
        static void AvantRendu(ScriptableRenderContext ctx, Camera c) { if (libre && c == Camera.main) c.transform.SetPositionAndRotation(camPos, camRot); }
        void LateUpdate() { if (libre && Camera.main != null) Camera.main.transform.SetPositionAndRotation(camPos, camRot); }

        void Compter()
        {
            var n = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string s = t.name;
                if (t.GetComponentInParent<Codex>() != null || s.Contains("_LOD")) continue;
                n.TryGetValue(s, out int k); n[s] = k + 1;
            }
            var o = new StringBuilder();
            foreach (var kv in n) if (PropLibrary.Has(kv.Key) || kv.Value > 3) o.AppendLine("objet\t" + kv.Key + "\t" + kv.Value);
            foreach (Terrain t in Terrain.activeTerrains)
            {
                TerrainData td = t.terrainData;
                var arb = new int[td.treePrototypes.Length];
                foreach (TreeInstance ti in td.treeInstances) arb[ti.prototypeIndex]++;
                for (int i = 0; i < arb.Length; i++) o.AppendLine("arbre\t" + (td.treePrototypes[i].prefab != null ? td.treePrototypes[i].prefab.name : "?") + "\t" + arb[i]);
                int res = td.detailResolution;
                for (int i = 0; i < td.detailPrototypes.Length; i++)
                {
                    long s = 0; int[,] m = td.GetDetailLayer(0, 0, res, res, i);
                    foreach (int x in m) s += x;
                    var p = td.detailPrototypes[i];
                    o.AppendLine("herbe\t" + (p.prototype != null ? p.prototype.name : p.prototypeTexture != null ? p.prototypeTexture.name : "?") + "\t" + s);
                }
                foreach (TerrainLayer l in td.terrainLayers)
                    if (l != null) o.AppendLine("sol\t" + (l.diffuseTexture != null ? l.diffuseTexture.name : "?") + "\t" + l.tileSize.x.ToString("0.##", Inv));
            }
            File.WriteAllText(Path.Combine(dir, "comptes.tsv"), o.ToString());
        }

        IEnumerator Monde()
        {
            float t0 = Time.realtimeSinceStartup;
            WorldGenerator wg = null;
            while (Time.realtimeSinceStartup - t0 < 900f)
            {
                wg = FindFirstObjectByType<WorldGenerator>();
                if (wg != null && wg.Pois.Count > 20 && GameManager.I != null && GameManager.I.LocalPlayer != null) break;
                yield return null;
            }
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 25f) yield return null;
            if (wg == null || GameManager.I == null || GameManager.I.LocalPlayer == null) { Log("île absente"); yield break; }
            var me = GameManager.I.LocalPlayer;
            var st = me.GetComponent<PlayerStats>(); if (st != null) st.invincible = true;
            var vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1000f;
            var pr = ScriptableObject.CreateInstance<VolumeProfile>();
            pr.Add<VolumetricClouds>(true).enable.Override(false);
            vol.sharedProfile = pr;
            try { Compter(); Log("exemplaires comptés"); } catch (Exception e) { Log("compte : " + e.Message); }
            foreach (Poi p in wg.Pois)
                Log("lieu\t" + p.id + "\t" + p.displayName + "\t" + p.radius.ToString("0", Inv) + "\t" + p.position.x.ToString("0", Inv) + "\t" + p.position.y.ToString("0.0", Inv) + "\t" + p.position.z.ToString("0", Inv) + "\t" + wg.BiomeAt(p.position.x, p.position.z));

            var vues = new List<(string id, Vector3 cible, float rayon)>();
            // un point typique par biome, loin des lieux et des routes
            var rng = new System.Random(7);
            foreach (Biome b in Enum.GetValues(typeof(Biome)))
                for (int k = 0; k < 6000; k++)
                {
                    float x = (float)(rng.NextDouble() * 2 - 1) * 900f, z = (float)(rng.NextDouble() * 2 - 1) * 900f, h = wg.HeightAt(x, z);
                    if (h < 2.2f || wg.BiomeAt(x, z) != b) continue;
                    bool loin = true;
                    foreach (Poi p in wg.Pois) if (Vector2.Distance(new Vector2(p.position.x, p.position.z), new Vector2(x, z)) < p.radius + 45f) { loin = false; break; }
                    if (!loin) continue;
                    vues.Add(("biome_" + b, new Vector3(x, h, z), -1f));
                    break;
                }
            foreach (Poi p in wg.Pois) vues.Add((p.id, p.position, p.radius));

            var arbres = new List<Vector2>();
            foreach (Terrain t in Terrain.activeTerrains)
                foreach (TreeInstance ti in t.terrainData.treeInstances)
                {
                    Vector3 w = Vector3.Scale(ti.position, t.terrainData.size) + t.transform.position;
                    arbres.Add(new Vector2(w.x, w.z));
                }
            string seuls = Environment.GetEnvironmentVariable("BH_CODEX_LIEUX") ?? "";
            foreach (var v in vues)
            {
                if (seuls.Length > 0 && ("," + seuls + ",").IndexOf("," + v.id + ",", StringComparison.Ordinal) < 0) continue;
                float h = v.rayon > 0f ? Mathf.Clamp(v.rayon * 0.32f, 5f, 17f) : 1.75f, dist = v.rayon > 0f ? Mathf.Max(24f, v.rayon * 1.02f + 6f) : 9f;
                if (v.id == "dome" || v.id == "phare" || v.id == "radio" || v.id == "excavatrice") { dist *= 1.45f; h *= 1.2f; }
                Vector3 vise = v.cible + Vector3.up * (v.rayon > 0f ? 2.5f : 1.2f), mieux = v.cible + new Vector3(dist, h, 0f);
                float note = float.MinValue;
                Vector3 sol = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.3f, -0.9f, 0.3f);
                // la meilleure place autour du lieu : vue dégagée, soleil plutôt dans le dos
                for (int a = 0; a < 16; a++)
                {
                    float an = a * Mathf.PI / 8f;
                    Vector3 d = new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an)), pc = v.cible + d * dist;
                    pc.y = Mathf.Max(wg.HeightAt(pc.x, pc.z), 0f) + h;
                    float n = -Vector3.Dot(d, new Vector3(sol.x, 0f, sol.z).normalized) * 1.2f - Mathf.Abs(pc.y - h - v.cible.y) * 0.05f;
                    for (int k = 0; k < 9; k++)
                    {
                        Vector3 c = vise + new Vector3((k % 3 - 1) * 0.35f, 0f, (k / 3 - 1) * 0.35f) * Mathf.Max(3f, v.rayon);
                        Vector3 r = c - pc; float l = r.magnitude;
                        n += Physics.Raycast(pc, r / l, out RaycastHit hit, l, ~0, QueryTriggerInteraction.Ignore) ? hit.distance / l * 0.8f : 1f;
                        if (Physics.CheckSphere(pc, 1.2f, ~0, QueryTriggerInteraction.Ignore)) n -= 1.5f;
                    }
                    // un arbre devant l'objectif cache tout, même sans collision
                    Vector2 p0 = new Vector2(pc.x, pc.z), dir2 = (new Vector2(vise.x, vise.z) - p0).normalized;
                    foreach (Vector2 ar in arbres)
                    {
                        Vector2 e = ar - p0; float av = Vector2.Dot(e, dir2);
                        if (e.sqrMagnitude < 30f) n -= 4f;
                        else if (av > 0f && av < dist * 0.6f && Mathf.Abs(e.x * dir2.y - e.y * dir2.x) < 1.5f + av * 0.25f) n -= 1f;
                    }
                    if (n > note) { note = n; mieux = pc; }
                }
                float yj = Mathf.Max(mieux.y - h, 0.5f) + 0.3f;
                me.enabled = true;
                me.Teleport(new Vector3(mieux.x, yj, mieux.z));
                camPos = mieux; camRot = Quaternion.LookRotation((vise - mieux).normalized, Vector3.up); libre = true;
                yield return null;
                me.enabled = false;   // sinon le script du joueur reprend la caméra après nous, à chaque image
                for (int f = 0; f < 6; f++)
                {
                    if (DayNightCycle.Instance != null) DayNightCycle.Instance.time = 260f;
                    foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
                    foreach (var vm in FindObjectsByType<ViewModel>(FindObjectsSortMode.None)) foreach (Renderer r in vm.GetComponentsInChildren<Renderer>()) r.enabled = false;
                    yield return null;
                }
                yield return new WaitForEndOfFrame();
                Directory.CreateDirectory(Path.Combine(dir, "lieux"));
                var tx = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "lieux", v.id + ".jpg"), tx.EncodeToJPG(92));
                Destroy(tx);
                Log("vue\t" + v.id + "\t" + mieux.ToString("F0") + "\t" + Time.realtimeSinceStartup.ToString("0", Inv) + " s");
            }
        }
    }
}
