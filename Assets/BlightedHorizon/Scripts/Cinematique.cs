using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace BlightedHorizon
{
    /// <summary>Contenu de l'histoire, lu dans Resources/Histoire/histoire.json.</summary>
    [Serializable]
    public sealed class Recit
    {
        [Serializable] public sealed class Plan { public string lieu, mouvement, acteurs, texte; public float dist = 40f, haut = 6f, vise = 4f, fov = 40f; }
        [Serializable] public sealed class Scene { public string id, musique, titre; public Plan[] plans; }
        [Serializable] public sealed class Document { public string id, lieu, titre, auteur, texte; }

        public Scene[] scenes;
        public Document[] documents;

        static Recit lu;

        public static Recit Lire()
        {
            if (lu == null)
            {
                TextAsset t = Resources.Load<TextAsset>("Histoire/histoire");
                lu = t != null ? JsonUtility.FromJson<Recit>(t.text) : new Recit();
                lu.scenes ??= new Scene[0];
                lu.documents ??= new Document[0];
            }
            return lu;
        }

        public static Scene Trouver(string id) { foreach (Scene s in Lire().scenes) if (s.id == id) return s; return null; }
    }

    /// <summary>
    /// Scènes filmées sur l'île elle-même : la caméra du joueur va de lieu en lieu, avec la voix, les sous-titres et la musique.
    /// Un seul appui sur « interagir » passe la scène.
    /// </summary>
    public sealed class Cinematique : MonoBehaviour
    {
        public static bool Active { get; private set; }
        /// Utilisé par l'outil de capture : prévenu au milieu de chaque plan.
        public static Action<string> AuPlan;
        /// Captures : une fois l'image prise, on passe au plan suivant (le rendu logiciel est très lent).
        public static bool Presse;
        public static bool Muette;      // captures automatiques : aucune scène ne part toute seule

        static Cinematique moi;

        CanvasGroup noir;
        RectTransform haut, bas;
        TMP_Text texte, titre, passer;
        AudioSource voix, musique;
        readonly List<GameObject> acteurs = new List<GameObject>();
        readonly List<Vector3> pas = new List<Vector3>();
        bool stop;

        public static bool Jouer(string id)
        {
            Recit.Scene s = Recit.Trouver(id);
            GameManager g = GameManager.I;
            if (s == null || Active || Muette || g == null || !g.Ready || g.LocalPlayer == null || g.LocalPlayer.cam == null || g.LocalPlayer.Stats.IsDead) return false;
            if (moi == null) moi = new GameObject("Cinématique").AddComponent<Cinematique>();
            moi.StartCoroutine(moi.Derouler(s, g));
            return true;
        }

        IEnumerator Derouler(Recit.Scene s, GameManager g)
        {
            Active = true; stop = false;
            if (noir == null) Ecran();
            PlayerController pc = g.LocalPlayer;
            Camera cam = pc.cam;
            float fov = cam.fieldOfView, pres = cam.nearClipPlane;
            bool invincible = pc.Stats.invincible, entrees = pc.inputEnabled;
            pc.inputEnabled = false; pc.Stats.invincible = true;
            if (InventoryUI.I != null && InventoryUI.I.IsOpen) InventoryUI.I.Close();
            var caches = new List<Canvas>();
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.enabled && c.isRootCanvas && c.transform.root != transform.root) { caches.Add(c); c.enabled = false; }
            ViewModel mains = FindFirstObjectByType<ViewModel>();
            var corps = new List<Renderer>();
            if (mains != null) foreach (Renderer r in mains.GetComponentsInChildren<Renderer>()) if (r.enabled) { corps.Add(r); r.enabled = false; }

            noir.gameObject.SetActive(true);
            texte.text = titre.text = "";
            noir.alpha = 1f;
            float debut = Time.unscaledTime;
            AudioClip air = string.IsNullOrEmpty(s.musique) ? null : Resources.Load<AudioClip>("Histoire/" + s.musique);
            if (air != null) { musique.clip = air; musique.volume = 0f; musique.Play(); }

            for (int i = 0; i < s.plans.Length && !stop; i++)
            {
                Recit.Plan p = s.plans[i];
                AudioClip clip = Resources.Load<AudioClip>("Histoire/voix/" + s.id + "_" + i);
                float duree = Mathf.Max(3.2f, (clip != null ? clip.length : 4f) + 1.1f);
                if (p.mouvement == "reveil") { yield return Reveil(pc, cam, fov, pres, p, clip); break; }
                if (!Cadrer(g.world, p, i, out Vector3 a, out Vector3 b, out Vector3 but, out Vector3 but2)) continue;
                Acteurs(p, but, a);
                cam.fieldOfView = p.fov; cam.nearClipPlane = 0.2f;
                HDCamera.GetOrCreate(cam).Reset();
                bool dit = false, vu = false;
                for (float t = 0f; t < duree && !stop && !(vu && Presse && t > duree * 0.5f + 0.6f); t += Presse ? Mathf.Max(Time.unscaledDeltaTime, 0.3f) : Mathf.Min(Time.unscaledDeltaTime, 0.1f))
                {
                    float k = t / duree, e = Mathf.Lerp(k, k * k * (3f - 2f * k), 0.5f);
                    Vector3 pos = Vector3.Lerp(a, b, e), vise = Vector3.Lerp(but, but2, e);
                    // respiration d'une caméra portée
                    Quaternion q = Quaternion.LookRotation(vise - pos) * Quaternion.Euler(Mathf.PerlinNoise(t * 0.35f, i) * 0.9f - 0.45f, Mathf.PerlinNoise(i, t * 0.3f) * 0.9f - 0.45f, 0f);
                    cam.transform.SetPositionAndRotation(pos, q);
                    noir.alpha = Mathf.Max(1f - (t - 0.12f) / 0.55f, (t - duree + 0.45f) / 0.42f);
                    Bandes(1f);
                    Animer(g.world);
                    if (!dit && t > 0.35f) { dit = true; texte.text = p.texte; if (clip != null) { voix.clip = clip; voix.volume = Volume(1f); voix.Play(); } }
                    if (dit) texte.alpha = Mathf.Clamp01((duree - t) / 0.4f);
                    if (musique.isPlaying) musique.volume = Mathf.MoveTowards(musique.volume, Volume(0.42f), Time.unscaledDeltaTime * 0.3f);
                    if (!vu && k > 0.5f) { vu = true; AuPlan?.Invoke(s.id + "_" + i); }
                    Passer(debut);
                    yield return null;
                }
                noir.alpha = 1f;
                texte.text = "";
                Ranger();
                if (stop) voix.Stop();
            }
            if (!stop && !string.IsNullOrEmpty(s.titre))
            {
                titre.text = s.titre;
                for (float t = 0f; t < 5.5f && !stop; t += Time.unscaledDeltaTime) { titre.alpha = Mathf.Clamp01(t / 1.4f) * Mathf.Clamp01((5.5f - t) / 1.2f); Passer(debut); yield return null; }
                titre.text = "";
            }
            texte.text = "";
            cam.fieldOfView = fov; cam.nearClipPlane = pres;
            HDCamera.GetOrCreate(cam).Reset();
            foreach (Canvas c in caches) if (c != null) c.enabled = true;
            foreach (Renderer r in corps) if (r != null) r.enabled = true;
            if (pc != null) { pc.inputEnabled = entrees; pc.Stats.invincible = invincible; }
            Active = false;
            for (float t = 0f, b0 = haut.sizeDelta.y > 1f ? 1f : 0f; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                noir.alpha = Mathf.Min(noir.alpha, 1f - t / 0.7f); Bandes(b0 * (1f - t / 0.8f));
                yield return null;
            }
            noir.alpha = 0f; Bandes(0f);
            for (float v = musique.volume; musique.isPlaying && v > 0.005f && !Active; v -= Time.unscaledDeltaTime * 0.09f) { musique.volume = v; yield return null; }
            if (!Active) { musique.Stop(); noir.gameObject.SetActive(false); }
        }

        void Passer(float debut)
        {
            float t = Time.unscaledTime - debut;
            passer.text = UI.Key("E") + "  passer";
            passer.alpha = Mathf.Clamp01(t - 1f) * Mathf.Clamp01(7f - t) * 0.8f;
            if (t > 0.6f && GameInput.Down(Act.Interact)) stop = true;
        }

        static float Volume(float v) => v * (GameManager.I != null && GameManager.I.settings != null ? GameManager.I.settings.masterVolume : 1f);

        // les yeux s'ouvrent, deux clignements, la tête se redresse
        IEnumerator Reveil(PlayerController pc, Camera cam, float fov, float pres, Recit.Plan p, AudioClip clip)
        {
            cam.fieldOfView = fov; cam.nearClipPlane = pres;
            HDCamera.GetOrCreate(cam).Reset();
            texte.text = p.texte; texte.alpha = 1f;
            if (clip != null) { voix.clip = clip; voix.volume = Volume(1f); voix.Play(); }
            bool vu = false;
            const float D = 6f;
            for (float t = 0f; t < D && !stop; t += Mathf.Min(Time.unscaledDeltaTime, Presse ? 0.3f : 0.1f))
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 1.6f) / (D - 1.8f));
                Vector3 oeil = pc.transform.position + Vector3.up * Mathf.Lerp(0.42f, 1.62f, k);
                cam.transform.SetPositionAndRotation(oeil, Quaternion.Euler(Mathf.Lerp(-58f, 0f, k), pc.Yaw + Mathf.Sin(t * 1.1f) * 7f * (1f - k), Mathf.Lerp(24f, 0f, k)));
                float ouvert = Mathf.Clamp01((t - 0.9f) / 0.5f) * (1f - Mathf.Exp(-Mathf.Pow((t - 1.75f) / 0.16f, 2f))) * (1f - 0.85f * Mathf.Exp(-Mathf.Pow((t - 2.7f) / 0.13f, 2f)));
                noir.alpha = t < 0.9f ? 1f : Mathf.Clamp01(1.4f - t) * 0.6f;
                float h = ((RectTransform)haut.parent).rect.height;
                haut.sizeDelta = bas.sizeDelta = new Vector2(0f, Mathf.Lerp(h * 0.52f, 0f, ouvert));
                texte.alpha = Mathf.Clamp01((3f - t) / 0.5f);
                if (!vu && t > 4f) { vu = true; AuPlan?.Invoke("reveil"); }
                if (GameInput.Down(Act.Interact) && t > 0.6f) stop = true;
                yield return null;
            }
            noir.alpha = 0f;
            haut.sizeDelta = bas.sizeDelta = Vector2.zero;
        }

        void Bandes(float k)
        {
            float h = ((RectTransform)haut.parent).rect.height * 0.115f * Mathf.SmoothStep(0f, 1f, k);
            haut.sizeDelta = bas.sizeDelta = new Vector2(0f, h);
        }

        // --- cadrage : la position qui voit le mieux le lieu, sans mur devant l'objectif
        bool Cadrer(WorldGenerator w, Recit.Plan p, int n, out Vector3 a, out Vector3 b, out Vector3 but, out Vector3 but2)
        {
            a = b = but = but2 = Vector3.zero;
            Poi lieu = null;
            foreach (Poi x in w.Pois) if (x.id == p.lieu) lieu = x;
            if (lieu == null) return false;
            bool foule = !string.IsNullOrEmpty(p.acteurs);
            Vector3 centre = lieu.position;
            if (foule) centre = Libre(w, lieu, p.dist);
            centre.y = Mathf.Max(0f, w.HeightAt(centre.x, centre.z));
            Vector3 soleil = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : Vector3.forward;
            soleil.y = 0f; soleil.Normalize();
            float mieux = float.NegativeInfinity, angle = 0f;
            for (int i = 0; i < 24; i++)
            {
                float an = i * 15f;
                Vector3 d = Quaternion.Euler(0f, an, 0f) * Vector3.forward, o = Point(w, centre, d, p.dist, p.haut);
                Vector3 c = centre + Vector3.up * p.vise;
                if (Physics.CheckSphere(o, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float gene = Arbres(o, c);
                float libre = 1f;
                if (Physics.SphereCast(o, 0.35f, (c - o).normalized, out RaycastHit k, (c - o).magnitude, ~0, QueryTriggerInteraction.Ignore)) libre = k.distance / (c - o).magnitude;
                // lumière de trois quarts : relief sur le sujet, jamais face au soleil
                float note = Mathf.Min(libre, foule ? 1f : 0.62f) * 4f + 0.6f * Vector3.Dot(-d, soleil) - 0.5f * Mathf.Abs(Vector3.Dot(-d, soleil) - 0.5f) + 0.13f * ((i * 7 + n * 5) % 5) - gene;
                if (note > mieux) { mieux = note; angle = an; }
            }
            if (float.IsNegativeInfinity(mieux)) return false;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward, cote = Vector3.Cross(Vector3.up, dir);
            but = but2 = centre + Vector3.up * p.vise;
            a = Point(w, centre, dir, p.dist, p.haut);
            switch (p.mouvement)
            {
                case "orbite": b = Point(w, centre, Quaternion.Euler(0f, 16f, 0f) * dir, p.dist, p.haut * 1.05f); break;
                case "monte": b = Point(w, centre, dir, p.dist * 0.94f, p.haut + p.dist * 0.16f); but2 += Vector3.up * 1.5f; break;
                case "travelling": b = a + cote * Mathf.Min(4f, p.dist * 0.16f); but2 = but + cote * Mathf.Min(2.5f, p.dist * 0.1f); break;
                default: b = Point(w, centre, dir, p.dist * 0.8f, p.haut * 0.9f); break;
            }
            // un mouvement qui finirait dans un mur s'arrête avant
            Vector3 m = b - a;
            if (m.magnitude > 0.01f && Physics.SphereCast(a, 0.6f, m.normalized, out RaycastHit mur, m.magnitude, ~0, QueryTriggerInteraction.Ignore)) b = a + m.normalized * Mathf.Max(0f, mur.distance - 0.5f);
            return true;
        }

        /// Les arbres du terrain n'ont pas de collision détaillée : on compte ceux qui boucheraient l'objectif.
        static float Arbres(Vector3 o, Vector3 c)
        {
            Terrain t = Terrain.activeTerrain;
            if (t == null) return 0f;
            if (terrainVu != t) { terrainVu = t; arbres = t.terrainData.treeInstances; }
            Vector3 taille = t.terrainData.size, org = t.transform.position;
            Vector2 d = new Vector2(c.x - o.x, c.z - o.z).normalized;
            float g = 0f;
            foreach (TreeInstance a in arbres)
            {
                Vector2 e = new Vector2(a.position.x * taille.x + org.x - o.x, a.position.z * taille.z + org.z - o.z);
                if (Mathf.Abs(e.x) > 18f || Mathf.Abs(e.y) > 18f || o.y > a.position.y * taille.y + org.y + 14f) continue;
                float devant = Vector2.Dot(e, d), ecart = Mathf.Abs(e.x * d.y - e.y * d.x);
                if (e.magnitude < 4f) g += 2.5f;
                else if (devant > 0f && ecart < 2.5f + devant * 0.12f) g += 1.6f * (1f - devant / 26f);
            }
            return Mathf.Min(g, 6f);
        }

        static Terrain terrainVu;
        static TreeInstance[] arbres;

        static Vector3 Point(WorldGenerator w, Vector3 c, Vector3 d, float r, float h)
        {
            Vector3 p = c + d * r;
            p.y = Mathf.Max(Mathf.Max(0f, w.HeightAt(p.x, p.z)), c.y - 2f) + h;
            return p;
        }

        /// Endroit dégagé du lieu, pour y faire marcher du monde.
        static Vector3 Libre(WorldGenerator w, Poi l, float d)
        {
            Vector3 mieux = l.position; float note = -1f;
            for (int i = 0; i < 40; i++)
            {
                float a = i * 2.4f, r = l.radius * 0.8f * Mathf.Sqrt(i / 40f);
                Vector3 p = l.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                p.y = w.HeightAt(p.x, p.z);
                if (p.y < 0.8f || Physics.CheckSphere(p + Vector3.up * 1.4f, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float s = 0f;
                for (int k = 0; k < 12; k++) s += Physics.Raycast(p + Vector3.up * 1.4f, Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward, out RaycastHit h, d, ~0, QueryTriggerInteraction.Ignore) ? h.distance : d;
                s += 0.25f * d * (Physics.CheckSphere(p + Vector3.up * 5f, 12f, ~0, QueryTriggerInteraction.Ignore) ? 1f : 0f);
                if (s > note) { note = s; mieux = p; }
            }
            return mieux;
        }

        // --- figurants
        static readonly string[] Morts = { "Infecte_Rodeur", "Infecte_Soldat", "Infecte_Femme", "Infecte_Hazmat", "Infecte_Ecorche", "Infecte_Ouvrier" };

        void Acteurs(Recit.Plan p, Vector3 but, Vector3 cam)
        {
            if (string.IsNullOrEmpty(p.acteurs)) return;
            bool horde = p.acteurs == "horde";
            var h = new System.Random(p.texte.Length);
            Vector3 vers = cam - but; vers.y = 0f; vers.Normalize();
            Vector3 cote = Vector3.Cross(Vector3.up, vers);
            int n = horde ? 13 : 5;
            for (int i = 0; i < n; i++)
            {
                float x = horde ? ((float)h.NextDouble() - 0.5f) * 13f : (i - 2) * 1.7f, z = horde ? ((float)h.NextDouble() - 0.55f) * 15f : (i % 2) * 1.1f;
                Vector3 q = but + cote * x + vers * z;
                q.y = Habitants.Sol(q);
                if (Physics.CheckCapsule(q + Vector3.up * 0.6f, q + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var go = new GameObject("Figurant");
                go.transform.SetParent(transform, false);
                go.transform.SetPositionAndRotation(q, Quaternion.LookRotation(vers) * Quaternion.Euler(0f, horde ? ((float)h.NextDouble() - 0.5f) * 40f : 0f, 0f));
                CharacterRig r = CharacterRig.Spawn(horde ? Morts[i % Morts.Length] : "Soldat_Mercenaire", go.transform, 1.7f + (float)h.NextDouble() * 0.14f, null, horde ? null : "noir");
                if (r == null) { Destroy(go); continue; }
                acteurs.Add(go);
                pas.Add(new Vector3(horde ? 0.55f + (float)h.NextDouble() * 0.5f : 1.25f, 0f, 0f));
            }
        }

        void Animer(WorldGenerator w)
        {
            for (int i = 0; i < acteurs.Count; i++)
            {
                if (acteurs[i] == null) continue;
                Transform t = acteurs[i].transform;
                CharacterRig r = t.GetComponentInChildren<CharacterRig>();
                Vector3 q = t.position + t.forward * (pas[i].x * Time.deltaTime);
                bool bute = Physics.CheckCapsule(q + Vector3.up * 0.7f, q + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                if (!bute) { q.y = Mathf.Lerp(t.position.y, Habitants.Sol(q), 10f * Time.deltaTime); t.position = q; }
                if (r != null) r.Move(bute ? 0f : pas[i].x, 1.2f);
            }
        }

        void Ranger()
        {
            foreach (GameObject a in acteurs) if (a != null) Destroy(a);
            acteurs.Clear(); pas.Clear();
        }

        void Ecran()
        {
            var go = new GameObject("Écran", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 200;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f;
            RectTransform n = UI.Panel(go.transform, "Noir", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.black);
            noir = n.gameObject.AddComponent<CanvasGroup>();
            noir.interactable = noir.blocksRaycasts = false;
            haut = UI.Panel(go.transform, "Haut", new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero, Color.black); haut.pivot = new Vector2(0.5f, 1f); haut.anchoredPosition = Vector2.zero;
            bas = UI.Panel(go.transform, "Bas", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, Vector2.zero, Color.black); bas.pivot = new Vector2(0.5f, 0f); bas.anchoredPosition = Vector2.zero;
            texte = Ligne(go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1240f, 110f), 31f, UI.Ink, false);
            titre = Ligne(go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 200f), 104f, UI.Ink, true);
            titre.characterSpacing = 14f;
            passer = Ligne(go.transform, new Vector2(1f, 0f), new Vector2(-150f, 62f), new Vector2(260f, 40f), 20f, UI.Mute, false);
            voix = gameObject.AddComponent<AudioSource>(); musique = gameObject.AddComponent<AudioSource>();
            voix.spatialBlend = musique.spatialBlend = 0f; voix.playOnAwake = musique.playOnAwake = false;
        }

        static TMP_Text Ligne(Transform parent, Vector2 ancre, Vector2 pos, Vector2 taille, float corps, Color couleur, bool display)
        {
            RectTransform r = UI.Rect(parent, "Texte", ancre, ancre, pos, taille);
            r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos;
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            UI.Style(t, display);
            t.fontSize = corps; t.color = couleur; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            return t;
        }

        void OnDestroy() { if (moi == this) { moi = null; Active = false; } }
    }
}
