using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    public enum ButQuete { Rapporter, Tuer, Visiter, Nuits }

    public sealed class Quete
    {
        public string id, donneur, titre, demande, attente, merci;
        public ButQuete but;
        public string cible;            // objet à rapporter ou lieu à visiter
        public int nombre;
        public (string id, int n)[] recompense;
    }

    /// <summary>
    /// Quêtes données par les habitants, dans l'ordre pour chacun. L'avancement appartient au joueur local et se garde par île.
    /// </summary>
    public static class Quetes
    {
        [Serializable] sealed class Etat { public List<string> faites = new List<string>(), actives = new List<string>(), atteintes = new List<string>(), lus = new List<string>(), vues = new List<string>(); public List<int> depart = new List<int>(); }

        static Etat etat = new Etat();
        static int graine = int.MinValue;
        static float tic;

        static Quete Q(string id, string donneur, string titre, ButQuete but, string cible, int n, string demande, string attente, string merci, params (string, int)[] r) =>
            new Quete { id = id, donneur = donneur, titre = titre, but = but, cible = cible, nombre = n, demande = demande, attente = attente, merci = merci, recompense = r };

        public static readonly Quete[] Toutes =
        {
            Q("m1", "marthe", "De quoi tenir la nuit", ButQuete.Rapporter, "bois", 60,
                "Tu respires encore, c'est déjà ça. Moi c'est Marthe, j'étais infirmière à Sainte-Agnès. Les portes de cet abri ne tiendront pas la nuit. Rapporte-moi 60 morceaux de bois, on les barricadera.",
                "Il me faut 60 morceaux de bois avant que le soleil tombe. Les arbres morts se coupent plus vite.",
                "Bien. Prends ça, tu vas t'en servir plus que moi.", ("bandage", 3), ("eau", 2)),
            Q("m2", "marthe", "Faire le ménage", ButQuete.Tuer, "", 6,
                "Ils tournent autour du camp, je les entends racler les murs. Descends-en six. Vise la tête, ou reste loin des mains.",
                "J'en entends encore. Il en faut six au sol.",
                "Le silence. Tu ne sais pas depuis combien de temps j'attendais ça.", ("inhibiteur", 1), ("conserve", 3)),
            Q("m3", "marthe", "Retour à Sainte-Agnès", ButQuete.Visiter, "hopital", 1,
                "J'ai laissé des patients à l'hôpital. Je sais ce qu'ils sont devenus, mais je dois être sûre que l'aile est vide. Va voir. Et sers-toi dans les armoires.",
                "L'hôpital Sainte-Agnès, sur ta carte. N'entre pas sans arme.",
                "Tu as vu la porte de la chambre douze… C'est moi qui t'ai sorti de là. Je voulais te le dire quand tu serais prêt.", ("trousse", 1), ("antibiotiques", 2)),
            Q("m4", "marthe", "Une voix dans la neige", ButQuete.Visiter, "radio", 1,
                "Ma radio a craché une voix cette nuit. Ça venait de la station, là-haut, dans le froid. Monte voir si quelqu'un répond encore. Couvre-toi.",
                "La station radio est en altitude. Sans veste chaude, le froid te tuera avant eux.",
                "C'est la voix du docteur Varenne. C'est elle qui a fabriqué tout ça. Et c'est toi qu'elle cherche.", ("doudoune", 1), ("chocolat", 2)),
            Q("m5", "marthe", "Ce que cachait Helix", ButQuete.Visiter, "helix", 1,
                "Helix Biotech a tout commencé. Leur complexe est gardé et l'air y est mauvais : ne t'approche pas sans masque à gaz. Si ses formules sont quelque part, c'est là-dedans.",
                "Le complexe Helix. Masque à gaz, munitions, et une sortie prévue avant d'entrer.",
                "Ton sang. Depuis le début, c'était toi. Alors on n'attend plus la fin : on la leur vole.", ("inhibiteur", 4), ("trousse", 2), ("bons", 60)),

            Q("m6", "marthe", "Le signal", ButQuete.Visiter, "antenne", 1,
                "Il n'y a qu'une antenne qu'Helix ne peut pas brouiller : la grande parabole. Emporte la bande là-haut et envoie tout. Les noms, les formules, tout. Après ça, ils ne pourront plus nous effacer.",
                "L'antenne satellite. Les hommes en noir la surveillent : n'y va pas sans arme.",
                "Je l'ai entendu dans le poste. On l'a tous entendu. Tu avais un nom, tu sais ? Regarde dans la doublure de ta veste.", ("plastron_metal", 1), ("fusil_assaut", 1), ("munitions_fusil", 90)),

            Q("i1", "idris", "Rien ne se perd", ButQuete.Rapporter, "ferraille", 50,
                "Bienvenue chez les Nomades. Ici on ne vole pas et on ne tire pas. Tu veux qu'on te fasse confiance ? Rapporte 50 morceaux de ferraille pour nos ateliers.",
                "50 morceaux de ferraille. Les épaves le long des routes en sont pleines.",
                "Du bon métal. Tu manges avec nous quand tu veux.", ("bons", 25), ("viande_cuite", 4)),
            Q("i2", "idris", "La route du sud", ButQuete.Tuer, "", 20,
                "Nos convois ne passent plus. Vingt infectés de moins sur l'île, et mes gens pourront reprendre la route.",
                "Vingt. Compte bien, moi je compte.",
                "La route respire. Voilà ta part.", ("cartouches", 12), ("bons", 40)),
            Q("i3", "idris", "Le dernier train", ButQuete.Visiter, "gare", 1,
                "Mon frère conduisait à la gare de triage. Trouve la gare et regarde s'il reste quelqu'un.",
                "La gare de triage. Suis les rails.",
                "Personne, hein. Il aurait laissé un signe. Merci d'avoir regardé.", ("corde", 3), ("batterie", 1), ("bons", 30)),
            Q("i4", "idris", "Remettre le courant", ButQuete.Rapporter, "circuit", 3,
                "Avec trois circuits électroniques, on relance le poste et on parle aux autres camps. On en trouve dans les sites industriels.",
                "Trois circuits. La centrale, l'usine, l'épuration.",
                "Écoute ça… on capte le port ! Tu viens de recoller un morceau du monde.", ("pm", 1), ("munitions_fusil", 40)),

            Q("s1", "solene", "Garde-manger vide", ButQuete.Rapporter, "viande_crue", 8,
                "Mes bêtes sont mortes les premières. Il reste du gibier dans les bois. Huit morceaux de viande et on passe la semaine.",
                "Huit morceaux de viande crue. Le matin, les cerfs sortent à la lisière.",
                "On fume tout ce soir. Tiens, c'est l'ancienne veste de mon père.", ("poncho_peau", 1), ("viande_cuite", 3)),
            Q("s2", "solene", "Les loups ont changé", ButQuete.Nuits, "", 3,
                "Tu dors dehors ? Tiens trois nuits de plus sur cette île et reviens me voir. Je veux savoir si on peut encore vivre ici.",
                "Trois nuits. Des murs, un feu, et une porte qui ferme.",
                "Alors c'est possible. On va replanter au printemps.", ("graisse", 10), ("bottes", 1)),

            Q("y1", "yann", "Ça mord encore", ButQuete.Rapporter, "poisson_cru", 4,
                "La mer, eux, ils la craignent. Attrape quatre poissons, je te montrerai que l'île nourrit encore son monde.",
                "Quatre poissons. Une canne, un ponton, de la patience.",
                "Beaux morceaux ! Garde ça, on nage moins quand on peut respirer.", ("bouteille_air", 1), ("poisson_cuit", 3)),
            Q("y2", "yann", "Le cargo", ButQuete.Visiter, "cargo", 1,
                "Le Perséphone s'est échoué la première nuit. Il y avait deux cents personnes à bord et personne n'est descendu. Va voir ce qu'il transportait.",
                "Le cargo échoué, sur la côte. Les mercenaires y ont mis un pied : méfie-toi.",
                "Des cuves Helix… Ils livraient ça chez nous depuis des mois.", ("bons", 50), ("explosifs", 2)),
        };

        public static Quete Trouver(string id) { foreach (Quete q in Toutes) if (q.id == id) return q; return null; }

        static string Cle => "BH_Quetes_" + graine;

        public static void Charger(int seed)
        {
            graine = seed;
            etat = null;
            prevue = null;
            annoncees.Clear();
            try { etat = JsonUtility.FromJson<Etat>(PlayerPrefs.GetString(Cle, "")); } catch (Exception) { }
            if (etat == null || etat.actives == null || etat.depart == null || etat.actives.Count != etat.depart.Count) etat = new Etat();
            etat.lus ??= new List<string>();
            etat.vues ??= new List<string>();
        }

        static void Garder() { PlayerPrefs.SetString(Cle, JsonUtility.ToJson(etat)); PlayerPrefs.Save(); }

        public static void Effacer() { PlayerPrefs.DeleteKey(Cle); etat = new Etat(); }

        public static bool Active(Quete q) => etat.actives.Contains(q.id);
        public static bool Faite(Quete q) => etat.faites.Contains(q.id);

        /// Quête en cours ou prochaine quête d'un habitant ; null quand il n'a plus rien à demander.
        public static Quete Suivante(string donneur)
        {
            foreach (Quete q in Toutes) if (q.donneur == donneur && !Faite(q)) return q;
            return null;
        }

        public static int Avancement(Quete q)
        {
            int k = etat.actives.IndexOf(q.id);
            if (k < 0) return 0;
            GameManager g = GameManager.I;
            if (g == null || g.LocalPlayer == null) return 0;
            switch (q.but)
            {
                case ButQuete.Rapporter: return Mathf.Min(q.nombre, g.LocalPlayer.Inventory.inv.Count(q.cible));
                case ButQuete.Tuer: return Mathf.Clamp(g.Kills - etat.depart[k], 0, q.nombre);
                case ButQuete.Nuits: return Mathf.Clamp(g.Nights - etat.depart[k], 0, q.nombre);
                default: return etat.atteintes.Contains(q.id) ? 1 : 0;
            }
        }

        public static bool Remplie(Quete q) => Active(q) && Avancement(q) >= q.nombre;

        public static void Accepter(Quete q)
        {
            if (Active(q) || Faite(q)) return;
            GameManager g = GameManager.I;
            etat.actives.Add(q.id);
            etat.depart.Add(q.but == ButQuete.Tuer ? g.Kills : q.but == ButQuete.Nuits ? g.Nights : 0);
            Garder();
        }

        public static bool Rendre(Quete q, PlayerInventory sac)
        {
            if (!Remplie(q) || sac == null) return false;
            if (q.but == ButQuete.Rapporter) sac.Remove(q.cible, q.nombre);
            foreach ((string id, int n) in q.recompense) sac.Give(id, n);
            int k = etat.actives.IndexOf(q.id);
            etat.actives.RemoveAt(k); etat.depart.RemoveAt(k); etat.atteintes.Remove(q.id); etat.faites.Add(q.id);
            Garder();
            return true;
        }

        /// La quête montrée à l'écran : une quête à rendre d'abord, sinon la dernière acceptée.
        public static Quete Suivie(out int autres)
        {
            Quete mieux = null; bool rendre = false; int n = 0;
            for (int i = etat.actives.Count - 1; i >= 0; i--)
            {
                Quete q = Trouver(etat.actives[i]);
                if (q == null) continue;
                n++;
                if (rendre) continue;
                bool ok = Remplie(q);
                if (mieux == null || ok) { mieux = q; rendre = ok; }
            }
            autres = Mathf.Max(0, n - 1);
            return mieux;
        }

        /// Ce qu'il reste à faire, en quelques mots.
        public static string Suite(Quete q)
        {
            if (Remplie(q)) return "Retourne voir " + Habitants.Nom(q.donneur);
            if (q.but == ButQuete.Visiter) return "Va voir : " + NomLieu(q.cible);
            return Avancement(q) + " / " + q.nombre + (q.but == ButQuete.Rapporter ? " " + NomObjet(q.cible) : q.but == ButQuete.Tuer ? " infectés" : " nuits");
        }

        /// Où aller maintenant ; faux quand la quête n'a pas d'endroit précis.
        public static bool Cible(Quete q, out Vector3 pos)
        {
            pos = Vector3.zero;
            if (Remplie(q))
            {
                Habitant h = Habitants.Celui(q.donneur);
                if (h == null) return false;
                pos = h.transform.position;
                return true;
            }
            GameManager g = GameManager.I;
            if (q.but != ButQuete.Visiter || g == null || g.world == null) return false;
            foreach (Poi p in g.world.Pois) if (p.id == q.cible) { pos = p.position; return true; }
            return false;
        }

        /// Deux lignes par quête en cours, pour la carte.
        public static string Lignes()
        {
            var s = new System.Text.StringBuilder();
            foreach (string id in etat.actives)
            {
                Quete q = Trouver(id);
                if (q == null) continue;
                if (s.Length > 0) s.Append('\n');
                s.Append(q.titre).Append("\n<color=").Append(Remplie(q) ? "#A9D696" : "#C3CBC7").Append('>').Append(Suite(q)).Append("</color>");
            }
            return s.ToString();
        }

        public static string NomObjet(string id) { ItemDef d = Items.Get(id); return d != null ? d.name.ToLowerInvariant() : id; }

        static string NomLieu(string id)
        {
            GameManager g = GameManager.I;
            if (g != null && g.world != null) foreach (Poi p in g.world.Pois) if (p.id == id) return p.displayName;
            return id;
        }

        /// Où aller pour chaque quête en cours (points sur la carte).
        public static IEnumerable<(Vector3 pos, string nom)> Points()
        {
            GameManager g = GameManager.I;
            if (g == null || g.world == null) yield break;
            foreach (string id in etat.actives)
            {
                Quete q = Trouver(id);
                if (q == null) continue;
                if (Remplie(q)) { Habitant h = Habitants.Celui(q.donneur); if (h != null) yield return (h.transform.position, h.nom); }
                else if (q.but == ButQuete.Visiter) foreach (Poi p in g.world.Pois) if (p.id == q.cible) yield return (p.position, q.titre);
            }
        }

        // --- scènes : une seule fois par île, jamais au milieu d'un combat
        static string prevue;

        static void Prevoir(string scene) { if (!etat.vues.Contains(scene) && Recit.Trouver(scene) != null) prevue = scene; }

        static void Scenes(GameManager g)
        {
            if (Cinematique.Active || Cinematique.Muette) return;
            if (!etat.vues.Contains("ouverture")) prevue = "ouverture";
            else if (prevue == null && g.cycle.IsNight) Prevoir("nuit");
            if (prevue == null) return;
            if (prevue != "ouverture")
            {
                foreach (Infected i in Infected.All) if (i != null && i.IsChasing && Vector3.Distance(i.transform.position, g.LocalPlayer.transform.position) < 45f) return;
                if (Documents.Ouvert || Habitants.Courant != null || (InventoryUI.I != null && InventoryUI.I.IsOpen)) return;
            }
            string s = prevue;
            if (!Cinematique.Jouer(s)) return;
            prevue = null;
            etat.vues.Add(s);
            Garder();
        }

        public static bool DejaLu(string id) => etat.lus.Contains(id);

        /// Note une lecture ; vrai la première fois.
        public static bool Lu(string id)
        {
            if (etat.lus.Contains(id)) return false;
            etat.lus.Add(id); Garder();
            return true;
        }

        static readonly HashSet<string> annoncees = new HashSet<string>();

        public static void Tic()
        {
            if (Time.time < tic) return;
            tic = Time.time + 0.7f;
            GameManager g = GameManager.I;
            if (g == null || !g.Ready || g.LocalPlayer == null || g.LocalPlayer.Stats.IsDead) return;
            Scenes(g);
            Vector3 p = g.LocalPlayer.transform.position;
            for (int i = 0; i < etat.actives.Count; i++)
            {
                Quete q = Trouver(etat.actives[i]);
                if (q == null) continue;
                if (q.but == ButQuete.Visiter && !etat.atteintes.Contains(q.id))
                    foreach (Poi l in g.world.Pois)
                        if (l.id == q.cible && new Vector2(l.position.x - p.x, l.position.z - p.z).magnitude < l.radius * 0.75f) { etat.atteintes.Add(q.id); Garder(); Prevoir(q.cible); }
                bool ok = Remplie(q);
                if (ok && annoncees.Add(q.id)) { if (GameHud.I != null) GameHud.I.Toast(q.titre + " : retourne voir " + Habitants.Nom(q.donneur), 5f); }
                else if (!ok) annoncees.Remove(q.id);
            }
        }
    }
}
