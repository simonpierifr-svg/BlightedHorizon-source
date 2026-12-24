using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Mesures de l'audit (étape 0) : un seul réglage changé à la fois, pendant la partie. Rien n'est enregistré dans le projet.
    ///   -mesure nuit              0 tel quel, 1 lune 0,5 lux, 2 ciel 1 lux, 3 lune 0,5 et ciel 1, 4 comme 3 avec exposition sans limite basse, 5 lune 0,5 et ciel 0,1
    ///   -mesure herbe:dossier     0 et 2 telle quelle, 1 et 3 avec la carte de découpe d'origine (dossier/plante.png)
    ///   -mesure interieur         0 tel quel, 1 sans les facteurs 0,3 et 0,35, 2 rebond à l'écran, 3 les deux
    ///   -mesure cout              0 tel quel, 1 sans herbe, 2 sans ombres du soleil, 3 sans arbres, 4 sans herbe ni arbres, 5 bâtiment seul
    /// </summary>
    public static class MesuresAudit
    {
        public static string Quoi;
        public static string Dossier;
        public static Bounds Batiment;

        static Volume vol;
        static GradientSky ciel;
        static Exposure expo;
        static IndirectLightingController ind;
        static GlobalIllumination gi;
        static float luneOrigine = -1f, dHerbe = -1f, dArbres;
        static readonly List<Renderer> caches = new List<Renderer>();
        static readonly Dictionary<Material, (Material origine, Texture2D decoupe)> plantes = new Dictionary<Material, (Material, Texture2D)>();

        static void Preparer()
        {
            if (vol != null) return;
            vol = new GameObject("Mesures de l'audit").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 2000f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = p;
            ciel = p.Add<GradientSky>();
            expo = p.Add<Exposure>();
            ind = p.Add<IndirectLightingController>();
            gi = p.Add<GlobalIllumination>();
            ciel.active = ind.active = gi.active = false;
            // l'exposition prend tout de suite sa valeur finale : seule la vitesse d'adaptation est changée, la même pour toutes les mesures
            expo.adaptationMode.Override(AdaptationMode.Fixed);
        }

        public static IEnumerator Variante(int i, float heure, Action<string> log)
        {
            if (Quoi == "ville") { yield return Ville(heure, log); yield break; }
            Preparer();
            var cy = DayNightCycle.Instance;
            var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (me != null) { var st = me.GetComponent<PlayerStats>(); if (st != null) st.invincible = true; }
            int images = 40;
            string nom = "?";
            if (Quoi == "nuit" && cy != null)
            {
                if (luneOrigine < 0f) luneOrigine = cy.moonLux;
                bool lune = i == 1 || i >= 3;
                float lux = i == 5 ? 0.1f : ((i >= 2 && i <= 4) ? 1f : -1f);
                cy.moonLux = lune ? 0.5f : luneOrigine;
                ciel.active = lux > 0f;
                ciel.desiredLuxValue.Override(Mathf.Max(lux, 0.01f));
                expo.limitMin.Override(-10f);
                expo.limitMin.overrideState = i == 4;
                nom = "lune " + cy.moonLux + " lux, ciel " + (lux > 0f ? lux.ToString() : "d'origine") + (i == 4 ? ", exposition sans limite basse" : "");
                (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
            }
            else if (Quoi == "herbe")
            {
                bool decoupe = (i & 1) == 1;
                Herbe(decoupe, log);
                if (me != null) me.SetLook(307f, i < 2 ? 6f : 34f);
                nom = decoupe ? "avec la découpe d'origine" : "telle quelle";
            }
            else if (Quoi == "interieur")
            {
                ind.active = i == 1 || i == 3;
                ind.indirectDiffuseLightingMultiplier.Override(1f);
                ind.reflectionLightingMultiplier.Override(1f);
                gi.active = i >= 2;
                gi.enable.Override(true);
                gi.quality.Override(2);
                gi.fullResolutionSS.Override(false);
                gi.tracing.Override(RayCastingMode.RayMarching);
                nom = (new[] { "tel quel", "sans facteurs 0,3 et 0,35", "avec rebond à l'écran", "rebond et sans facteurs" })[Mathf.Min(i, 3)];
                images = 30;
            }
            else if (Quoi == "cout")
            {
                Terrain ter = Terrain.activeTerrain;
                Light sun = RenderSettings.sun;
                if (ter != null && dHerbe < 0f) { dHerbe = ter.detailObjectDistance; dArbres = ter.treeDistance; }
                if (ter != null)
                {
                    ter.detailObjectDistance = (i == 1 || i >= 4) ? 0f : dHerbe;
                    ter.treeDistance = i >= 3 ? 0f : dArbres;
                }
                if (sun != null) sun.shadows = i == 2 ? LightShadows.None : LightShadows.Soft;
                foreach (var r in caches) if (r != null) r.enabled = true;
                caches.Clear();
                if (i == 5)
                {
                    // le relevé ne donne que le plafond : on descend jusqu'au sol
                    Bounds b = Batiment;
                    b.Encapsulate(b.center + Vector3.down * 3.4f);
                    b.Expand(1f);
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (r.enabled && !r.bounds.Intersects(b)) { r.enabled = false; caches.Add(r); }
                }
                nom = (new[] { "tel quel", "sans herbe", "sans ombres du soleil", "sans arbres", "sans herbe ni arbres", "bâtiment seul (" + caches.Count + " objets cachés)" })[Mathf.Min(i, 5)];
                images = 16;
            }
            for (int f = 0; f < images; f++)
            {
                if (heure >= 0f && cy != null) cy.time = heure;
                yield return null;
            }
            log("mesure " + Quoi + " " + i + " : " + nom + " | " + RenderStats.Log());
        }

        /// -mesure ville : coupe un élément à la fois au même endroit, moyenne du temps par image sur 2,5 s après 2 s de calme.
        static IEnumerator Ville(float heure, Action<string> log)
        {
            string[] noms = { "tel quel", "sans la rue", "sans ombre de lune ni soleil", "sans reflets ni rebond", "sans brume", "sans arbres", "sans lampes", "sans objets au-delà de 60 m", "sans petits objets au-delà de 20 m", "sans terrain", "image calculée à 50 %", "textures 1,2 Go", "tel quel (contrôle)" };
            var cam = Camera.main; Terrain ter = Terrain.activeTerrain; float arbres = ter.treeDistance; var o = GraphicsOptions.I;
            var v = new GameObject("Mesure ville").AddComponent<Volume>(); v.isGlobal = true; v.priority = 3000f; var p = v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var g = p.Add<GlobalIllumination>(); g.enable.Override(false); var sr = p.Add<ScreenSpaceReflection>(); sr.enabled.Override(false); sr.enabledTransparent.Override(false); var fo = p.Add<Fog>(); fo.enabled.Override(false);
            float budget = QualitySettings.streamingMipmapsMemoryBudget;
            for (int i = 0; i < noms.Length; i++)
            {
                g.active = sr.active = i == 3; fo.active = i == 4;
                ter.treeDistance = i == 5 ? 0f : arbres; ter.drawHeightmap = i != 9;
                var eteints = new List<Behaviour>(); var caches2 = new List<Renderer>(); var ombres = new List<Light>();
                GameObject rue = RuePluie.I != null ? RuePluie.I.gameObject : null; if (rue != null) rue.SetActive(i != 1);
                foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (i == 6 && l.type != LightType.Directional && l.enabled) { l.enabled = false; eteints.Add(l); }
                    if (i == 2 && l.type == LightType.Directional) { var hd = l.GetComponent<HDAdditionalLightData>(); if (hd != null) { hd.shadowDimmer = 0f; ombres.Add(l); } }
                }
                if (i == 7 || i == 8)
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        float d = (r.bounds.center - cam.transform.position).magnitude, t = r.bounds.size.magnitude;
                        if (r.enabled && (i == 7 ? d - t * 0.5f > 60f : d > 20f && t < 2.5f)) { r.enabled = false; caches2.Add(r); }
                    }
                int echelle = o.scale; if (i == 10) { o.scale = 3; o.Apply(); }
                if (i == 11) { QualitySettings.streamingMipmapsMemoryBudget = 1200f; }
                float t0 = Time.realtimeSinceStartup, attente = i == 11 || i == 0 ? 8f : 2f;
                while (Time.realtimeSinceStartup - t0 < attente) { if (heure >= 0f) DayNightCycle.Instance.time = heure; yield return null; }
                int n = 0; t0 = Time.realtimeSinceStartup; float pire = 0f;
                while (Time.realtimeSinceStartup - t0 < 2.5f) { if (heure >= 0f) DayNightCycle.Instance.time = heure; n++; pire = Mathf.Max(pire, Time.unscaledDeltaTime); yield return null; }
                log("ville " + i + " " + noms[i] + " : " + (2500f / n).ToString("F1") + " ms, pire " + (pire * 1000f).ToString("F0") + ", cachés " + caches2.Count + ", lampes " + eteints.Count + " | herbe " + ter.detailObjectDistance.ToString("F0") + " | textures " + (Texture.currentTextureMemory >> 20) + " Mo voulues " + (Texture.desiredTextureMemory >> 20) + " non graduées " + (Texture.nonStreamingTextureMemory >> 20) + " | " + RenderStats.Log());
                foreach (var b in eteints) if (b != null) b.enabled = true;
                foreach (var r in caches2) if (r != null) r.enabled = true;
                foreach (var l in ombres) if (l != null) l.GetComponent<HDAdditionalLightData>().shadowDimmer = 1f;
                if (i == 10) { o.scale = echelle; o.Apply(); }
                if (i == 11) QualitySettings.streamingMipmapsMemoryBudget = budget;
            }
            if (RuePluie.I != null) RuePluie.I.gameObject.SetActive(true);
            log("VILLE_FINIE"); Application.Quit();
        }

        static void Herbe(bool decoupe, Action<string> log)
        {
            foreach (var t in Terrain.activeTerrains)
            {
                foreach (var d in t.terrainData.detailPrototypes)
                {
                    if (d.prototype == null) continue;
                    var mr = d.prototype.GetComponentInChildren<MeshRenderer>();
                    var m = mr != null ? mr.sharedMaterial : null;
                    if (m == null) continue;
                    string plante = d.prototype.name;
                    int u = plante.IndexOf("__", StringComparison.Ordinal);
                    if (u > 0) plante = plante.Substring(0, u);
                    string f = Path.Combine(Dossier ?? "", plante + ".png");
                    if (!File.Exists(f)) continue;
                    if (!plantes.TryGetValue(m, out var p))
                    {
                        p = (new Material(m), Decoupee(m.GetTexture("_BaseColorMap"), f));
                        plantes[m] = p;
                        log("herbe : " + d.prototype.name + " découpe déjà active=" + m.IsKeywordEnabled("_ALPHATEST_ON") + " texture " + m.GetTexture("_BaseColorMap").name);
                    }
                    if (decoupe)
                    {
                        m.SetTexture("_BaseColorMap", p.decoupe);
                        Mats.Cutout(m, 0.5f);
                    }
                    else
                    {
                        m.CopyPropertiesFromMaterial(p.origine);
                        m.shaderKeywords = p.origine.shaderKeywords;
                        m.renderQueue = p.origine.renderQueue;
                    }
                }
                t.terrainData.RefreshPrototypes();
            }
        }

        static Texture2D Decoupee(Texture diff, string fichier)
        {
            var a = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            ImageConversion.LoadImage(a, File.ReadAllBytes(fichier));
            Color32[] pa = a.GetPixels32();
            int w = diff.width, h = diff.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(diff, rt);
            var avant = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = "découpe", anisoLevel = 8, wrapMode = TextureWrapMode.Repeat };
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] p = t.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    p[y * w + x].a = pa[y * a.height / h * a.width + x * a.width / w].r;
            t.SetPixels32(p);
            t.Apply(true);
            // au loin, la même surface d'herbe reste couverte (sinon les brins s'effilochent puis disparaissent)
            float cible = Couvert(t.GetPixels32(0), 1f);
            for (int m = 1; m < t.mipmapCount; m++)
            {
                p = t.GetPixels32(m);
                float lo = 0.5f, hi = 8f;
                for (int k = 0; k < 12; k++) { float mi = (lo + hi) * 0.5f; if (Couvert(p, mi) < cible) lo = mi; else hi = mi; }
                for (int k = 0; k < p.Length; k++) p[k].a = (byte)Mathf.Min(255f, p[k].a * (lo + hi) * 0.5f);
                t.SetPixels32(p, m);
            }
            t.Apply(false);
            UnityEngine.Object.Destroy(a);
            return t;
        }

        static float Couvert(Color32[] p, float k)
        {
            int n = 0;
            foreach (var c in p) if (c.a * k >= 127f) n++;
            return (float)n / p.Length;
        }
    }
}
