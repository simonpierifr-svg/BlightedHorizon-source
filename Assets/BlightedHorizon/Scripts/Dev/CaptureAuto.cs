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
    [DefaultExecutionOrder(32000)]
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
                else if (a[i] == "-etapes-arc") etapesArc = true;
                else if (a[i] == "-planche-mains" && more) mains = a[i + 1];
                else if (a[i] == "-essais-mains" && more) essais = File.ReadAllLines(a[i + 1]);
                else if (a[i] == "-planche-mouvements" && more) { gestes = a[i + 1]; mains = "aucun"; }
                else if (a[i] == "-essais-visee") essaisVisee = true;
                else if (a[i] == "-vues-mains") vuesMains = true;
                else if (a[i] == "-regler-doigts") reglerDoigts = true;
                else if (a[i] == "-essai-manette") essaiManette = true;
                else if (a[i] == "-essai-menu") essaiMenu = true;
                else if (a[i] == "-essai-mort") essaiMort = true;
                else if (a[i] == "-essai-combat") essaiCombat = true;
                else if (a[i] == "-essai-nage") essaiNage = true;
                else if (a[i] == "-essai-loup") essaiLoup = true;
                else if (a[i] == "-essai-sac") essaiSac = true;
                else if (a[i] == "-essai-quai" || a[i] == "-essai-corps" || a[i] == "-essai-decor" || a[i] == "-essai-horde" || a[i] == "-essai-fabrique" || a[i] == "-essai-sac-mort" || a[i] == "-essai-sauvegarde-ecrire" || a[i] == "-essai-sauvegarde-relire") essaiJeu = a[i].Substring(7);
                else if (a[i] == "-essai-gens") essaiGens = true;
                else if (a[i] == "-cinema" && more) cinema = a[i + 1];
                else if (a[i] == "-infecte") infecte = true;
                else if (a[i] == "-photo" && more) photo = (int)F(a[i + 1]);
                else if (a[i] == "-pos" && more) { var q = a[i + 1].Split(','); tp = new Vector2(F(q[0]), F(q[1])); hasTp = true; }
                else if (a[i] == "-interieur" && more) { var q = a[i + 1].Split(':'); interieur = (int)F(q[0]); if (q.Length > 1) intCoin = (int)F(q[1]); }
                else if (a[i] == "-sans-hud") sansHud = true;
                else if (a[i] == "-planche-icones") planche = true;
                else if (a[i] == "-diag-rendu") diagRendu = true;
                else if (a[i] == "-diag-allege") diagAllege = true;
                else if (a[i] == "-ab-rendu") abRendu = true;
                else if (a[i] == "-diag-flamme") diagFlamme = true;
                else if (a[i] == "-feu") feu = true;
                else if (a[i] == "-ab-nuit") abNuit = true;
                else if (a[i] == "-diag-nuit") diagNuit = true;
                else if (a[i] == "-mesure" && more) { var q = a[i + 1].Split(':'); MesuresAudit.Quoi = q[0]; if (q.Length > 1) MesuresAudit.Dossier = q[1]; }
                else if (a[i] == "-heures" && more) heures = Array.ConvertAll(a[i + 1].Split(','), F);
                else if (a[i] == "-qualite" && more) { var q = a[i + 1].Split(':'); forceQ = (int)F(q[0]); if (q.Length > 1) forceD = (int)F(q[1]); }
                else if (a[i] == "-tour" && more) tour = a[i + 1];
                else if (a[i] == "-meteo" && more) { if (Enum.TryParse(a[i + 1], true, out WeatherKind mk)) meteo = (int)mk; else Debug.LogError("-meteo inconnue : " + a[i + 1]); }
                else if (a[i] == "-meubles" && more) meubles = a[i + 1];
                else if (a[i] == "-lieu" && more) { var q = a[i + 1].Split(':'); lieu = q[0]; if (q.Length > 1) lieuDist = F(q[1]); if (q.Length > 2) camHaut = F(q[2]); }
            }
            if (string.IsNullOrEmpty(d)) return;
            if (diagRendu) TreeImpostor.Dump = d;
            RenderStats.Start();
            Cinematique.Muette = true;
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
        static bool sansHud, planche, etapesArc, essaiMenu, essaiMort, essaiCombat, essaiNage, essaiSac, essaiGens, essaiLoup;
        static string mains, cinema, essaiJeu;
        static int photo;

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
        // planche de contrôle des prises en main : une vignette par objet, plus une en visée pour les armes.
        // Le décor lointain est coupé (plan de coupe à 3 m) pour que chaque image se calcule vite.
        static string[] essais;
        static bool essaisVisee;
        static bool reglerDoigts;
        static int arret;
        static bool essaiManette, infecte;

        // « fa=0,1,0 fr=0.02 » → réglages d'un essai
        static System.Collections.Generic.Dictionary<string, float[]> LireEssai(string ligne)
        {
            var r = new System.Collections.Generic.Dictionary<string, float[]>();
            foreach (string m in ligne.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int e = m.IndexOf('=');
                if (e > 0) r[m.Substring(0, e)] = Array.ConvertAll(m.Substring(e + 1).Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
            }
            return r;
        }

        // -vues-mains : à côté de la vue du joueur, la même prise vue de gauche, de dessous-devant et de droite
        static bool vuesMains;
        static readonly Vector3[] Vues = { new Vector3(-0.42f, 0.02f, -0.06f), new Vector3(-0.24f, -0.26f, 0.3f), new Vector3(0.42f, 0.04f, -0.08f) };
        readonly Camera[] camMains = new Camera[3];

        void PlacerVues(ViewModel vm, int w, int h)
        {
            var main = Camera.main;
            if (vm == null || main == null) return;
            Vector3 but = (vm.HeldPoint(true) + vm.HeldPoint(false)) * 0.5f;
            for (int v = 0; v < 3; v++)
            {
                if (camMains[v] == null)
                {
                    var c = new GameObject("Vue des mains " + v).AddComponent<Camera>();
                    c.gameObject.AddComponent<HDAdditionalCameraData>();
                    c.nearClipPlane = 0.02f; c.farClipPlane = 3f; c.fieldOfView = 48f; c.cullingMask = main.cullingMask;
                    c.targetTexture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    camMains[v] = c;
                }
                Vector3 p = but + main.transform.TransformVector(Vues[v]);
                camMains[v].transform.SetPositionAndRotation(p, Quaternion.LookRotation(but - p, main.transform.up));
            }
        }

        static string tour, meubles; static bool diagAllege;
        static int meteo = -1;
        bool tenirHeure;

        // attente d'une image nette : l'œil est déjà habitué, il reste à laisser converger lumière indirecte, brume et réflexions
        IEnumerator Poser(bool premiere)
        {
            for (int f = 0; f < 3; f++) yield return null;      // la caméra est en place, la rue sait si elle est concernée
            RuePluie rue = RuePluie.I;
            for (int f = 0; f < 200 && rue != null && !rue.Prete; f++) yield return null;
            if (rue != null) rue.Mouiller();
            if (PluieIle.I != null) PluieIle.I.Mouiller();
            yield return null;
            if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.OeilNeuf(premiere ? 24 : 14);
            string e = Environment.GetEnvironmentVariable("BH_RUE_ATTENTE");
            int n = !string.IsNullOrEmpty(e) ? (int)F(e) : time < 0f && !(rue != null && rue.Active) ? 5 : premiere ? 36 : 22;
            for (int f = 0; f < n; f++) yield return null;
        }

        static bool DejaPrise(string f) { var i = new FileInfo(f); return i.Exists && i.Length > 10000; }

        // -tour "garde@0,60,-110>0,0,0;…" : une image par point de vue, dans le repère du plan de chaque lieu (x, hauteur, z)
        IEnumerator Tour()
        {
            WorldGenerator w = GameManager.I.world; PlayerController pl = GameManager.I.LocalPlayer; int n = 0;
            Vector3 V(string t) { string[] c = t.Split(','); return new Vector3(F(c[0]), F(c[1]), F(c[2])); }
            if (meubles != null)
            {
                // -meubles lieu@x,y,z : tous les meubles à poser, alignés tous les 2,6 m et face à -z, sur deux rangs
                string[] m = meubles.Split('@'); Vector3 o = V(m[1]); string[] ks = "lit,fourneau,etabli,etabli_2,etabli_3,table_recherche,etabli_reparation,armoire_outils,coffre,grand_coffre,cache,porte_bois,porte_metal,recycleur,comptoir,caisse_verrouillee,largage,lanterne,collecteur_eau,barricade_piques,sac_couchage,piege,sacs_sable,sac,roue,table_cartes".Split(',');
                float yaw = Quaternion.LookRotation(w.DuPlan(m[0], o) - w.DuPlan(m[0], o + Vector3.forward)).eulerAngles.y;
                for (int i = 0; i < ks.Length; i++)
                {
                    Vector3 p = w.DuPlan(m[0], o + new Vector3((i % 13 - 6) * 2.6f, 0f, i / 13 * 7f)); p.y = w.HeightAt(p.x, p.z);
                    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                    var d = NetBoot.I.SpawnDeployable(ks[i], p, yaw, "", pl.OwnerClientId); Log("meuble " + ks[i] + " " + (d != null) + " " + p.ToString("F1"));
                }
                for (int f = 0; f < 30; f++) yield return null;
            }
            if (time >= 0f && pl.Stats != null) pl.Stats.invincible = true;    // de nuit, les infectés tueraient le joueur pendant la pose
            bool premiere = true;
            foreach (string vue in tour.Split(';'))
            {
                string[] q = vue.Split('@', '>'); if (q.Length < 3) continue;
                string f0 = System.IO.Path.Combine(dir, "capture_0" + n.ToString("00") + "_" + q[0] + ".png"); if (DejaPrise(f0)) { n++; continue; } File.Delete(f0);
                camPos = w.DuPlan(q[0], V(q[1])); camRot = Quaternion.LookRotation(w.DuPlan(q[0], V(q[2])) - camPos); camLibre = false;
                // « corps@n,recul,hauteur>0,0,0 » : devant le n-ième mort
                // -essais-mains pendant une visite : une prise différente à chaque arrêt
                if (essais != null) ViewModel.Essai = LireEssai(essais[arret++ % essais.Length]);
                if (q[0] == "corps") { Vector3 c0 = V(q[1]); Transform mort = Cadavres.Numero((int)c0.x); if (mort == null) continue; camPos = mort.position + mort.forward * c0.y + Vector3.up * c0.z; camRot = Quaternion.LookRotation(mort.position + Vector3.up * 0.1f - camPos); }
                Vector3 s = new Vector3(camPos.x, Mathf.Max(w.HeightAt(camPos.x, camPos.z), 1.4f) + 0.3f, camPos.z);
                if (sansHud) foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
                pl.Teleport(s); camLibre = true; pl.SetLook(camRot.eulerAngles.y, 0f);
                if (infecte)
                {
                    // -infecte pendant une visite : les six modèles côte à côte à 3 m, face à la caméra
                    foreach (var vieux in FindObjectsByType<Infected>(FindObjectsSortMode.None)) if (vieux.NetworkObject.IsSpawned) vieux.NetworkObject.Despawn();
                    Quaternion q0 = Quaternion.Euler(0f, camRot.eulerAngles.y, 0f);
                    for (int m = 0; m < 6; m++)
                    {
                        Vector3 pi = camPos + q0 * new Vector3((m - 2.5f) * 0.95f, 0f, m % 2 == 0 ? 3.2f : 2.7f);
                        pi.y = Physics.Raycast(new Vector3(pi.x, camPos.y + 0.5f, pi.z), Vector3.down, out RaycastHit hi, 6f, ~0, QueryTriggerInteraction.Ignore) ? hi.point.y : w.HeightAt(pi.x, pi.z);
                        Infected.ModeleImpose = m; var inf = NetBoot.I.SpawnInfected(false, pi); Infected.ModeleImpose = -1;
                        if (inf == null) continue;
                        yield return null; yield return null; inf.enabled = false;
                        var ag = inf.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
                        inf.transform.SetPositionAndRotation(pi, q0 * Quaternion.Euler(0f, 180f, 0f));
                    }
                }
                yield return Poser(premiere); premiere = false;
                if (sansHud) foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
                RuePluie rue = RuePluie.I; DayNightCycle cy = DayNightCycle.Instance;
                ScreenCapture.CaptureScreenshot(f0); Log("vue " + n++ + " " + vue + " caméra " + camPos.ToString("F1") + (cy != null ? " heure " + cy.time.ToString("F1") + " nuit " + cy.Night01.ToString("F2") : "") + (Weather.I != null ? " météo " + Weather.I.Current + " pluie " + Weather.I.Rain.ToString("F2") : "")
                    + (rue == null ? " rue absente" : " rue " + (rue.Active ? "active" : "endormie") + " force " + rue.Contexte.Force.ToString("F2") + " mouillé " + rue.Contexte.Mouille.ToString("F2") + (rue.Contexte.Abri ? " abri" : "")) + (LampesIle.I != null ? " lampes" + LampesIle.I.Etat() : ""));
                for (int f = 0; f < 3 || f < 60 && !DejaPrise(f0); f++) yield return null;
                if (diagRendu) { DiagRendu(Camera.main); DiagLod(Camera.main); }
                if (diagAllege)
                {
                    // même partie, même place : modèles pleins, puis allégés avec un seuil de plus en plus franc ; triangles sur 12 images (les ombres ne sont pas refaites à chaque image)
                    var rs = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); float seuil = QualitySettings.meshLodThreshold; string texte = "";
                    foreach (float e in new[] { 0f, 1f, 2f, 4f, 0f })
                    {
                        foreach (var r in rs) if (r != null) r.forceMeshLod = (short)(e == 0f ? 0 : -1);
                        QualitySettings.meshLodThreshold = Mathf.Max(1f, e);
                        for (int k = 0; k < 4; k++) yield return null;
                        long max = 0, somme = 0; for (int k = 0; k < 12; k++) { yield return null; long t = RenderStats.Triangles; max = System.Math.Max(max, t); somme += t; }
                        texte += (e == 0f ? " | plein" : " | seuil " + e) + " moyen=" + somme / 12 + " max=" + max;
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "allege_" + q[0] + "_" + (int)e + ".png")); yield return null;
                    }
                    QualitySettings.meshLodThreshold = seuil; Log("allège " + q[0] + " (seuil d'origine " + seuil + ")" + texte);
                }
                if (MesuresAudit.Quoi != "tour") continue;
                // -mesure tour : temps par image à chaque vue, sans synchro verticale, sur 3 s après 1,5 s de calme
                QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; yield return new WaitForSecondsRealtime(1.5f);
                float t0 = Time.realtimeSinceStartup, av = t0, pire = 0f; int im = 0;
                while (av - t0 < 3f) { yield return null; float t1 = Time.realtimeSinceStartup; pire = Mathf.Max(pire, t1 - av); av = t1; im++; }
                Log("fluidité " + q[0] + " : " + (im / (av - t0)).ToString("F0") + " images/s, pire image " + (pire * 1000f).ToString("F0") + " ms, " + Screen.width + "x" + Screen.height + " | " + RenderStats.Log());
            }
            Application.Quit();
        }

        // -cinema a,b : joue les scènes et prend une image au milieu de chaque plan
        IEnumerator Cinema()
        {
            Cinematique.Muette = false; Cinematique.Presse = true;
            Cinematique.AuPlan = n => { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "cine_" + n + ".png")); Log("plan " + n); };
            foreach (string id in (cinema == "tout" ? "ouverture,nuit,hopital,radio,cargo,helix,antenne" : cinema).Split(','))
            {
                bool ok = Cinematique.Jouer(id);
                Log("scène " + id + (ok ? "" : " REFUSÉE"));
                while (Cinematique.Active) yield return null;
                yield return new WaitForSecondsRealtime(2f);
            }
            Cinematique.Muette = true;
        }

        static string gestes;

        IEnumerator PlancheMains()
        {
            var ids = new System.Collections.Generic.List<string>();
            foreach (var d in Items.All)
                if (d != null && d.kind != ItemKind.Deployable && d.kind != ItemKind.Wear)
                {
                    bool gun = d.kind == ItemKind.Gun;
                    if (mains != "tout" && Array.IndexOf(mains.Split(','), d.id) < 0 && !(gun && Array.IndexOf(mains.Split(','), "armes") >= 0)) continue;
                    ids.Add(d.id);
                    if (essais != null)
                    {
                        // -essais-mains : le même objet avec chaque jeu de réglages du fichier, sans les étapes de rechargement
                        for (int v = 0; v < essais.Length; v++) if (essais[v].Trim().Length > 0) { ids.Add(d.id + "@" + v); if (gun && essaisVisee) ids.Add(d.id + "@" + v + "+"); }
                        continue;
                    }
                    // -diag-flamme : le même objet avec un seul réglage changé à la fois
                    if (diagFlamme) for (int v = 1; v <= 6; v++) ids.Add(d.id + "!" + v);
                    if (gun)
                    {
                        // + en visée, ~ rechargement figé à cette fraction
                        ids.Add(d.id + "+");
                        string steps = d.id == "arbalete" ? "0.33 0.55 0.8" : (d.id == "arc" ? "0.3 0.62 0.85" : "0.12 0.2 0.3 0.6");
                        foreach (string at in steps.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) ids.Add(d.id + "~" + at);
                    }
                }
            if (gestes != null)
            {
                // -planche-mouvements objet:mouvement,… : 8 images réparties sur chaque mouvement animé
                ids.Clear();
                foreach (string g in gestes.Split(','))
                {
                    string[] gm = g.Split(':'); ids.Add(gm[0] + "%" + gm[1] + "%" + gm[2].Split(' ')[0]);
                    foreach (string at in gm[2].Split(' ')) if (at != gm[2].Split(' ')[0]) ids.Add(gm[0] + "%%" + gm[1] + "%" + at);
                }
            }
            var pl = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (pl == null) yield break;
            var inv = pl.Inventory;
            var pt = pl.GetComponent<PlayerTools>();
            foreach (var t in Terrain.activeTerrains) { t.detailObjectDistance = 0f; t.treeDistance = 0f; }
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional) l.enabled = false;
            pl.SetLook(300f, -8f);
            int W = vuesMains ? 640 : 480, H = vuesMains ? 360 : 270, C = 4, R = vuesMains ? 4 : 5;
            Texture2D sheet = null;
            var idx = new System.Text.StringBuilder();
            int page = 0;
            HandPoses regles = ScriptableObject.CreateInstance<HandPoses>();
            inv.selected = 0;
            for (int k = 0; k < ids.Count; k++)
            {
                string[] cut = ids[k].Split('~');
                string id = cut[0].TrimEnd('+');
                bool aim = ids[k].EndsWith("+");
                bool suite = id.Contains("%%");
                ViewModel.TestGeste = null;
                if (id.Contains("%"))
                {
                    string[] gm = id.Split(new[] { '%' }, StringSplitOptions.RemoveEmptyEntries); id = gm[0]; ViewModel.TestGeste = gm[1]; ViewModel.TestInstant = float.Parse(gm[2], System.Globalization.CultureInfo.InvariantCulture);
                    if (gm[1].StartsWith("rech_")) ViewModel.TestReload = ViewModel.TestInstant;
                }
                int variant = 0;
                if (id.Contains("!")) { variant = int.Parse(id.Substring(id.IndexOf('!') + 1)); id = id.Substring(0, id.IndexOf('!')); }
                bool essai = id.Contains("@");
                ViewModel.Essai = null;
                if (essai) { ViewModel.Essai = LireEssai(essais[int.Parse(id.Substring(id.IndexOf('@') + 1))]); id = id.Substring(0, id.IndexOf('@')); }
                bool same = suite || aim || cut.Length > 1 || variant > 0 || essai;
                if (diagFlamme) VarianteFlamme(variant);
                ViewModel.TestReload = cut.Length > 1 ? float.Parse(cut[1], System.Globalization.CultureInfo.InvariantCulture) : (ViewModel.TestGeste != null && ViewModel.TestGeste.StartsWith("rech_") ? ViewModel.TestInstant : -1f);
                ItemDef d = Items.Get(id);
                if (!same)
                {
                    inv.inv.slots[24] = new ItemStack { id = id, amount = 1, condition = Mathf.Max(1f, d.maxCondition) };
                    if (d.kind == ItemKind.Gun && pt != null) pt.TestLoad(id, d.ammo);
                }
                PlayerTools.ForceAim = aim;
                for (int f = 0; f < (same ? 6 : 7) + (diagFlamme ? 6 : 0); f++) { if (vuesMains) PlacerVues(FindFirstObjectByType<ViewModel>(), W, H); if (Camera.main != null) Camera.main.farClipPlane = variant == 5 ? 3000f : 3f; yield return null; }
                if (reglerDoigts && !same)
                {
                    // doigts refermés sur le vrai maillage, puis quelques images avec cette prise
                    var vmr = FindFirstObjectByType<ViewModel>();
                    if (vmr != null)
                    {
                        vmr.ForgetFingers(); yield return null; yield return new WaitForEndOfFrame();
                        float t0 = Time.realtimeSinceStartup;
                        var pose = vmr.FitFingers(id);
                        if (pose != null) { regles.entries.Add(pose); File.WriteAllText(Path.Combine(dir, "doigts.json"), JsonUtility.ToJson(regles, true)); }
                        Log("doigts " + id + (pose == null ? " : sans réglage" : " paume=" + pose.right.palm.ToString("F3") + "/" + pose.left.palm.ToString("F3") + " pouce=" + pose.right.thumb.ToString("F2") + "/" + pose.left.thumb.ToString("F2")) + " en " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("F0") + " ms");
                        for (int f = 0; f < 4; f++) { if (vuesMains) PlacerVues(vmr, W, H); yield return null; }
                    }
                }
                yield return new WaitForEndOfFrame();
                var full = ScreenCapture.CaptureScreenshotAsTexture();
                var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(full, rt);
                Destroy(full);
                if (sheet == null) { sheet = new Texture2D(W * C, H * R, TextureFormat.RGB24, false); idx.AppendLine("page " + page); }
                int par = vuesMains ? R : C * R, n = k % par, col = vuesMains ? 0 : n % C, lig = vuesMains ? n : n / C;
                var prev = RenderTexture.active; RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (R - 1 - lig) * H);
                for (int v = 0; vuesMains && v < 3; v++)
                    if (camMains[v] != null) { RenderTexture.active = camMains[v].targetTexture; sheet.ReadPixels(new Rect(0, 0, W, H), (v + 1) * W, (R - 1 - lig) * H); }
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                var vm = FindFirstObjectByType<ViewModel>();
                idx.AppendLine(n + " " + ids[k] + (vm != null ? " " + vm.GripInfo : ""));
                if (vm != null && !same && d.kind == ItemKind.Gun) idx.AppendLine("   " + vm.Profile());
                Log("prise " + ids[k] + " t=" + Time.realtimeSinceStartup.ToString("0.0"));
                if (n == par - 1 || k == ids.Count - 1)
                {
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(dir, "mains_" + page + ".png"), sheet.EncodeToPNG());
                    File.WriteAllText(Path.Combine(dir, "mains.txt"), idx.ToString());
                    Destroy(sheet); sheet = null; page++;
                }
            }
            ViewModel.TestReload = -1f;
            ViewModel.TestGeste = null;
            PlayerTools.ForceAim = false;
            if (Camera.main != null) Camera.main.farClipPlane = 3000f;
        }

        // 1 sans mise à l'échelle, 2 sans mise à l'échelle ni anticrénelage, 3 sans la lumière de l'objet,
        // 4 particules sans exposition, 5 plan lointain normal, 6 sans particules
        static bool diagFlamme, feu, abNuit, diagNuit;
        Volume volNuit;

        // ce qui éclaire réellement la scène, relevé image par image
        void EtatNuit(string quoi)
        {
            var cy = DayNightCycle.Instance;
            string s = "éclairage " + quoi + " : ";
            if (cy != null) s += "t=" + cy.time.ToString("F1") + " nuit=" + cy.Night01.ToString("F2") + " brume=" + cy.weatherFog.ToString("F2") + " nuages=" + cy.weatherCloud.ToString("F2") + " sombre=" + cy.weatherDark.ToString("F2");
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Directional) s += " | " + l.name + (l.isActiveAndEnabled ? " ON " : " off ") + l.intensity.ToString("G3") + " ombres=" + l.shadows + " vers " + l.transform.forward.ToString("F2");
            var sh = RenderSettings.ambientProbe;
            s += " | ambiance=" + sh[0, 0].ToString("G3") + "," + sh[1, 0].ToString("G3") + "," + sh[2, 0].ToString("G3") + " verticale=" + sh[1, 1].ToString("G3");
            Log(s);
        }

        // même vue, de nuit : 0 et 1 tels quels, 2 ciel recalculé de force, 3 sans illumination globale, 4 sans reflets, 5 tel quel
        IEnumerator DiagNuit(int v)
        {
            var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (me != null) { var st = me.GetComponent<PlayerStats>(); if (st != null) st.invincible = true; me.SetLook(300f, 6f); }
            if (volNuit == null)
            {
                volNuit = new GameObject("Essais de nuit").AddComponent<Volume>();
                volNuit.isGlobal = true; volNuit.priority = 2000f; volNuit.weight = 0f;
                volNuit.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                volNuit.sharedProfile.Add<GlobalIllumination>().enable.Override(false);
                volNuit.sharedProfile.Add<ScreenSpaceReflection>().enabled.Override(false);
            }
            volNuit.sharedProfile.TryGet<GlobalIllumination>(out var gi); gi.active = v == 3;
            volNuit.sharedProfile.TryGet<ScreenSpaceReflection>(out var sr); sr.active = v == 4;
            volNuit.weight = (v == 3 || v == 4) ? 1f : 0f;
            for (int f = 0; f < 10; f++)
            {
                if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time;
                if (v == 2) (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
                EtatNuit("essai " + v + " image " + f);
                yield return null;
            }
        }

        // de nuit, un seul réglage changé à la fois : 0 normal, 1 vers la lune, 2 vers le ciel, 3 feu sans lumière, 4 feu sans ombres,
        // 5 lune sans ombres, 6 lune éteinte, 7 sans illumination globale, 8 sans brume, 9 sans occlusion ni ombres de contact
        void VarianteNuit(int v)
        {
            var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            var cy = DayNightCycle.Instance;
            if (me != null && cy != null)
            {
                Vector3 m = cy.MoonDirection;
                if (v == 1) me.SetLook(Mathf.Atan2(m.x, m.z) * Mathf.Rad2Deg + 14f, -24f);
                else if (v == 2) me.SetLook(140f, -40f);
                else me.SetLook(300f, 6f);
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.name == "Lueur" && l.transform.parent != null && l.transform.parent.name == "Feu de contrôle")
                {
                    l.enabled = v != 3;
                    l.shadows = v == 4 ? LightShadows.None : LightShadows.Soft;
                }
                if (l.name == "Lune")
                {
                    var hd = l.GetComponent<HDAdditionalLightData>();
                    if (hd != null) { hd.shadowDimmer = v == 5 ? 0f : 1f; hd.lightDimmer = v == 6 ? 0f : 1f; }
                }
            }
            if (volNuit == null)
            {
                volNuit = new GameObject("Essais de nuit").AddComponent<Volume>();
                volNuit.isGlobal = true; volNuit.priority = 2000f;
                volNuit.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                volNuit.sharedProfile.Add<GlobalIllumination>().enable.Override(false);
                volNuit.sharedProfile.Add<Fog>().enabled.Override(false);
                volNuit.sharedProfile.Add<ScreenSpaceAmbientOcclusion>().intensity.Override(0f);
                volNuit.sharedProfile.Add<ContactShadows>().enable.Override(false);
            }
            if (volNuit.sharedProfile.TryGet<GlobalIllumination>(out var gi)) gi.active = v == 7;
            if (volNuit.sharedProfile.TryGet<Fog>(out var fo)) fo.active = v == 8;
            if (volNuit.sharedProfile.TryGet<ScreenSpaceAmbientOcclusion>(out var ao)) ao.active = v == 9;
            if (volNuit.sharedProfile.TryGet<ContactShadows>(out var cs)) cs.active = v == 9;
            Log("nuit : variante " + v);
        }
        static float[] heures = new float[0];
        static readonly System.Collections.Generic.Dictionary<Material, Vector2> flammes = new System.Collections.Generic.Dictionary<Material, Vector2>();

        void VarianteFlamme(int v)
        {
            var hd = Camera.main != null ? Camera.main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>() : null;
            if (hd != null)
            {
                hd.allowDynamicResolution = v != 1 && v != 2;
                hd.antialiasing = v == 2 ? UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.None : UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            }
            var vm = FindFirstObjectByType<ViewModel>();
            if (vm == null) return;
            foreach (var l in vm.GetComponentsInChildren<Light>(true)) l.enabled = v != 3;
            foreach (var pr in vm.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                pr.enabled = v != 6;
                var m = pr.sharedMaterial;
                if (m == null || !m.HasProperty("_UseExposure")) continue;
                if (!flammes.TryGetValue(m, out Vector2 o)) flammes[m] = o = new Vector2(m.GetFloat("_Intensity"), m.GetFloat("_UseExposure"));
                m.SetFloat("_Intensity", v == 4 ? 1f : o.x);
                m.SetFloat("_UseExposure", v == 4 ? 0f : o.y);
            }
            Log("flamme " + v + " particules=" + vm.GetComponentsInChildren<ParticleSystemRenderer>(true).Length + " lumières=" + vm.GetComponentsInChildren<Light>(true).Length);
        }

        readonly System.Collections.Generic.List<(float, Transform, Bounds)> bats = new System.Collections.Generic.List<(float, Transform, Bounds)>();

        void PlaceInterieur(int k)
        {
            if (bats.Count == 0) return;
            var (_, bt, bb) = bats[k % bats.Count];
            float y0 = bt.position.y;
            MesuresAudit.Batiment = bb;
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
            if (tenirHeure && GameManager.I != null && GameManager.I.LocalPlayer != null && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time;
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
            // en mode -tour, la nuit s'installe dès l'entrée en partie : la lumière a toute l'attente pour se poser
            tenirHeure = tour != null && time >= 0f;
            // la sauvegarde se contrôle dès l'entrée en partie, avant que le temps ne passe
            if (essaiJeu != null && essaiJeu.StartsWith("sauvegarde"))
            {
                yield return essaiJeu == "sauvegarde-ecrire" ? EssaiManette.SauvegardeEcrire(Log, dir) : EssaiManette.SauvegardeRelire(Log, dir);
                yield return null; Application.Quit(); yield break;
            }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < wait || tour != null && (GameManager.I == null || GameManager.I.LocalPlayer == null) && Time.realtimeSinceStartup - t0 < 600f) yield return null;
            if (meteo >= 0 && Weather.I != null) { Weather.I.Imposer((WeatherKind)meteo); Log("météo imposée : " + (WeatherKind)meteo); yield return null; yield return null; }
            if (essaiMenu) { yield return EssaiManette.Menu(Log, dir); Application.Quit(); yield break; }
            if (forceQ >= 0 && GraphicsOptions.I != null)
            {
                GraphicsOptions.I.quality = Mathf.Clamp(forceQ, 0, GraphicsOptions.QualityNames.Length - 1);
                if (forceD >= 0) GraphicsOptions.I.distance = Mathf.Clamp(forceD, 0, 3);
                GraphicsOptions.I.Apply();
                Log("qualité imposée : " + GraphicsOptions.QualityNames[GraphicsOptions.I.quality] + " distance " + GraphicsOptions.I.distance);
            }
            if (tour != null) { yield return Tour(); yield break; }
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
            if (feu && Camera.main != null)
            {
                // un feu de camp allumé à 2,6 m devant le joueur
                Transform ct = Camera.main.transform;
                Vector3 fw = Vector3.ProjectOnPlane(ct.forward, Vector3.up).normalized;
                Vector3 c0 = ct.position + fw * 2.6f - Vector3.Cross(Vector3.up, fw) * 0.7f;
                if (Physics.Raycast(c0 + Vector3.up * 3f, Vector3.down, out RaycastHit sol, 20f)) c0 = sol.point;
                var pit = new GameObject("Feu de contrôle");
                pit.transform.position = c0;
                PropLibrary.Spawn("stone_fire_pit", c0, 20f, 1.3f, pit.transform, collider: false);
                var fl = Gore.Fire(pit.transform, Vector3.up * 0.25f);
                if (fl != null) fl.Play();
                var lu = new GameObject("Lueur");
                lu.transform.SetParent(pit.transform, false);
                lu.transform.localPosition = Vector3.up * 0.6f;
                Lights.Point(lu, Palette.SunDusk, 1500f, 14f, shadows: true);
                Log("feu posé en " + c0.ToString("F1"));
            }
            if (hide.Count > 0 || hasTp || diagCube)
            {
                Masquer();
                float tA = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tA < 12f) yield return null;
            }
            if (essaiManette) { yield return EssaiManette.Lancer(Log, dir); count = 0; }
            if (cinema != null) { yield return Cinema(); count = 0; }
            if (essaiGens) { yield return EssaiManette.Gens(Log, dir); count = 0; }
            if (essaiSac) { yield return EssaiManette.Sac(Log, dir); count = 0; }
            if (essaiJeu != null)
            {
                yield return essaiJeu == "quai" ? EssaiManette.Quai(Log, dir) : essaiJeu == "corps" ? EssaiManette.Corps(Log, dir) : essaiJeu == "horde" ? EssaiManette.Horde(Log, dir) : essaiJeu == "decor" ? EssaiManette.Decor(Log, dir) : essaiJeu == "fabrique" ? EssaiManette.Fabrique(Log, dir) : EssaiManette.SacDeMort(Log, dir);
                yield return null; Application.Quit(); yield break;
            }
            if (essaiLoup) { yield return EssaiManette.LoupEtBarque(Log, dir); yield return null; Application.Quit(); yield break; }
            if (essaiNage) { yield return EssaiManette.Nage(Log, dir); count = 0; }
            if (essaiGens || essaiSac || essaiNage) { yield return null; Application.Quit(); yield break; }
            if (essaiCombat) { yield return EssaiManette.Combat(Log, dir); yield break; }
            if (essaiMort) { yield return EssaiManette.Mort(Log, dir); count = 0; }
            if (infecte && GameManager.I != null && GameManager.I.LocalPlayer != null && NetBoot.I != null)
            {
                // un infecté immobile à 2 m, face au joueur
                Transform ct = GameManager.I.LocalPlayer.transform;
                Vector3 pi = ct.position + Quaternion.Euler(0f, GameManager.I.LocalPlayer.Yaw, 0f) * new Vector3(0.35f, 0f, 2f);
                var st = GameManager.I.LocalPlayer.GetComponent<PlayerStats>(); if (st != null) st.invincible = true;
                var inf = NetBoot.I.SpawnInfected(false, pi);
                for (int f = 0; f < 20; f++) yield return null;
                if (inf != null)
                {
                    inf.enabled = false;
                    var ag = inf.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
                    inf.transform.SetPositionAndRotation(new Vector3(pi.x, inf.transform.position.y, pi.z), Quaternion.Euler(0f, GameManager.I.LocalPlayer.Yaw + 180f, 0f));
                    Log("infecté posé en " + inf.transform.position.ToString("F1"));
                }
            }
            if (planche) { try { Planche(); } catch (System.Exception e) { Log("planche : " + e.Message); } }
            if (!string.IsNullOrEmpty(mains)) { yield return PlancheMains(); count = 0; }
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
                if (etapesArc && GameManager.I != null && GameManager.I.LocalPlayer != null)
                {
                    // arc : 0 à la hanche, 1 corde tendue en visée, 2 la main rapporte une flèche, 3 flèche incendiaire en visée
                    // arbalète : 0 à la hanche, 1 en visée, 2 la main tire la corde, 3 elle pose le carreau
                    var pt = GameManager.I.LocalPlayer.GetComponent<PlayerTools>();
                    var held = GameManager.I.LocalPlayer.Inventory;
                    bool cross = held != null && held.HeldId == "arbalete";
                    if (pt != null) pt.TestLoad(cross ? "arbalete" : "arc", cross ? "carreau" : (i == 3 ? "fleche_feu" : "fleche"));
                    PlayerTools.ForceAim = i == 1 || (i == 3 && !cross);
                    ViewModel.TestReload = i == 2 ? (cross ? 0.33f : 0.62f) : ((i == 3 && cross) ? 0.8f : -1f);
                    for (int f = 0; f < 30; f++) yield return null;
                    Log("étape de l'arc : " + i);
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
                if (i < heures.Length && DayNightCycle.Instance != null)
                {
                    // l'exposition s'adapte à la nouvelle lumière avant la capture
                    time = heures[i];
                    DayNightCycle.Instance.time = time;
                    float tH = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tH < 15f) { DayNightCycle.Instance.time = time; yield return null; }
                }
                if (diagNuit) yield return DiagNuit(i);
                if (MesuresAudit.Quoi != null) { yield return MesuresAudit.Variante(i, time, Log); EtatNuit("mesure " + i); }
                if (abNuit)
                {
                    VarianteNuit(i);
                    for (int f = 0; f < 24; f++) { if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time; yield return null; }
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
                if (interieur >= 0 && i + 1 < count && MesuresAudit.Quoi == null) PlaceInterieur(interieur + i + 1);
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < dt) yield return null;
            }
            if (photo > 0)
            {
                var pm = FindFirstObjectByType<PhotoMode>();
                if (pm != null) yield return pm.Shoot(photo, false, Path.Combine(dir, "photo.png"));
                Log("photo : " + (PhotoMode.LastPath ?? "échec") + " t=" + Time.realtimeSinceStartup.ToString("0.0"));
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
