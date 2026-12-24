using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlightedHorizon
{
    /// <summary>Survivant installé sur l'île : il parle, donne des quêtes ou vaque à ses occupations. Présent chez chaque joueur, invulnérable.</summary>
    public sealed class Habitant : MonoBehaviour
    {
        public string id, nom;
        public string[] phrases;
        public float rayon;             // 0 : reste à sa place
        public Vector3 maison;
        public float lacet;
        public string modele, tenue, civil;
        public bool masque;

        CharacterRig rig;
        GameObject visage;
        Vector3 but;
        float pause, regard;
        int phrase;
        Quaternion tete = Quaternion.identity;

        public int Phrase => phrase;

        void Update()
        {
            GameManager g = GameManager.I;
            if (g == null || g.LocalPlayer == null) return;
            Vector3 v = g.LocalPlayer.transform.position - transform.position;
            float d = v.magnitude, vu = d;
            if (Cinematique.Active && Camera.main != null) vu = Mathf.Min(d, (Camera.main.transform.position - transform.position).magnitude);
            if (vu > 130f)
            {
                if (rig != null) { Destroy(rig.gameObject); rig = null; visage = null; }
                return;
            }
            if (rig == null)
            {
                rig = CharacterRig.Spawn(modele, transform, 1.68f + Mathf.Abs(id.GetHashCode() % 12) * 0.012f, null, tenue, civil);
                if (rig == null) { enabled = false; return; }
            }
            if (masque && visage == null && rig.Fitted && rig.head != null) Masquer();
            bool parle = Habitants.Courant == this;
            float vitesse = 0f;
            if (rayon > 0f && !parle && d > 3.2f)
            {
                pause -= Time.deltaTime;
                Vector3 e = but - transform.position; e.y = 0f;
                if (pause > 0f) { }
                else if (e.magnitude < 0.4f) Repartir();
                else if (Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.3f, e.normalized, out _, 1f, ~0, QueryTriggerInteraction.Ignore)) Repartir();
                else
                {
                    vitesse = 1.15f;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(e), 160f * Time.deltaTime);
                    Vector3 p = transform.position + transform.forward * (vitesse * Time.deltaTime);
                    p.y = Mathf.Lerp(transform.position.y, Habitants.Sol(p), 12f * Time.deltaTime);
                    transform.position = p;
                }
            }
            else if (d < 5f || rayon <= 0f)
            {
                Vector3 vers = d < 5f ? v : Quaternion.Euler(0f, lacet, 0f) * Vector3.forward; vers.y = 0f;
                if (vers.sqrMagnitude > 0.01f && (parle || Vector3.Angle(transform.forward, vers) > 50f))
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vers), 130f * Time.deltaTime);
            }
            rig.Move(vitesse, 1.3f);
            regard = Mathf.MoveTowards(regard, d < 6f ? 1f : 0f, Time.deltaTime * 1.6f);
        }

        void Repartir()
        {
            pause = Random.Range(3f, 14f);
            Vector2 c = Random.insideUnitCircle * rayon;
            Vector3 p = maison + new Vector3(c.x, 0f, c.y);
            p.y = Habitants.Sol(p);
            if (Mathf.Abs(p.y - maison.y) < 3f && p.y > 0.8f) but = p;
        }

        // la tête suit le joueur qui passe à côté
        void LateUpdate()
        {
            if (rig == null || rig.head == null || regard <= 0f || Camera.main == null) return;
            Vector3 v = Camera.main.transform.position - rig.head.position;
            float y = Mathf.Clamp(Vector3.SignedAngle(transform.forward, new Vector3(v.x, 0f, v.z), Vector3.up), -62f, 62f);
            float x = Mathf.Clamp(-Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg, -18f, 22f);
            Quaternion vise = Quaternion.AngleAxis(y, Vector3.up) * Quaternion.AngleAxis(x, transform.right);
            tete = Quaternion.Slerp(tete, vise, Time.deltaTime * 4f);
            rig.head.rotation = Quaternion.Slerp(Quaternion.identity, tete, regard) * rig.head.rotation;
        }

        void Masquer()
        {
            visage = new GameObject("Masque");
            GameObject m = PropLibrary.Has("bh_masque_gaz") ? PropLibrary.SpawnNative("bh_masque_gaz", Vector3.zero, 180f, visage.transform, false) : null;
            if (m == null) return;
            Bounds b = m.GetComponentInChildren<Renderer>().bounds;
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            m.transform.position -= b.center;
            visage.transform.localScale = Vector3.one * (0.235f / Mathf.Max(0.01f, b.size.y));
            visage.transform.SetPositionAndRotation(rig.head.position + Vector3.up * 0.075f + transform.forward * 0.075f, transform.rotation);
            visage.transform.SetParent(rig.head, true);
        }

        public string Parler(bool suite)
        {
            if (suite) phrase++;
            return phrases[phrase % phrases.Length];
        }
    }

    /// <summary>Peuple l'île et tient la conversation à l'écran.</summary>
    public sealed class Habitants : MonoBehaviour
    {
        public static Habitant Courant { get; private set; }
        static readonly List<Habitant> tous = new List<Habitant>();
        static Habitants moi;

        CanvasGroup groupe;
        TMP_Text qui, dit;
        float fin;

        public static Habitant Celui(string id) { foreach (Habitant h in tous) if (h != null && h.id == id) return h; return null; }

        public static string Nom(string id)
        {
            Habitant h = Celui(id);
            return h != null ? h.nom : id;
        }

        public static float Sol(Vector3 p)
        {
            GameManager g = GameManager.I;
            float t = g.world.HeightAt(p.x, p.z);
            // au-dessus de l'eau, le sol est le ponton
            if (t < 0.6f) t = Physics.Raycast(new Vector3(p.x, 3.4f, p.z), Vector3.down, out RaycastHit e, 3f, ~0, QueryTriggerInteraction.Ignore) && e.normal.y > 0.7f ? e.point.y : t;
            // une dalle ou un plancher juste au-dessus du terrain compte comme sol
            if (Physics.Raycast(new Vector3(p.x, t + 1.1f, p.z), Vector3.down, out RaycastHit k, 1.4f, ~0, QueryTriggerInteraction.Ignore) && k.normal.y > 0.7f && k.collider.GetComponentInParent<Habitant>() == null) return k.point.y;
            return t;
        }

        public static void Peupler(WorldGenerator w)
        {
            foreach (Habitant h in tous) if (h != null) Destroy(h.gameObject);
            tous.Clear();
            Courant = null;
            Quetes.Charger(w.GeneratedSeed);
            if (Kenney.On || !Application.isPlaying) return;
            if (moi == null) moi = new GameObject("Habitants").AddComponent<Habitants>();
            Physics.SyncTransforms();
            Vector3 feu = Vector3.zero;
            foreach (Poi p in w.Pois)
            {
                switch (p.id)
                {
                    case "camp":
                        Poser("marthe", "Marthe", p.position + new Vector3(3.2f, 0f, 7.6f), 250f, "Soldat_Garde", "bleu", "clair,ecru,rouille", 0f, RienDePlus);
                        Poser("camp_a", "Tomas", p.position + new Vector3(-0.6f, 0f, 9.4f), 120f, "Soldat_Garde", "terre", "barbu,marine", 0f,
                            "Le feu, on l'éteint avant minuit. La lumière les attire.", "J'étais grutier au port. Maintenant je compte les jours.", "Si tu trouves de la ferraille, les Nomades l'échangent.");
                        break;
                    case "nomades":
                        Poser("idris", "Idris", p.position + new Vector3(2.6f, 0f, 2f), 180f, "Soldat_Garde", "ardoise", "mat,rouille", 0f, RienDePlus);
                        Foule(p, 5, new[] { "On ne tire pas ici. C'est la seule règle.", "J'ai vu un largage passer au nord. Trop de monde dessus.", "Le recycleur prend tout, même les vieux circuits.", "Tu as l'air crevé. Assieds-toi, mange.", "On repartira quand les routes seront sûres. Jamais, donc." });
                        break;
                    case "ranch":
                        Poser("solene", "Solène", p.position + new Vector3(2.4f, 0f, 5.2f), 200f, "Soldat_Garde", "ocre", "hale,gris,olive", 0f, RienDePlus);
                        Foule(p, 3, new[] { "Les clôtures arrêtent les bêtes. Eux, elles les ralentissent.", "La grange tient bon. On dort à six dedans.", "Avant, on entendait les vaches. Maintenant, on écoute." });
                        break;
                    case "pecheurs":
                        Poser("yann", "Yann", p.position + new Vector3(2.2f, 0f, 2.8f), 150f, "Soldat_Garde", "vert", "hale,noir", 0f, RienDePlus);
                        Foule(p, 3, new[] { "Ils ne savent pas nager. Retiens ça, ça te sauvera.", "La barque prend l'eau, mais elle flotte.", "Au large, on voit la plateforme s'allumer la nuit." });
                        break;
                }
            }
            string[] metiers = { "Le filet, ça se ravaude tous les soirs. Sinon, on ne mange pas.", "Sur pilotis, on dort tranquille. L'eau, ils n'aiment pas.", "Le chalutier démarre encore. C'est le gazole qui manque.", "Marée basse, on voit les fers du vieux ponton. Attention à la coque." };
            for (int i = 0; i < w.Postes.Count; i++)
                Poser(w.Postes[i].lieu + "_poste_" + i, new[] { "Loïc", "Maël", "Anouk", "Erwan" }[i % 4], w.Postes[i].pos, w.Postes[i].lacet, "Soldat_Garde", new[] { "ocre", "bleu", "vert", "ardoise" }[i % 4], new[] { "hale,marine", "barbu,rouille", "clair,olive", "mat,gris" }[i % 4], 0f, metiers[i % 4], metiers[(i + 1) % 4], metiers[(i + 2) % 4]);
            foreach (WorldGenerator.Fixture f in w.Fixtures)
                if (f.kind == "comptoir")
                    Poser("marchand_" + tous.Count, "Marchand", f.pos - Quaternion.Euler(0f, f.yaw, 0f) * Vector3.forward * 0.95f, f.yaw, "Soldat_Mercenaire", "brun", null, 0f, "Le comptoir est ouvert. Regarde, touche pas.", "Les bons, c'est tout ce qui vaut encore quelque chose.");
            Cadavres.Poser(w);
            Documents.Poser(w);
        }

        static readonly string[] RienDePlus = { "Tu en as fait assez pour moi. Reste en vie, c'est tout ce que je demande.", "Reviens entier." };

        static void Foule(Poi p, int n, string[] phrases)
        {
            string[] noms = { "Aïcha", "Bastien", "Lina", "Marek", "Nour", "Paul", "Rose", "Samir", "Vera", "Hugo", "Inès" };
            string[] tenues = { "bleu", "ocre", "vert", "terre", "ardoise" }, peaux = { "clair", "hale", "mat", "barbu" }, laines = { "gris", "marine", "rouille", "olive", "noir", "ecru" };
            const string foulards = "Aïcha Lina Nour Rose Vera Inès";
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.4f) * Mathf.PI * 2f / n;
                int k = i + p.id.Length;
                string nom = noms[(tous.Count * 3 + i) % noms.Length];
                bool foulard = foulards.Contains(nom);
                string civil = peaux[k % (foulard ? 3 : 4)] + "," + laines[(k * 5 + i) % 6] + (foulard ? "," + laines[(k * 5 + i + 2) % 6] : "");
                Poser(p.id + "_" + i, nom, p.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * p.radius * 0.35f, a * Mathf.Rad2Deg, "Soldat_Garde", tenues[k % 5], civil, p.radius * 0.5f,
                    phrases[i % phrases.Length], phrases[(i + 1) % phrases.Length], phrases[(i + 2) % phrases.Length]);
            }
        }

        static void Poser(string id, string nom, Vector3 pos, float lacet, string modele, string tenue, string civil, float rayon, params string[] phrases)
        {
            // place libre la plus proche
            Vector3 ici = pos;
            for (int i = 0; i < 60; i++)
            {
                float a = i * 2.4f, r = 0.22f * i;
                Vector3 q = pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                q.y = Sol(q);
                if (q.y < 0.7f || Physics.CheckCapsule(q + Vector3.up * 0.55f, q + Vector3.up * 1.5f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) continue;
                ici = q;
                break;
            }
            ici.y = Sol(ici);
            var go = new GameObject(nom);
            go.transform.SetParent(moi.transform, false);
            go.transform.SetPositionAndRotation(ici, Quaternion.Euler(0f, lacet, 0f));
            var c = go.AddComponent<CapsuleCollider>();
            c.height = 1.78f; c.radius = 0.3f; c.center = new Vector3(0f, 0.89f, 0f);
            var h = go.AddComponent<Habitant>();
            h.id = id; h.nom = nom; h.phrases = phrases; h.rayon = rayon; h.maison = ici; h.lacet = lacet; h.modele = modele; h.tenue = tenue; h.civil = civil; h.masque = civil == null;
            tous.Add(h);
            Physics.SyncTransforms();
        }

        /// Appelé quand le joueur regarde un habitant de près : renvoie la ligne d'aide et gère les touches.
        public static string Interagir(Habitant h, PlayerInventory sac)
        {
            Quete q = Quetes.Suivante(h.id);
            string e = UI.Key("E") + "  ";
            if (Courant != h)
            {
                if (GameInput.Down(Act.Interact)) Ouvrir(h, q);
                return e + "Parler à " + h.nom;
            }
            if (moi != null) moi.fin = Time.time + 8f;
            if (q == null)
            {
                if (GameInput.Down(Act.Interact)) moi.Dire(h, h.Parler(true));
                return e + "Continuer";
            }
            if (!Quetes.Active(q))
            {
                if (GameInput.Down(Act.Interact))
                {
                    Quetes.Accepter(q);
                    moi.Dire(h, q.attente);
                    if (GameHud.I != null) GameHud.I.Toast("Nouvelle quête : " + q.titre, 4f);
                    return "";
                }
                if (GameInput.Down(Act.Alt)) { Fermer(); return ""; }
                return e + "Accepter : " + q.titre + "    " + UI.Key("X") + "  Plus tard";
            }
            if (Quetes.Remplie(q))
            {
                if (GameInput.Down(Act.Interact) && Quetes.Rendre(q, sac))
                {
                    string r = "";
                    foreach ((string id, int n) in q.recompense) r += (r.Length > 0 ? ", " : "") + (n > 1 ? n + " × " : "") + Quetes.NomObjet(id);
                    moi.Dire(h, q.merci + "\n<color=#E8B64C>Reçu : " + r + "</color>");
                    if (GameAudio.I != null) GameAudio.I.Play2D("Open", 0.5f);
                    return "";
                }
                return e + (q.but == ButQuete.Rapporter ? "Donner " + q.nombre + " " + Quetes.NomObjet(q.cible) : "Raconter");
            }
            if (GameInput.Down(Act.Interact)) { Fermer(); return ""; }
            return e + "Au revoir";
        }

        static void Ouvrir(Habitant h, Quete q)
        {
            Courant = h;
            moi.Dire(h, q == null ? h.Parler(false) : !Quetes.Active(q) ? q.demande : Quetes.Remplie(q) ? "Alors ?" : q.attente);
        }

        static void Fermer() { Courant = null; }

        void Dire(Habitant h, string texte)
        {
            if (groupe == null) Ecran();
            qui.text = h.nom.ToUpperInvariant();
            dit.text = texte;
            fin = Time.time + 8f;
        }

        void Ecran()
        {
            var go = new GameObject("Dialogue", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 12;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.matchWidthOrHeight = 0.5f;
            groupe = go.AddComponent<CanvasGroup>();
            groupe.interactable = groupe.blocksRaycasts = false;
            groupe.alpha = 0f;
            Vector2 bas = new Vector2(0.5f, 0f);
            RectTransform p = UI.Panel(go.transform, "Fond", bas, bas, Vector2.zero, new Vector2(980f, 160f), new Color(0.02f, 0.025f, 0.03f, 0.78f));
            p.pivot = bas;
            p.anchoredPosition = new Vector2(0f, 222f);
            qui = UI.Label(p, "Nom", "", 24f, UI.Accent, new Vector2(30f, -18f), new Vector2(900f, 34f));
            dit = UI.Label(p, "Texte", "", 25f, UI.Ink, new Vector2(30f, -54f), new Vector2(920f, 100f));
            dit.textWrappingMode = TextWrappingModes.Normal;
        }

        void Update()
        {
            Quetes.Tic();
            GameManager g = GameManager.I;
            if (Courant != null && (Time.time > fin || g == null || g.LocalPlayer == null || (g.LocalPlayer.transform.position - Courant.transform.position).magnitude > 4.5f)) Courant = null;
            if (groupe != null) groupe.alpha = Mathf.MoveTowards(groupe.alpha, Courant != null ? 1f : 0f, Time.deltaTime * 6f);
        }
    }
}
