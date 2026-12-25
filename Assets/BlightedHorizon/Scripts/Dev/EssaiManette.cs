using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// -essai-manette : branche une manette PlayStation virtuelle, appuie sur chaque commande et vérifie ce que le jeu en fait.
    /// Le résultat est écrit ligne par ligne dans manette.txt.
    /// </summary>
    public static class EssaiManette
    {
        static Gamepad pad;
        static readonly List<string> lignes = new List<string>();
        static Action<string> log;

        static void Envoyer(params (InputControl c, object v)[] etats)
        {
            using (StateEvent.From(pad, out InputEventPtr e))
            {
                foreach (var (c, v) in etats)
                {
                    if (c is StickControl s) s.WriteValueIntoEvent((Vector2)v, e);
                    else if (c is DpadControl d) d.WriteValueIntoEvent((Vector2)v, e);
                    else ((ButtonControl)c).WriteValueIntoEvent((float)v, e);
                }
                InputSystem.QueueEvent(e);
            }
        }

        static IEnumerator Attendre(float s)
        {
            float t = Time.realtimeSinceStartup;
            int n = 0;
            while (Time.realtimeSinceStartup - t < s || n < 3)
            {
                n++;
                if (leger && Camera.main != null) Camera.main.farClipPlane = 3f;
                yield return null;
            }
        }

        // rendu logiciel (serveur) : à une image toutes les deux secondes, un appui court devient un appui long ;
        // le décor lointain est coupé pour retrouver une cadence où les durées ont un sens
        static bool leger;
        static void Alleger()
        {
            foreach (var t in Terrain.activeTerrains) { t.detailObjectDistance = 0f; t.treeDistance = 0f; }
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional) l.enabled = false; else l.shadows = LightShadows.None;
            OnDemandRendering.renderFrameInterval = 60;
            leger = true;
        }

        static IEnumerator Appui(ButtonControl b, float duree = 0.1f)
        {
            if (leger)
            {
                // un appui court ne doit pas tomber sur l'image calculée, qui dure à elle seule plus longtemps qu'un appui long
                while (!OnDemandRendering.willCurrentFrameRender) yield return null;
                yield return null;
            }
            Envoyer((b, 1f));
            yield return Attendre(duree);
            Envoyer((b, 0f));
            yield return Attendre(0.25f);
        }

        static void Note(string quoi, bool ok, string detail = "")
        {
            string l = (ok ? "OK     " : "ÉCHEC  ") + quoi + (detail == "" ? "" : "  (" + detail + ")");
            lignes.Add(l); log("manette : " + l);
        }

        // amène le curseur sur un élément du menu avec le stick gauche, comme le ferait un joueur
        static IEnumerator Vers(string nom)
        {
            float t = Time.realtimeSinceStartup;
            atteint = false;
            while (Time.realtimeSinceStartup - t < 60f)
            {
                RectTransform cible = null;
                foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)) if (g.name == nom && g.isActiveAndEnabled) cible = g.rectTransform;
                if (cible != null && InputSystem.GetDevice("VirtualMouse") is Mouse m)
                {
                    Vector2 d = RectTransformUtility.WorldToScreenPoint(null, cible.TransformPoint(cible.rect.center)) - m.position.ReadValue();
                    if (d.magnitude < 14f) { atteint = true; break; }
                    // course du stick dosée selon la durée d'une image, pour ne pas dépasser la cible quand le jeu tourne lentement
                    float part = 0.7f * d.magnitude / (1300f * Mathf.Max(Time.unscaledDeltaTime, 0.005f));
                    Envoyer((pad.leftStick, d.normalized * Mathf.Clamp(0.125f + 0.8f * part, 0.15f, 1f)));
                }
                yield return null;
            }
            Envoyer((pad.leftStick, Vector2.zero));
            yield return Attendre(0.3f);
            if (!atteint) Etat(nom);
        }
        static bool atteint;

        static void Etat(string nom)
        {
            var o = GameObject.Find(nom);
            string s = nom + (o != null ? " présent" : " ABSENT") + ", écran " + Screen.width + "x" + Screen.height + ", UsingPad=" + GameInput.UsingPad + ", manette=" + (Gamepad.current != null ? Gamepad.current.name : "aucune") + ", souris=" + (Mouse.current != null ? Mouse.current.name + " " + Mouse.current.position.ReadValue() + " delta " + Mouse.current.delta.ReadValue() : "aucune");
            foreach (var d in InputSystem.devices) if (d is Mouse q) s += " | " + q.name + " " + q.position.ReadValue() + (q.enabled ? "" : " inactif");
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && Mouse.current != null)
            {
                var sous = new List<UnityEngine.EventSystems.RaycastResult>();
                es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = Mouse.current.position.ReadValue() }, sous);
                s += ", sous le curseur : " + (sous.Count > 0 ? sous[0].gameObject.name : "rien") + ", module " + (es.currentInputModule != null ? es.currentInputModule.GetType().Name : "aucun") + ", focus " + es.isFocused;
            }
            log("manette : état " + s + ", image " + Time.unscaledDeltaTime.ToString("F2") + " s, stick " + pad.leftStick.ReadValue());
        }

        /// <summary>-essai-menu : depuis le menu principal, lance une partie uniquement à la manette.</summary>
        public static IEnumerator Menu(Action<string> journal, string dir)
        {
            log = journal;
            foreach (var g in Gamepad.all) Note("manette réelle vue par le jeu : " + g.displayName + " [" + g.GetType().Name + "]", true);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe")) { Alleger(); OnDemandRendering.renderFrameInterval = 1; } // serveur : le décor du menu prend 18 s par image
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            yield return Attendre(0.3f);
            yield return Appui(pad.dpad.down);
            yield return Attendre(0.4f);
            Etat("Entrée JOUER");
            Note("menu : le curseur de la manette apparaît", GameInput.UsingPad && InputSystem.GetDevice("VirtualMouse") != null);
            yield return Vers("Entrée JOUER");
            Note("menu : stick gauche jusqu'à JOUER", atteint);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_menu.png"));
            yield return Attendre(0.5f);
            yield return Appui(pad.buttonSouth);
            yield return Attendre(0.6f);
            yield return Vers("Lancer");
            Note("menu : stick gauche jusqu'à LANCER LA PARTIE", atteint);
            Etat("Lancer");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_lancer.png"));
            yield return Attendre(0.3f);
            yield return Appui(pad.buttonSouth);
            float t = Time.realtimeSinceStartup;
            bool pret = false;
            while (!pret && Time.realtimeSinceStartup - t < 240f)
            {
                pret = GameManager.I != null && GameManager.I.Ready && GameManager.I.LocalPlayer != null;
                yield return null;
            }
            if (!pret) { Etat("Lancer"); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_apres.png")); yield return Attendre(1f); }
            Note("menu : partie lancée à la manette", pret, (Time.realtimeSinceStartup - t).ToString("F0") + " s");
            if (pret)
            {
                yield return Attendre(6f);
                var pc = GameManager.I.LocalPlayer;
                Vector3 p = pc.transform.position;
                Envoyer((pad.leftStick, new Vector2(0f, 1f)));
                yield return Attendre(1.5f);
                Envoyer((pad.leftStick, Vector2.zero));
                Note("en jeu : stick gauche pour avancer", Vector3.Distance(p, pc.transform.position) > 0.7f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_debut.png"));
                yield return Attendre(1f);
            }
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
            InputSystem.RemoveDevice(pad);
        }

        /// <summary>-essai-mort : mourir puis réapparaître uniquement à la manette, sans lit puis avec un sac de couchage.</summary>
        /// <summary>-essai-sac : prendre un outil en main, le changer de case, le ranger, le jeter et se servir dans un coffre, à la manette.</summary>
        public static IEnumerator Sac(Action<string> journal, string dir)
        {
            log = journal;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe")) { Alleger(); OnDemandRendering.renderFrameInterval = 1; }
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var me = pc.Inventory;
            for (int i = 0; i < 35; i++) me.inv.slots[i] = default;
            me.inv.slots[2] = ItemStack.Of("bois", 50);
            me.inv.slots[9] = ItemStack.Of("hachette", 1);
            me.inv.slots[15] = ItemStack.Of("pioche", 1);
            me.inv.slots[24] = ItemStack.Of("caillou", 1);
            me.inv.Notify();
            me.selected = 0;
            string Main() => me.Held.IsEmpty ? "rien" : me.Held.id;
            Vector2 Curseur() => InputSystem.GetDevice("VirtualMouse") is Mouse m ? m.position.ReadValue() : Vector2.zero;
            bool Sur(string nom)
            {
                var o = GameObject.Find(nom); if (o == null) return false;
                var r = (RectTransform)o.transform;
                return Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)), Curseur()) < 12f;
            }
            yield return Attendre(1f);
            yield return Appui(pad.dpad.up);
            yield return Attendre(0.8f);
            Note("HAUT ouvre le sac", InventoryUI.I.IsOpen);
            Note("le curseur se pose sur le premier outil", Sur("Case 9"), Curseur().ToString());
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "sac_1_ouvert.png")); yield return Attendre(0.5f);
            yield return Appui(pad.buttonSouth);
            yield return Attendre(0.6f);
            Note("un appui sur CROIX met la hachette en main", Main() == "hachette", Main() + ", case " + (me.selected + 1));
            Note("la pierre reste dans la barre", me.inv.slots[24].id == "caillou");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "sac_2_en_main.png")); yield return Attendre(0.5f);
            yield return Appui(pad.rightShoulder); yield return Appui(pad.rightShoulder);
            Note("R1 choisit la case dans le sac", me.selected == 3, "case " + (me.selected + 1));
            yield return Appui(pad.dpad.down);
            yield return Attendre(0.4f);
            Note("croix directionnelle BAS : case du dessous", Sur("Case 15"), Curseur().ToString());
            yield return Appui(pad.buttonSouth);
            yield return Attendre(0.6f);
            Note("CROIX met la pioche dans la case choisie", me.inv.slots[27].id == "pioche" && Main() == "pioche", Main() + ", case " + (me.selected + 1));
            yield return Appui(pad.buttonEast);
            yield return Attendre(0.6f);
            Note("ROND ferme le sac", !InventoryUI.I.IsOpen);
            Note("la pioche est bien dans la main", Main() == "pioche");
            // jeter et ressource
            yield return Appui(pad.dpad.up);
            yield return Attendre(0.8f);
            yield return Vers("Case 2");
            yield return Appui(pad.buttonSouth);
            yield return Attendre(0.4f);
            Note("le bois ne va pas dans la main", me.inv.slots[2].id == "bois");
            yield return Appui(pad.buttonNorth);
            yield return Attendre(0.6f);
            Note("TRIANGLE jette la pile visée", me.inv.slots[2].IsEmpty);
            yield return Vers("Case 27");
            yield return Appui(pad.buttonWest);
            yield return Attendre(0.6f);
            Note("CARRÉ range la pioche dans le sac", me.inv.slots[27].IsEmpty && me.inv.Count("pioche") == 1);
            yield return Appui(pad.buttonEast);
            yield return Attendre(0.4f);
            // coffre
            Vector3 pos = pc.transform.position + pc.transform.forward * 1.6f;
            NetBoot.I.SpawnDeployable("coffre", pos, 0f, "", pc.OwnerClientId);
            yield return Attendre(1f);
            Deployable coffre = null;
            foreach (var d in Deployable.All) if (d.Kind == "coffre" && Vector3.Distance(d.transform.position, pos) < 3f) coffre = d;
            Note("coffre posé", coffre != null);
            if (coffre != null)
            {
                InventoryUI.I.OpenContainer(coffre);
                yield return Attendre(0.8f);
                int libre = -1; for (int i = 0; i < 24; i++) if (me.inv.slots[i].id == "pioche") libre = i;
                yield return Vers("Case " + libre);
                yield return Appui(pad.buttonSouth);
                yield return Attendre(0.8f);
                Note("coffre ouvert : CROIX y met l'objet", me.inv.Count("pioche") == 0 && coffre.View.Count("pioche") == 1);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "sac_3_coffre.png")); yield return Attendre(0.5f);
                yield return Appui(pad.buttonEast);
            }
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
        }

        // un endroit de la côte d'où l'eau devient profonde tout droit, loin des quais et des plateformes
        static bool Rive(WorldGenerator w, out Vector3 bord, out float cap)
        {
            var rng = new System.Random(3);
            for (int i = 0; i < 40000; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * 950f, z = (float)(rng.NextDouble() * 2 - 1) * 950f, h = w.HeightAt(x, z);
                if (h < 0.3f || h > 0.7f) continue;
                bool loin = true;
                foreach (Poi q in w.Pois) if (Vector2.Distance(new Vector2(q.position.x, q.position.z), new Vector2(x, z)) < q.radius + 60f) { loin = false; break; }
                if (!loin) continue;
                float a = (float)rng.NextDouble() * 360f;
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                float h8 = w.HeightAt(x + d.x * 10f, z + d.z * 10f), h20 = w.HeightAt(x + d.x * 22f, z + d.z * 22f), h40 = w.HeightAt(x + d.x * 45f, z + d.z * 45f), av = w.HeightAt(x - d.x * 5f, z - d.z * 5f);
                if (h8 < -1.6f && h8 > -5f && h20 < -5f && h40 < -7f && av > 0.5f && av < 3f) { bord = new Vector3(x, h, z); cap = a; return true; }
            }
            bord = Vector3.zero; cap = 0f; return false;
        }

        // photo d'un instant précis de la brassée : le temps est figé, on règle le geste, on laisse l'image se calculer
        static IEnumerator Pose(string fichier, Action regler, float tangage)
        {
            var pc = GameManager.I.LocalPlayer;
            float avant = Time.timeScale; bool l = leger; int inter = OnDemandRendering.renderFrameInterval;
            Time.timeScale = 0f; leger = false; OnDemandRendering.renderFrameInterval = 1;
            if (Camera.main != null) Camera.main.farClipPlane = 1200f;
            pc.SetLook(pc.Yaw, tangage);
            regler?.Invoke();
            for (int i = 0; i < 5; i++) yield return null;
            ScreenCapture.CaptureScreenshot(fichier);
            for (int i = 0; i < 2; i++) yield return null;
            Time.timeScale = avant; leger = l; OnDemandRendering.renderFrameInterval = inter;
        }

        /// <summary>-essai-gens : va voir chaque habitant, prend une quête, la rend, lit un document et regarde un corps.</summary>
        public static IEnumerator Gens(Action<string> journal, string dir)
        {
            log = journal;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var sac = pc.Inventory;
            Quetes.Effacer();
            IEnumerator Face(Transform t, float recul, float haut)
            {
                Vector3 v = t.forward * recul, p = t.position + v;
                for (int i = 0; i < 12; i++)
                {
                    p = t.position + Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 30f : -30f), 0f) * v; p.y = Habitants.Sol(p);
                    if (!Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.6f, 0.32f, ~0, QueryTriggerInteraction.Ignore) && !Physics.Linecast(p + Vector3.up * 1.6f, t.position + Vector3.up * haut + (p - t.position).normalized * 0.45f)) break;
                }
                pc.Teleport(p + Vector3.up * 0.1f);
                yield return Attendre(6f);
                Vector3 d = t.position + Vector3.up * haut - Camera.main.transform.position;
                pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                yield return Attendre(6f);
            }
            IEnumerator Photo(string nom) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, "gens_" + nom + ".png")); yield return Attendre(1f); }
            int n = 0;
            foreach (string id in Environment.GetEnvironmentVariable("BH_DOCUMENT") != null ? new[] { "camp_a" } : new[] { "marthe", "camp_a", "idris", "nomades_1", "solene", "yann" })
            {
                Habitant h = Habitants.Celui(id);
                Note("habitant présent : " + id, h != null);
                if (h == null) continue;
                yield return Face(h.transform, 1.9f, 1.4f);
                yield return Photo(n++ + "_" + id);
                if (id != "marthe" && id != "camp_a") continue;
                yield return Appui(pad.buttonWest, 0.6f);
                yield return Attendre(2f);
                Note("CARRÉ parle à " + h.nom, Habitants.Courant == h);
                yield return Photo(n++ + "_" + id + "_parle");
                if (id != "marthe") continue;
                Quete q = Quetes.Trouver("m1");
                yield return Appui(pad.buttonWest, 0.6f);
                yield return Attendre(1.5f);
                Note("CARRÉ accepte la quête", Quetes.Active(q));
                Note("pas de récompense sans le bois", !Quetes.Remplie(q));
                sac.Give("bois", 60);
                yield return Attendre(1.5f);
                Note("60 bois : quête remplie", Quetes.Remplie(q), Quetes.Avancement(q) + " / " + q.nombre);
                int b0 = sac.inv.Count("bandage");
                for (int i = 0; i < 2 && !Quetes.Faite(q); i++) { yield return Appui(pad.buttonWest, 0.6f); yield return Attendre(1.5f); }
                Note("CARRÉ rend la quête", Quetes.Faite(q));
                Note("récompense reçue, bois donné", sac.inv.Count("bandage") == b0 + 3 && sac.inv.Count("bois") < 60, "bandages " + b0 + " → " + sac.inv.Count("bandage"));
                yield return Photo(n++ + "_" + id + "_merci");
                Note("quête suivante proposée", Quetes.Suivante("marthe") == Quetes.Trouver("m2"));
            }
            var docs = UnityEngine.Object.FindObjectsByType<Document>(FindObjectsSortMode.None);
            Note("documents posés", docs.Length >= 5, docs.Length.ToString());
            if (docs.Length > 0)
            {
                yield return Face(docs[0].transform, 1.2f, 0.06f);
                yield return Photo(n++ + "_document");
                yield return Appui(pad.buttonWest, 0.6f);
                yield return Attendre(2f);
                Note("CARRÉ ouvre le document", Documents.Ouvert);
                yield return Photo(n++ + "_document_lu");
                yield return Appui(pad.buttonWest, 0.6f);
                yield return Attendre(2f);
                Note("CARRÉ repose le document", !Documents.Ouvert);
            }
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
            InputSystem.RemoveDevice(pad);
        }

        /// <summary>-essai-nage : entre dans la mer à la manette, nage, plonge, remonte, grimpe sur un quai et ressort.</summary>
        public static IEnumerator Nage(Action<string> journal, string dir)
        {
            log = journal;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            bool serveur = SystemInfo.graphicsDeviceName.Contains("llvmpipe");
            if (serveur) Alleger();
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var st = pc.GetComponent<PlayerStats>();
            var w = GameManager.I.world;
            var cfg = GameManager.I.settings;
            st.invincible = false; st.stamina = 100f;
            if (!Rive(w, out Vector3 bord, out float cap)) { Note("rive trouvée", false); yield break; }
            log("rive " + bord + " cap " + cap.ToString("F0"));
            Vector3 large = Quaternion.Euler(0f, cap, 0f) * Vector3.forward;
            pc.Teleport(bord + Vector3.up * 0.2f);
            pc.SetLook(cap, 5f);
            yield return Attendre(2f);

            // 1. entrer à pied, stick en avant : l'eau freine puis porte
            float t0 = Time.time, reel = Time.realtimeSinceStartup, yeux = float.NaN, saut = 0f, dernier = Camera.main.transform.position.y; Vector3 p0;
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            while (!pc.Swimming && Time.realtimeSinceStartup - reel < 90f)
            {
                yield return null;
                saut = Mathf.Max(saut, Mathf.Abs(Camera.main.transform.position.y - dernier) - 3f * Time.deltaTime); dernier = Camera.main.transform.position.y;
            }
            Note("entrer dans la mer à pied fait nager", pc.Swimming, "sol à " + w.HeightAt(pc.transform.position.x, pc.transform.position.z).ToString("F2") + " m, " + (Time.time - t0).ToString("F1") + " s");
            for (int i = 0; i < 3; i++) { yield return null; saut = Mathf.Max(saut, Mathf.Abs(Camera.main.transform.position.y - dernier) - 3f * Time.deltaTime); dernier = Camera.main.transform.position.y; }
            Note("la vue ne saute pas en se mettant à nager", saut < 0.12f, saut.ToString("F2") + " m");

            // 2. nager droit devant
            t0 = Time.time; while (Time.time - t0 < 3f) yield return Attendre(0.1f);
            p0 = pc.transform.position; t0 = Time.time; float haut = -9f, bas = 9f;
            while (Time.time - t0 < 6f) { yield return Attendre(0.05f); yeux = Camera.main.transform.position.y - pc.Swim.water; haut = Mathf.Max(haut, yeux); bas = Mathf.Min(bas, yeux); }
            Vector3 fait = pc.transform.position - p0; fait.y = 0f;
            float v = fait.magnitude / (Time.time - t0);
            Note("nage normale", v > 1.1f && v < 1.9f, v.ToString("F2") + " m/s");
            Note("les yeux restent juste au-dessus de l'eau", bas > -0.05f && haut < 0.4f, bas.ToString("F2") + " à " + haut.ToString("F2") + " m");
            Note("l'objet tenu est rangé", GameObject.Find("Bras réalistes") != null && pc.Swimming);
            yield return Pose(Path.Combine(dir, "nage_1_brasse_tendue.png"), () => { pc.Swim.phase = 4f; pc.Swim.power = 1f; pc.Swim.crawl = 0f; }, 8f);
            yield return Pose(Path.Combine(dir, "nage_2_brasse_ouverte.png"), () => { pc.Swim.phase = 4.34f; pc.Swim.power = 1f; pc.Swim.crawl = 0f; }, 12f);
            yield return Pose(Path.Combine(dir, "nage_3_brasse_ramenee.png"), () => { pc.Swim.phase = 4.6f; pc.Swim.power = 1f; pc.Swim.crawl = 0f; }, 15f);

            // 3. nage rapide
            float e0 = st.stamina;
            yield return Appui(pad.leftStickButton);
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return Attendre(0.05f);
            p0 = pc.transform.position; t0 = Time.time;
            while (Time.time - t0 < 4f) yield return Attendre(0.05f);
            fait = pc.transform.position - p0; fait.y = 0f; v = fait.magnitude / (Time.time - t0);
            Note("L3 fait nager vite", v > 2.1f && v < 3.2f, v.ToString("F2") + " m/s");
            Note("nager vite fatigue", st.stamina < e0 - 15f, e0.ToString("F0") + " → " + st.stamina.ToString("F0"));
            yield return Pose(Path.Combine(dir, "nage_4_crawl.png"), () => { pc.Swim.phase = 6.05f; pc.Swim.power = 1f; pc.Swim.crawl = 1f; }, 6f);
            yield return Pose(Path.Combine(dir, "nage_5_crawl_retour.png"), () => { pc.Swim.phase = 6.3f; pc.Swim.power = 1f; pc.Swim.crawl = 1f; }, 6f);
            Envoyer((pad.leftStick, Vector2.zero));
            t0 = Time.time; while (Time.time - t0 < 2.5f) yield return Attendre(0.05f);
            p0 = pc.transform.position; t0 = Time.time; while (Time.time - t0 < 2f) yield return Attendre(0.05f);
            Note("stick lâché : on s'arrête et on flotte", pc.Swimming && !pc.HeadUnderwater && Vector3.Distance(p0, pc.transform.position) < 0.8f, Vector3.Distance(p0, pc.transform.position).ToString("F2") + " m de dérive");
            yield return Pose(Path.Combine(dir, "nage_6_sur_place.png"), null, 20f);

            // 4. plonger avec ROND, puis remonter avec CROIX
            st.oxygen = st.OxygenMax;
            Envoyer((pad.buttonEast, 1f));
            t0 = Time.time; while (Time.time - t0 < 3f) yield return Attendre(0.05f);
            Envoyer((pad.buttonEast, 0f));
            float prof = pc.Swim.water - Camera.main.transform.position.y;
            Note("ROND fait plonger", pc.HeadUnderwater && prof > 1.8f, prof.ToString("F1") + " m sous l'eau");
            Note("l'air baisse sous l'eau", st.oxygen < st.OxygenMax - 1f, st.oxygen.ToString("F0") + " / " + st.OxygenMax.ToString("F0") + " s");
            yield return Pose(Path.Combine(dir, "nage_7_sous_eau.png"), () => { pc.Swim.phase = 8.3f; pc.Swim.power = 1f; }, 10f);
            Envoyer((pad.buttonSouth, 1f));
            t0 = Time.time; while (pc.HeadUnderwater && Time.time - t0 < 8f) yield return Attendre(0.05f);
            Envoyer((pad.buttonSouth, 0f));
            Note("CROIX fait remonter à l'air", !pc.HeadUnderwater, (Time.time - t0).ToString("F1") + " s");
            yield return Attendre(0.3f);    // sans cette pause, l'appui suivant repart avec CROIX encore enfoncé
            // plonger en regardant vers le bas
            pc.SetLook(cap, 60f);
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            t0 = Time.time; while (Time.time - t0 < 3f) yield return Attendre(0.05f);
            prof = pc.Swim.water - Camera.main.transform.position.y;
            Note("nager en regardant vers le bas fait descendre", prof > 1.2f, prof.ToString("F1") + " m, nage " + pc.Swimming + " plongée " + pc.Swim.diving + " pieds " + pc.transform.position.y.ToString("F2") + " eau " + pc.Swim.water.ToString("F2") + " sol " + w.HeightAt(pc.transform.position.x, pc.transform.position.z).ToString("F2") + " vitesse " + pc.Swim.vel.ToString("F2") + " vue " + Camera.main.transform.eulerAngles.ToString("F0"));
            pc.SetLook(cap, -55f);
            t0 = Time.time; while (pc.HeadUnderwater && Time.time - t0 < 8f) yield return Attendre(0.05f);
            Note("nager en regardant vers le haut fait remonter", !pc.HeadUnderwater, (Time.time - t0).ToString("F1") + " s");
            Envoyer((pad.leftStick, Vector2.zero));
            pc.SetLook(cap, 5f);

            // 5. monter sur un quai mince, à 1 m au-dessus de l'eau
            st.stamina = 100f;
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return Attendre(0.05f);
            Vector3 devant = pc.transform.position + large * 4.2f;
            var quai = GameObject.CreatePrimitive(PrimitiveType.Cube); quai.name = "Quai d'essai";
            quai.transform.SetPositionAndRotation(new Vector3(devant.x, 0.9f, devant.z), Quaternion.Euler(0f, cap, 0f)); quai.transform.localScale = new Vector3(5f, 0.2f, 5f);
            Physics.SyncTransforms();
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            t0 = Time.time; while (Time.time - t0 < 2.5f) yield return Attendre(0.05f);
            Envoyer((pad.leftStick, new Vector2(0f, 1f)), (pad.buttonSouth, 1f));
            t0 = Time.time; while (pc.Swimming && Time.time - t0 < 4f) yield return Attendre(0.05f);
            Envoyer((pad.leftStick, Vector2.zero), (pad.buttonSouth, 0f));
            t0 = Time.time; while (Time.time - t0 < 1.2f) yield return Attendre(0.05f);
            Note("CROIX + avancer fait monter sur un quai", !pc.Swimming && pc.transform.position.y > 0.9f, "pieds à " + pc.transform.position.y.ToString("F2") + " m");
            UnityEngine.Object.Destroy(quai);
            yield return null;

            // 6. tomber de haut dans l'eau profonde : on s'enfonce, sans dégâts
            float vie = st.health = 100f;
            Vector3 fond = bord + large * 40f;
            pc.Teleport(new Vector3(fond.x, 12f, fond.z));
            float mini = 9f; t0 = Time.time;
            while (Time.time - t0 < 6f) { yield return Attendre(0.05f); mini = Mathf.Min(mini, Camera.main.transform.position.y); }
            Note("tomber de 12 m dans l'eau ne blesse pas", st.health > vie - 1f, "vie " + st.health.ToString("F0") + ", descendu à " + mini.ToString("F1") + " m");
            Note("après la chute on remonte tout seul", pc.Swimming && !pc.HeadUnderwater);

            // 7. revenir à pied sur la plage
            pc.Teleport(new Vector3(bord.x + large.x * 14f, 0f, bord.z + large.z * 14f));
            pc.SetLook(cap + 180f, 5f);
            st.stamina = 100f;
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return Attendre(0.05f);
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            t0 = Time.time; bool nage = false; int bascules = 0; bool etat = pc.Swimming;
            while (Time.time - t0 < 22f && pc.transform.position.y < 0.2f) { yield return Attendre(0.05f); nage |= pc.Swimming; if (pc.Swimming != etat) { etat = pc.Swimming; bascules++; } }
            Envoyer((pad.leftStick, Vector2.zero));
            Note("revenir au bord : on reprend pied et on marche", nage && !pc.Swimming && pc.transform.position.y > 0f, "pieds à " + pc.transform.position.y.ToString("F2") + " m en " + (Time.time - t0).ToString("F1") + " s");
            Note("pas d'hésitation entre nage et marche", bascules <= 2, bascules + " changements");
            yield return Pose(Path.Combine(dir, "nage_8_plage.png"), null, 5f);
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
        }

        /// -essai-combat : chaque modèle d'infecté attaque, est frappé au caillou à la manette jusqu'à la mort, puis un autre perd la tête.
        public static IEnumerator Combat(Action<string> journal, string dir)
        {
            log = journal;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var stats = pc.GetComponent<PlayerStats>();
            Vector3 depart = pc.transform.position;
            string[] noms = { "Rodeur", "Soldat", "Femme", "Ouvrier", "Hazmat", "Ecorche" };
            for (int m = 0; m < 6; m++)
            {
                foreach (var v in UnityEngine.Object.FindObjectsByType<Infected>(FindObjectsSortMode.None)) if (v.NetworkObject.IsSpawned) v.NetworkObject.Despawn();
                pc.Teleport(depart); stats.invincible = false; stats.health = 100f;
                yield return Attendre(0.5f);
                Vector3 av = Quaternion.Euler(0f, pc.Yaw, 0f) * Vector3.forward;
                Infected.ModeleImpose = m; var inf = NetBoot.I.SpawnInfected(false, pc.transform.position + av * 4f); Infected.ModeleImpose = -1;
                yield return Attendre(0.3f);
                if (inf == null) { Note(noms[m] + " : apparaît", false); continue; }
                int os = 0; for (int b = 0; b < 5; b++) if (inf.Os(b) != null) os++;
                Note(noms[m] + " : tête et membres repérés", os == 5, os + " sur 5");
                Vector3 p0 = inf.transform.position; inf.Hear(pc.transform.position, 30f);
                // il vient et mord
                float t = Time.realtimeSinceStartup, proche = 99f;
                while (Time.realtimeSinceStartup - t < 9f && stats.health > 97f && !inf.Dead) { Viser(pc, inf); proche = Mathf.Min(proche, Vector3.Distance(inf.transform.position, pc.transform.position)); yield return null; }
                Note(noms[m] + " : marche vers le joueur", Vector3.Distance(inf.transform.position, p0) > 1f, "au plus près " + proche.ToString("F1") + " m");
                Note(noms[m] + " : attaque", stats.health < 97f, "santé " + stats.health.ToString("F0") + " après " + (Time.realtimeSinceStartup - t).ToString("F1") + " s");
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "combat_" + m + "_attaque.png"));
                yield return Attendre(0.2f);
                stats.invincible = true; t = Time.realtimeSinceStartup; int coups = 0; bool vu = false;
                while (!inf.Dead && Time.realtimeSinceStartup - t < 25f)
                {
                    Viser(pc, inf); Envoyer((pad.rightTrigger, 1f)); yield return null; yield return null; Envoyer((pad.rightTrigger, 0f)); coups++;
                    float c = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - c < 0.45f) { Viser(pc, inf); if (!vu && coups == 2 && Time.realtimeSinceStartup - c > 0.25f) { vu = true; ScreenCapture.CaptureScreenshot(Path.Combine(dir, "combat_" + m + "_coup.png")); } yield return null; }
                }
                Note(noms[m] + " : meurt sous les coups", inf.Dead, coups + " coups, " + (Time.realtimeSinceStartup - t).ToString("F1") + " s");
                pc.SetLook(pc.Yaw, 32f); yield return Attendre(2.5f);
                var peau = inf.GetComponentInChildren<SkinnedMeshRenderer>();
                Note(noms[m] + " : couché au sol", inf.Os(0) != null && inf.Os(0).position.y - inf.transform.position.y < 0.7f, "tête à " + (inf.Os(0) != null ? (inf.Os(0).position.y - inf.transform.position.y).ToString("F2") : "?") + " m" + (peau == null ? ", sans peau" : ""));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "combat_" + m + "_mort.png"));
                yield return Attendre(0.5f);
                // décapité
                Infected.ModeleImpose = m; var i2 = NetBoot.I.SpawnInfected(false, pc.transform.position + Quaternion.Euler(0f, pc.Yaw, 0f) * new Vector3(0.6f, 0f, 2.2f)); Infected.ModeleImpose = -1;
                yield return Attendre(0.4f);
                if (i2 != null && i2.Os(0) != null) { i2.Hit(50f, 0, true, i2.Os(0).position, av); pc.SetLook(pc.Yaw, 15f); yield return Attendre(0.35f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "combat_" + m + "_tete.png")); yield return Attendre(0.3f); Note(noms[m] + " : tué net par la tête", i2.Dead); }
            }
            // trace d'explosion : une fois la fumée retombée
            pc.Teleport(depart); pc.SetLook(pc.Yaw, 20f); yield return Attendre(0.5f);
            Fx.Explosion(pc.transform.position + Quaternion.Euler(0f, pc.Yaw, 0f) * Vector3.forward * 5f, 2.5f);
            yield return Attendre(18f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "explosion_trace.png"));
            yield return Attendre(1f);
            Application.Quit();
        }

        static void Viser(PlayerController pc, Infected i)
        {
            Vector3 d = i.transform.position + Vector3.up * 1.35f - (pc.transform.position + Vector3.up * 1.6f);
            pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        /// Le loup vient, mord, meurt ; puis la barque : monter, avancer, descendre au large, remonter, revenir au bord ; enfin une fondation sur une pente.
        public static IEnumerator LoupEtBarque(Action<string> journal, string dir)
        {
            log = journal; var pc = GameManager.I.LocalPlayer; var st = pc.GetComponent<PlayerStats>(); st.invincible = true; var w = GameManager.I.world;
            void Photo(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
            foreach (byte kb in new byte[] { 3 })
            {
                Vector3 av = Quaternion.Euler(0f, pc.Yaw, 0f) * Vector3.forward; Vector3 p = pc.transform.position + av * 5f; p.y = w.HeightAt(p.x, p.z);
                Animal a = NetBoot.I.SpawnAnimal(kb, p); if (a == null) { Note("loup : apparaît", false); break; }
                float t = Time.realtimeSinceStartup; float pv = 99f; a.HitServeur(1f, p + Vector3.up * 0.6f, av);
                while (Time.realtimeSinceStartup - t < 8f && (pv = Vector3.Distance(a.transform.position, pc.transform.position)) > 1.75f) { Regarder(pc, a.transform.position + Vector3.up * 0.55f); yield return null; }
                Note("loup : vient au contact", pv <= 1.75f, pv.ToString("F1") + " m");
                for (int i = 0; i < 6; i++) { float c = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - c < 0.4f) { Regarder(pc, a.transform.position + Vector3.up * 0.5f); yield return null; } Photo("loup_mord_" + i); }
                a.HitServeur(999f, a.transform.position + Vector3.up * 0.6f, av);
                for (int i = 0; i < 2; i++) { float c = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - c < (i == 0 ? 0.3f : 2f)) { Regarder(pc, a.transform.position + Vector3.up * 0.2f); yield return null; } Photo("loup_mort_" + i); }
                Note("loup : meurt", a.Dead);
                yield return Attendre(0.4f);
            }
            if (Rive(w, out Vector3 bord, out float cap))
            {
                Vector3 large = Quaternion.Euler(0f, cap, 0f) * Vector3.forward, b = bord; for (int i = 0; i < 40 && w.HeightAt(b.x, b.z) > -0.9f; i++) b += large; b.y = 0.2f;
                pc.Teleport(b - large * 3f + Vector3.up * 0.5f); yield return Attendre(0.5f);
                Vehicle v = NetBoot.I.SpawnVehicle(0, b, cap); yield return Attendre(1.5f);
                Regarder(pc, v.transform.position); yield return Attendre(0.2f); Photo("barque_0_bord");
                pc.StartRiding(v); yield return Attendre(1f); Note("barque : monter", !v.Free);
                Vector3 p0 = v.transform.position; float t = Time.realtimeSinceStartup;
                pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad"); pad.MakeCurrent(); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Envoyer((pad.leftStick, new Vector2(0f, 1f))); yield return Attendre(6f); Photo("barque_1_large"); Envoyer((pad.leftStick, Vector2.zero));
                Note("barque : avance", Vector3.Distance(p0, v.transform.position) > 8f, Vector3.Distance(p0, v.transform.position).ToString("F0") + " m en 6 s");
                Note("barque : à flot", Mathf.Abs(v.transform.position.y) < 0.8f, "hauteur " + v.transform.position.y.ToString("F2"));
                Note("barque : le joueur est assis dedans", Vector3.Distance(pc.transform.position, v.transform.position) < 2.5f);
                yield return Attendre(1.5f); pc.StopRiding(); yield return Attendre(3f);
                Note("barque : descendre au large fait nager", v.Free && pc.Swimming && pc.transform.position.y > -4f, "joueur à " + pc.transform.position.y.ToString("F2"));
                Regarder(pc, v.transform.position); yield return Attendre(0.2f); Photo("barque_2_eau");
                pc.StartRiding(v); yield return Attendre(1f); Note("barque : remonter depuis l'eau", !v.Free && !pc.Swimming);
                pc.StopRiding(); yield return Attendre(0.5f);
            }
            yield return Attendre(0.5f); log("essai loup et barque : " + lignes.FindAll(l => l.StartsWith("ÉCHEC")).Count + " échec(s)");
        }

        static void Regarder(PlayerController pc, Vector3 cible)
        {
            Vector3 d = cible - Camera.main.transform.position; pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        public static IEnumerator Mort(Action<string> journal, string dir)
        {
            log = journal;
            foreach (var g in Gamepad.all) Note("manette réelle vue par le jeu : " + g.displayName + " [" + g.GetType().Name + "]", true);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe")) { Alleger(); OnDemandRendering.renderFrameInterval = 1; }
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var stats = pc.GetComponent<PlayerStats>();
            stats.invincible = false;
            for (int tour = 0; tour < 2; tour++)
            {
                bool lit = tour == 1;
                string nom = lit ? "mort avec un sac de couchage : " : "mort sans lit : ";
                Vector3 posLit = pc.transform.position + pc.transform.forward * 3f;
                if (lit) { NetBoot.I.SpawnDeployable("sac_couchage", posLit, 0f, "", pc.OwnerClientId); yield return Attendre(1f); }
                // on meurt en marchant, le stick encore poussé
                Envoyer((pad.leftStick, new Vector2(0f, 1f)));
                yield return Attendre(0.6f);
                stats.health = 0f;
                float t = Time.realtimeSinceStartup;
                while (!stats.IsDead && Time.realtimeSinceStartup - t < 10f) yield return null;
                Note(nom + "le personnage meurt", stats.IsDead, "cause " + stats.DeathReason);
                Envoyer((pad.leftStick, Vector2.zero));
                yield return Attendre(2f);
                foreach (string b in new[] { "Côte", "Lit" })
                {
                    var o = GameObject.Find(b);
                    if (o == null) { Note(nom + "bouton « " + b + " » caché", b == "Lit" && !lit); continue; }
                    var r = (RectTransform)o.transform;
                    float x = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)).x / Screen.width;
                    Note(nom + "bouton « " + b + " » bien placé", !lit ? b == "Côte" && Mathf.Abs(x - 0.5f) < 0.01f : b == "Côte" ? x < 0.45f : x > 0.55f, (x * 100f).ToString("F0") + " % de la largeur");
                }
                Etat("Côte");
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, lit ? "mort_avec_lit.png" : "mort_sans_lit.png"));
                yield return Attendre(0.8f);
                Vector3 avant = pc.transform.position;
                if (lit) yield return Appui(pad.dpad.right);
                yield return Appui(pad.buttonSouth);
                t = Time.realtimeSinceStartup;
                while (stats.IsDead && Time.realtimeSinceStartup - t < 15f) yield return null;
                Note(nom + "CROIX fait réapparaître", !stats.IsDead, (Time.realtimeSinceStartup - t).ToString("F1") + " s");
                if (stats.IsDead) { Etat("Côte"); break; }
                yield return Attendre(2.5f);
                if (lit) Note(nom + "réapparition à côté du sac", Vector3.Distance(pc.transform.position, posLit) < 6f, Vector3.Distance(pc.transform.position, posLit).ToString("F1") + " m");
                else Note(nom + "réapparition ailleurs, sur la côte", Vector3.Distance(pc.transform.position, avant) > 6f, Vector3.Distance(pc.transform.position, avant).ToString("F0") + " m plus loin");
                Note(nom + "santé rendue, écran de mort fermé", stats.health > 90f && GameObject.Find("EcranMort") == null, "santé " + stats.health.ToString("F0"));
                bool reste = false;
                foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)) reste |= g.enabled && g.name == "Pointeur";
                Note(nom + "le curseur disparaît", !reste && Cursor.lockState == CursorLockMode.Locked);
                // le bord de mer peut bloquer un sens : on essaie devant puis derrière
                float fait = 0f;
                foreach (float sens in new[] { 1f, -1f })
                {
                    Vector3 p = pc.transform.position;
                    Envoyer((pad.leftStick, new Vector2(0f, sens)));
                    yield return Attendre(1.5f);
                    Envoyer((pad.leftStick, Vector2.zero));
                    yield return Attendre(0.4f);
                    fait = Mathf.Max(fait, Vector3.Distance(p, pc.transform.position));
                }
                Note(nom + "le stick gauche refait marcher", fait > 0.7f, fait.ToString("F1") + " m");
                var inv = pc.Inventory;
                int sel = inv.selected;
                yield return Appui(pad.rightShoulder);
                Note(nom + "R1 change d'objet", inv.selected == (sel + 1) % 6);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, lit ? "retour_avec_lit.png" : "retour_sans_lit.png"));
                yield return Attendre(0.8f);
            }
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
            InputSystem.RemoveDevice(pad);
            leger = false;
        }

        public static IEnumerator Lancer(Action<string> journal, string dir)
        {
            log = journal;
            foreach (var g in Gamepad.all) Note("manette réelle vue par le jeu : " + g.displayName + " [" + g.GetType().Name + "]", true, g.description.product + " " + g.description.interfaceName);
            // fenêtre sans focus (serveur) : le système d'entrées ignorerait la manette
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = (Gamepad)InputSystem.AddDevice("DualShockGamepad");
            pad.MakeCurrent();
            var pc = GameManager.I.LocalPlayer;
            var inv = pc.Inventory;
            var outils = pc.GetComponent<PlayerTools>();
            var stats = pc.GetComponent<PlayerStats>(); if (stats != null) stats.invincible = true;
            float t0 = Time.realtimeSinceStartup;
            for (int k = 0; k < 4; k++) yield return null;
            if (Time.realtimeSinceStartup - t0 > 0.8f) Alleger();
            for (int k = 0; k < 4; k++) yield return Attendre(0f);
            t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
            yield return Attendre(1f);
            log("manette : cadence " + ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("F1") + " images/s" + (leger ? " (décor coupé)" : ""));

            float yaw = pc.Yaw;
            Envoyer((pad.rightStick, new Vector2(1f, 0f)));
            yield return Attendre(0.5f);
            Note("stick droit : regarder", Mathf.Abs(Mathf.DeltaAngle(yaw, pc.Yaw)) > 10f, Mathf.DeltaAngle(yaw, pc.Yaw).ToString("F0") + "°");
            Note("le jeu passe en mode manette", GameInput.UsingPad, "croix affichée « " + GameInput.South + " »");
            float pitch = pc.Pitch;
            Envoyer((pad.rightStick, new Vector2(0f, 1f)));
            yield return Attendre(0.3f);
            Note("stick droit : lever les yeux", pc.Pitch < pitch - 3f);
            Envoyer((pad.rightStick, Vector2.zero));
            pc.SetLook(yaw, 0f);

            Vector3 p = pc.transform.position;
            Envoyer((pad.leftStick, new Vector2(0f, 1f)));
            yield return Attendre(1.5f);
            float marche = Vector3.Distance(p, pc.transform.position);
            Note("stick gauche : avancer", marche > 0.7f, marche.ToString("F1") + " m");
            Envoyer((pad.leftStick, new Vector2(0f, 1f)), (pad.leftStickButton, 1f));
            yield return Attendre(0.15f);
            Envoyer((pad.leftStick, new Vector2(0f, 1f)), (pad.leftStickButton, 0f));
            yield return Attendre(0.6f);
            Note("L3 : courir", pc.IsRunning);
            Envoyer((pad.leftStick, Vector2.zero));
            yield return Attendre(0.6f);

            yield return Appui(pad.buttonEast);
            Note("rond : s'accroupir", pc.IsCrouching);
            yield return Appui(pad.buttonEast);
            Note("rond : se relever", !pc.IsCrouching);
            bool saut = false;
            Envoyer((pad.buttonSouth, 1f));
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 0.6f;) { saut |= !pc.Grounded; yield return null; }
            Envoyer((pad.buttonSouth, 0f));
            Note("croix : sauter", saut);
            yield return Attendre(1f);

            int sel = inv.selected;
            yield return Appui(pad.rightShoulder);
            Note("R1 : objet suivant", inv.selected == (sel + 1) % 6);
            float avant = pc.Yaw;
            yield return Appui(pad.leftShoulder);
            Note("L1 : objet précédent", inv.selected == sel);
            Note("L1 ne retourne plus le joueur", Mathf.Abs(Mathf.DeltaAngle(avant, pc.Yaw)) < 2f);
            bool lampe = pc.TorchOn;
            yield return Appui(pad.buttonNorth, 0.6f);
            Note("triangle maintenu : lampe", pc.TorchOn != lampe);

            inv.Give("revolver", 1, 1f);
            yield return Attendre(0.5f);
            for (int k = 0; k < 6; k++) if (inv.inv.slots[24 + k].id == "revolver") inv.selected = k;
            yield return Attendre(1.2f);
            ItemDef d = Items.Get("revolver");
            inv.Give(d.ammo, 12, 1f);
            outils.TestLoad("revolver", d.ammo);
            yield return Attendre(0.3f);
            Envoyer((pad.leftTrigger, 1f));
            yield return Attendre(0.4f);
            Note("L2 : viser", outils.Aiming);
            int mag = outils.Mag;
            Envoyer((pad.leftTrigger, 1f), (pad.rightTrigger, 1f));
            yield return Attendre(0.2f);
            Envoyer((pad.leftTrigger, 0f), (pad.rightTrigger, 0f));
            yield return Attendre(0.4f);
            Note("R2 : tirer", outils.Mag == mag - 1, mag + " → " + outils.Mag);
            pc.SetLook(pc.Yaw, -40f);
            yield return Attendre(0.4f);
            yield return Appui(pad.buttonWest);
            yield return Attendre(5f);
            Note("carré : recharger", outils.Mag > mag - 1, "chargeur " + outils.Mag);

            yield return Appui(pad.dpad.up);
            Note("croix directionnelle haut : ouvrir le sac", InventoryUI.I.IsOpen);
            Vector2 c0 = Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
            Envoyer((pad.leftStick, new Vector2(0.7f, 0f)));
            yield return Attendre(0.4f);
            Envoyer((pad.leftStick, Vector2.zero));
            yield return Attendre(0.2f);
            InputDevice vm = InputSystem.GetDevice("VirtualMouse");
            Vector2 c1 = vm is Mouse m ? m.position.ReadValue() : c0;
            Note("menus : le stick gauche déplace le curseur", vm != null && (c1 - c0).magnitude > 20f, c0.ToString("F0") + " → " + c1.ToString("F0"));
            yield return Appui(pad.buttonEast);
            Note("rond : fermer le sac", !InventoryUI.I.IsOpen);
            Note("fermer le sac n'accroupit pas", !pc.IsCrouching);
            var ds = pad as DualShockGamepad;
            if (ds != null)
            {
                yield return Appui(ds.touchpadButton);
                bool ouvert = InventoryUI.I.IsOpen;
                yield return Appui(ds.touchpadButton);
                Note("pavé tactile : ouvrir et fermer le sac", ouvert && !InventoryUI.I.IsOpen);
            }
            yield return Appui(pad.dpad.down);
            Note("croix directionnelle bas : fabrication", InventoryUI.I.IsOpen);
            yield return Appui(pad.buttonEast);
            yield return Appui(pad.dpad.up, 0.6f);
            Note("croix directionnelle haut maintenue : carte", GameHud.I.MapOpen);
            yield return Appui(pad.buttonEast);
            Note("rond : fermer la carte", !GameHud.I.MapOpen);
            yield return Appui(pad.startButton);
            Note("options : pause", GraphicsOptions.I.IsOpen);
            yield return Appui(pad.buttonEast);
            Note("rond : reprendre", !GraphicsOptions.I.IsOpen);

            string code = null;
            OnDemandRendering.renderFrameInterval = 1; // le curseur vise ce qui est affiché
            CodePrompt.Ask("Code de la serrure", x => code = x);
            yield return Attendre(0.5f);
            for (int k = 0; k < 4; k++) { yield return Appui(k % 2 == 0 ? pad.dpad.right : pad.dpad.left, 0.08f); yield return Appui(pad.buttonSouth); }
            Note("code de serrure : quatre chiffres tapés à la croix", CodePrompt.Typed == 4, CodePrompt.Typed + " chiffre(s)" + (code != null ? ", code " + code : ""));
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_code.png"));
            yield return Attendre(0.5f);
            if (CodePrompt.Open) yield return Appui(pad.buttonEast);
            Note("rond : fermer le code", !CodePrompt.Open);
            yield return Attendre(0.3f);
            bool reste = false;
            foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)) reste |= g.enabled && (g.name == "Pointeur" || g.name == "Contour" && g.transform.parent != null && g.transform.parent.name == "Pointeur");
            Note("le curseur disparaît avec le menu", !reste);
            yield return Appui(pad.selectButton);
            yield return Attendre(0.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "manette_aide.png"));
            yield return Attendre(0.6f);
            yield return Appui(pad.selectButton);
            File.WriteAllLines(Path.Combine(dir, "manette.txt"), lignes);
            InputSystem.RemoveDevice(pad);
            leger = false;
            if (stats != null) stats.invincible = false;
        }
    }
}
