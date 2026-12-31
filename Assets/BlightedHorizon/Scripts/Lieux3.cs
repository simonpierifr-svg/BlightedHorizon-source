using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Troisième passe : haies du hameau, complexe Helix, cargo échoué, bouée du laboratoire Abysse, carrière, ranch, mares du marais et terres arides.
    /// Même règle que la deuxième : tout vient en dernier, avec des tirages à part ; rien de ce qui existe ne bouge ni ne change de numéro.
    /// </summary>
    public partial class WorldGenerator
    {
        // numéro du bit (dans `monde`) qui garde l'ancien dessin d'un lieu où le joueur a déjà bâti
        static readonly (string id, int bit)[] troisieme = { ("helix", 3), ("cargo", 4), ("labo", 5), ("carriere", 6), ("ranch", 7), ("village", 7) };
        readonly List<(Vector2 c, float lacet, float l, float d)> coupes = new List<(Vector2, float, float, float)>();
        Material mFeuillesHaie, mFeuillesMortes, mCoeurHaie, mBoisSec, mRoseau, mEauMorte;

        /// Une fois par partie : note les lieux où le joueur a bâti avant cette passe. Les nouvelles parties naissent avec la question réglée.
        void Epargner()
        {
            if ((monde & 4) != 0 || BasesGraine != seed) return;
            foreach (var (id, bit) in troisieme)
            {
                Poi q = Get(id); if (q == null) continue; float r = q.radius * 1.2f + (id == "cargo" ? 40f : 8f);
                foreach (Vector3 v in Bases) if (new Vector2(v.x - q.position.x, v.z - q.position.z).magnitude < r) monde |= 1 << bit;
            }
            monde |= 4;
        }

        void Enrichir3()
        {
            coupes.Clear(); Matieres3();
            for (int i = 0; i < troisieme.Length; i++)
            {
                Poi p = Get(troisieme[i].id); if (p == null || (monde >> troisieme[i].bit & 1) != 0) continue;
                Transform g = _root.Find(p.displayName); if (g == null) continue;
                Site s = Reperer(p, g, 20 + i); plans.TryGetValue(p.id, out Plan q);
                // un décor raté ne doit pas empêcher la partie de démarrer
                try
                {
                    switch (p.id)
                    {
                        case "helix": Helix3(s); break;
                        case "cargo": Cargo3(s); break;
                        case "labo": Labo3(s); break;
                        case "carriere": Carriere3(s); break;
                        case "ranch": if (q != null) Ranch3(s, q); break;
                        case "village": if (q != null) Haies(s, q); break;
                    }
                }
                catch (System.Exception x) { Debug.LogException(x); }
                Physics.SyncTransforms();
            }
            try { Sauvage(); } catch (System.Exception x) { Debug.LogException(x); }
            Abattre();
        }

        void Matieres3()
        {
            if (mBoisSec != null) return;
            Material U(string n, Color c, float s) { Material m = Mats.Lit(c, s); m.name = n; return m; }
            Texture2D f = Resources.Load<Texture2D>("Vegetation/island_tree_02/island_tree_02_leaves_diff"), fn = Resources.Load<Texture2D>("Vegetation/island_tree_02/island_tree_02_leaves_nor");
            Material F(string n, Color c) { Material m = U(n, c, 0.22f); Mats.Albedo(m, f); Mats.Normal(m, fn, 0.8f); Mats.Cutout(m, 0.45f); Mats.SameNormalBothSides(m); return m; }
            mFeuillesHaie = F("Feuilles de haie", new Color(0.5f, 0.55f, 0.44f)); mFeuillesMortes = F("Feuilles sèches", new Color(0.9f, 0.66f, 0.42f));
            mCoeurHaie = U("Cœur de haie", new Color(0.085f, 0.09f, 0.055f), 0.03f);
            mBoisSec = U("Bois sec", new Color(0.33f, 0.27f, 0.2f), 0.06f);
            mRoseau = U("Roseau", new Color(0.45f, 0.4f, 0.22f), 0.12f); Mats.DoubleSided(mRoseau); Mats.SameNormalBothSides(mRoseau);
            mEauMorte = U("Eau stagnante", new Color(0.05f, 0.052f, 0.034f), 0.93f); Mats.Normal(mEauMorte, Res("T_mud_nor"), 0.12f);
        }

        // ============================================================ outils
        /// Efface le modèle au-delà d'une distance (en mètres, pour le réglage graphique moyen).
        static void Portee(GameObject o, float loin, bool ombre = true)
        {
            Renderer[] r = o.GetComponentsInChildren<Renderer>(true); if (r.Length == 0) return;
            if (!ombre) foreach (Renderer x in r) x.shadowCastingMode = ShadowCastingMode.Off;
            LODGroup l = o.GetComponent<LODGroup>(); if (l == null) l = o.AddComponent<LODGroup>();
            l.SetLODs(new[] { new LOD(0.01f, r) }); l.RecalculateBounds();
            l.SetLODs(new[] { new LOD(Mathf.Clamp(l.size * 0.87f / loin, 0.004f, 0.9f), r) });
        }

        /// Réserve une place précise dans un repère, si elle est libre.
        bool Poser(Site s, Cadre c, float x, float z, float lacet, float l, float d, float haut, out Cadre k, float route = 4.3f, float pente = 0.8f)
        {
            Vector3 v = c.V(x, 0f, z); k = default;
            if (!Convient(s, v.x, v.z, l, d, haut, c.lacet + lacet, pente, route, s.p.radius * 2f + 40f, out Vector3 q)) return false;
            s.pris.Add((new Vector2(v.x, v.z), c.lacet + lacet, l, d)); Emprise(q, Quaternion.Euler(0f, c.lacet + lacet, 0f), l, d); k = new Cadre(this, q, c.lacet + lacet);
            return true;
        }

        /// Là où une route franchit le cercle de rayon r : le repère regarde dehors, dans l'axe de la chaussée.
        bool Entree(Poi p, float r, out Cadre c)
        {
            Vector3 P(float a, float d) => p.position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * d; float D(Vector3 v) => RoadDistAt(v.x, v.z);
            float mieux = 2.2f, la = 0f; for (float a = 0f; a < 360f; a += 1.5f) { float e = D(P(a, r)); if (e < mieux - 0.05f && D(P(a, r + 9f)) < 9f) { mieux = e; la = a; } }
            c = default; if (mieux >= 2.2f) return false;
            Vector3 o = P(la, r), l = P(la, r + 10f); float m = 99f; for (float a = la - 40f; a <= la + 40f; a += 1.5f) { Vector3 v = P(a, r + 10f); if (D(v) < m) { m = D(v); l = v; } }
            o.y = HeightAt(o.x, o.z); c = new Cadre(this, o, Mathf.Atan2(l.x - o.x, l.z - o.z) * Mathf.Rad2Deg);
            return true;
        }

        /// Aucune caisse, aucune machine ni aucun personnage à moins de r mètres (à hauteur voisine : ponts et plateformes compris).
        bool Degage(Vector3 v, float r)
        {
            bool P(Vector3 q, float e) => Mathf.Abs(q.y - v.y) < 3f && new Vector2(q.x - v.x, q.z - v.z).magnitude < r + e;
            foreach (Fixture f in Fixtures) if (P(f.pos, 1.2f)) return false;
            foreach (Post q in SoldierPosts) if (P(q.pos, 0.6f)) return false;
            foreach (Transform t in Crates) if (t != null && P(t.position, 0.8f)) return false;
            return true;
        }

        /// Les arbres d'une bande ne sont pas retirés : leur numéro sert aux sauvegardes. Ils deviennent un buisson invisible, sans collision ni bois.
        void Abattre()
        {
            if (coupes.Count == 0 || Terrain == null) return;
            TerrainData td = Terrain.terrainData; TreeInstance[] a = td.treeInstances; int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].prototypeIndex == 6) continue; float x = a[i].position.x * size - half, z = a[i].position.z * size - half;
                foreach (var k in coupes)
                {
                    Vector3 v = Quaternion.Euler(0f, -k.lacet, 0f) * new Vector3(x - k.c.x, 0f, z - k.c.y); if (Mathf.Abs(v.x) > k.l / 2f || Mathf.Abs(v.z) > k.d / 2f) continue;
                    a[i].prototypeIndex = 6; a[i].widthScale = a[i].heightScale = 0.001f; n++; break;
                }
            }
            if (n > 0) td.SetTreeInstances(a, snapToHeightmap: false);
        }

        // alphabet au pochoir : traits sur une grille de 2 sur 4, chaque trait en quatre chiffres x y x y
        static readonly Dictionary<char, string> lettres = new Dictionary<char, string>
        {
            ['A'] = "0004042424200222", ['B'] = "0004041414231223120212212110100002121000", ['C'] = "240404000020", ['D'] = "000404141423232121101000", ['E'] = "2404040000200212", ['F'] = "240404000212",
            ['G'] = "24040400002020222212", ['H'] = "000420240222", ['I'] = "1014", ['K'] = "000402242002", ['L'] = "04000020", ['M'] = "0004041212242420", ['N'] = "000404202024", ['O'] = "0004042424202000", ['P'] = "0004042424222202",
            ['R'] = "00040424242222021220", ['S'] = "24040402022222202000", ['T'] = "04241410", ['U'] = "040000202024", ['V'] = "04101024", ['X'] = "00240420", ['Y'] = "041224121210", ['Z'] = "042424000020", ['É'] = "24040400002002121526", ['È'] = "24040400002002120615",
            ['-'] = "0222", ['\''] = "1413", ['0'] = "0004042424202000", ['1'] = "10140314", ['2'] = "04242422220202000020", ['3'] = "0424242020000222", ['4'] = "040202222420", ['7'] = "04242410"
        };

        /// Texte peint, lisible par qui fait face à +z du repère r.
        static void Ecrire(MeshBuilder mb, int sub, string t, Vector3 c, float h, Quaternion r)
        {
            float u = h / 4f, pas = h * 0.74f, x0 = (t.Length - 1) * pas / 2f, e = h * 0.13f; Vector3 n = r * Vector3.forward;
            for (int i = 0; i < t.Length; i++)
            {
                if (!lettres.TryGetValue(t[i], out string s)) continue;
                for (int k = 0; k + 3 < s.Length; k += 4)
                {
                    Vector3 P(int j) => c + r * new Vector3(x0 - i * pas - (s[j] - '1') * u, (s[j + 1] - '2') * u, 0f);
                    Vector3 a = P(k), b = P(k + 2), d = (b - a).normalized * e / 2f, w = Vector3.Cross(n, d); a -= d; b += d;
                    mb.Quad(sub, a - w, b - w, b + w, a + w, n);
                }
            }
        }

        // ============================================================ HAMEAU DE MORVAN : haies
        static readonly float[] feuille = { 0.02f, 0.34f, 0.35f, 0.64f, 0.69f, 0.83f };

        /// Haie de laurier laissée à l'abandon, le long de +x : cœur sombre, brins de bois, bouquets de vraies feuilles, trous et parties mortes.
        /// Matières : 0 feuilles, 1 feuilles sèches, 2 cœur, 3 bois. `loin` : version légère pour la distance.
        static void Haie(MeshBuilder mb, float L, bool loin, System.Random h, System.Func<float, float> sol, List<(float a, float b)> trous, List<(float a, float b)> morts)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble();
            float ph = U(0f, 6f); float dens = loin ? 170f : 520f, ech = loin ? 1.75f : 1f;
            // distance au bout de haie ou au trou le plus proche : la haie s'amincit au lieu de finir par une coupe nette
            float Bout(float x) { float d = Mathf.Min(x, L - x); foreach (var (a, b) in trous) d = Mathf.Min(d, x < a ? a - x : x > b ? x - b : -1f); return d; }
            float F(float x) => Smooth(-0.05f, 0.55f, Bout(x));
            float H(float x) => (1.38f + 0.15f * Mathf.Sin(x * 0.9f + ph) + 0.1f * Mathf.Sin(x * 2.3f + 1f) + 0.07f * Mathf.Sin(x * 5.1f)) * (0.55f + 0.45f * F(x));
            float W(float x) => (0.42f + 0.06f * Mathf.Sin(x * 1.3f + ph)) * (0.4f + 0.6f * F(x));
            bool Mort(float x) { foreach (var (a, b) in morts) if (x > a && x < b) return true; return false; }
            bool Plein(float a) => a > -0.1f && Bout(a) > 0.36f && Bout(a + 0.5f) > 0.36f && !Mort(a) && !Mort(a + 0.5f);
            for (float a = 0f; a < L - 0.3f; a += 0.5f)
            {
                if (!Plein(a)) continue; float b = a + 0.5f;
                float ha = H(a) * 0.8f, hb = H(b) * 0.8f, wa = W(a) * 0.55f, wb = W(b) * 0.55f, ya = sol(a), yb = sol(b);
                if (!Plein(a - 0.5f)) mb.Quad(2, new Vector3(a, ya, -wa), new Vector3(a, ya, wa), new Vector3(a, ya + ha, wa * 0.7f), new Vector3(a, ya + ha, -wa * 0.7f), Vector3.left);
                if (!Plein(a + 0.5f)) mb.Quad(2, new Vector3(b, yb, -wb), new Vector3(b, yb, wb), new Vector3(b, yb + hb, wb * 0.7f), new Vector3(b, yb + hb, -wb * 0.7f), Vector3.right);
                foreach (float e in new[] { -1f, 1f }) mb.Quad(2, new Vector3(a, ya + 0.05f, e * wa), new Vector3(b, yb + 0.05f, e * wb), new Vector3(b, yb + hb, e * wb * 0.7f), new Vector3(a, ya + ha, e * wa * 0.7f), new Vector3(0f, 0.2f, e).normalized);
                mb.Quad(2, new Vector3(a, ya + ha, -wa * 0.7f), new Vector3(b, yb + hb, -wb * 0.7f), new Vector3(b, yb + hb, wb * 0.7f), new Vector3(a, ya + ha, wa * 0.7f), Vector3.up);
            }
            for (float x = 0.15f; x < L; x += U(0.3f, 0.5f))
            {
                if (Bout(x) < 0f || (loin && !Mort(x))) continue;
                for (int j = 0; j < (Mort(x) ? 9 : 3); j++)
                {
                    Vector3 d = new Vector3(U(-0.5f, 0.5f), 1.5f, U(-0.45f, 0.45f)).normalized, p = new Vector3(x + U(-0.08f, 0.08f), sol(x) - 0.06f, U(-0.06f, 0.06f)), q = p + d * H(x) * U(0.7f, 1.05f);
                    foreach (Vector3 t in new[] { Vector3.Cross(d, Vector3.forward).normalized * 0.014f, Vector3.Cross(d, Vector3.right).normalized * 0.014f })
                        foreach (float e in new[] { -1f, 1f }) mb.Quad(3, p - t, p + t, q + t * 0.3f, q - t * 0.3f, Vector3.Cross(d, t).normalized * e);
                }
            }
            for (int i = 0; i < L * dens; i++)
            {
                float x = U(0f, L); if (Bout(x + U(-0.12f, 0.12f)) < 0f) continue; bool m = Mort(x); if (m && h.NextDouble() < 0.72) continue;
                float ht = H(x), w = W(x), t = U(0f, 2f * ht + 1.7f * w); Vector3 p, n;
                if (t < 2f * ht)
                {
                    float e = t < ht ? 1f : -1f, y = 0.08f + (ht - 0.08f) * (t % ht) / ht, bombe = Mathf.Sqrt(Mathf.Clamp01((ht - y) / 0.25f)) * (0.82f + 0.18f * Mathf.Min(1f, y / 0.4f));
                    p = new Vector3(x, y, e * w * bombe); n = new Vector3(0f, 0.25f + 0.5f * Mathf.Pow(y / ht, 3f), e);
                }
                else { p = new Vector3(x, ht + U(-0.05f, 0.06f) + (h.NextDouble() < 0.08 ? 0.12f : 0f), U(-w, w) * 0.85f); n = new Vector3(0f, 1f, p.z / Mathf.Max(0.05f, w) * 0.5f); }
                n.Normalize(); Vector3 d = (n * U(0.35f, 1f) + new Vector3(U(-0.7f, 0.7f), U(-0.1f, 0.9f), U(-0.4f, 0.4f))).normalized;
                Vector3 r = Vector3.Cross(d, n + new Vector3(U(-0.6f, 0.6f), U(-0.6f, 0.6f), U(-0.6f, 0.6f))).normalized, nn = Vector3.Cross(r, d); if (r.sqrMagnitude < 0.5f) continue;
                float l = U(0.15f, 0.21f) * ech, g = l * 0.36f; p += Vector3.up * sol(x) - d * l * 0.6f;
                for (int k = 0; k < (loin ? 1 : 2); k++)
                {
                    float s = loin ? 0f : k * 2 - 1f, la = loin ? g : g * 0.5f, pli = s * U(0.2f, 0.6f), u0 = feuille[k * 2], u1 = feuille[loin ? 3 : k * 2 + 1];
                    Vector3 rr = (r + nn * pli).normalized, dd = (d + r * pli * 0.5f).normalized, o = p + rr * s * g * 0.5f; Vector3 nf = Vector3.Cross(rr, dd).normalized; if (Vector3.Dot(nf, n) < 0f) nf = -nf;
                    // normale tirée vers l'extérieur : la haie prend la lumière comme une masse, pas feuille par feuille
                    mb.Quad(m ? 1 : 0, o - rr * la, o + rr * la, o + rr * la + dd * l, o - rr * la + dd * l, (nf * 0.6f + n).normalized, new Vector2(u0, 0.585f), new Vector2(u1, 0.585f), new Vector2(u1, 0.985f), new Vector2(u0, 0.985f));
                }
            }
        }

        void Haies(Site s, Plan q)
        {
            // rues, jardins et limites de champs ; chaque mètre est vérifié : porte, chemin, mur ou caisse ouvrent un passage
            var lignes = new[] { (-50f, 6.6f, -31f, 6.6f), (-29.5f, 6.6f, -17f, 6.6f), (24f, -6.6f, 38f, -6.6f), (40.5f, -6.6f, 53f, -6.6f), (-53f, -6.6f, -36f, -6.6f), (-48f, 17.6f, -48f, 29f), (52.5f, 8f, 52.5f, 22f), (39f, 20.5f, 51f, 20.5f), (18.5f, -19f, 18.5f, -33f) };
            for (int n = 0; n < lignes.Length; n++)
            {
                var (x0, z0, x1, z1) = lignes[n]; Vector3 a = q.V(x0, z0), b = q.V(x1, z1); float L = (b - a).magnitude, lacet = Mathf.Atan2(-(b - a).z, (b - a).x) * Mathf.Rad2Deg;
                a.y = 0f; var c = new Cadre(this, a, lacet); var trous = new List<(float, float)>(); var morts = new List<(float, float)>(); int plein = 0;
                for (float x = 0f; x < L; x += 0.5f)
                {
                    Vector3 v = c.V(x + 0.25f, 0f, 0f); v.y = HeightAt(v.x, v.z); bool bon = RoadDistAt(v.x, v.z) > 4.4f && Vide(v, new Vector3(0.6f, 1.6f, 1f), lacet) && Mathf.Abs(c.Sol(x, 0f) - c.Sol(x + 0.5f, 0f)) < 0.35f;
                    if (bon) foreach (var (o, r) in s.libres) if ((o - new Vector2(v.x, v.z)).magnitude < r + 0.45f) { bon = false; break; }
                    if (bon) plein++; else trous.Add((x - 0.01f, x + 0.51f));
                }
                if (plein < 6) continue;
                float U(float i, float j) => i + (j - i) * Al(s.h);
                // passages d'homme et pans morts
                for (float x = U(5f, 7f); x < L - 2f; x += U(6.5f, 9f)) trous.Add((x, x + U(0.9f, 1.5f)));
                for (float x = U(2f, 6f); x < L; x += U(6f, 11f)) morts.Add((x, x + U(0.7f, 1.7f)));
                int graine = s.h.Next(); Material[] mats = { mFeuillesHaie, mFeuillesMortes, mCoeurHaie, mBoisSec };
                var go = new GameObject("Haie") { hideFlags = Hide }; go.transform.SetParent(s.g, false); go.transform.SetPositionAndRotation(c.o, c.R);
                Renderer R(bool loin)
                {
                    var mb = new MeshBuilder(4); Haie(mb, L, loin, new System.Random(graine), x => c.Sol(x, 0f), trous, morts); var m = new List<Material>();
                    for (int i = 0, k = 0; k < 4; k++) { if (mb.Sub[i].Count == 0) { mb.Sub.RemoveAt(i); continue; } m.Add(mats[k]); i++; }
                    GameObject o = Forme(loin ? "Haie (loin)" : "Haie (près)", mb, go.transform, c.o, c.R, m.ToArray()); return o.GetComponent<Renderer>();
                }
                var lg = go.AddComponent<LODGroup>(); Renderer pres = R(false), loin = R(true); lg.SetLODs(new[] { new LOD(0.5f, new[] { pres }), new LOD(0.01f, new[] { loin }) }); lg.RecalculateBounds();
                lg.SetLODs(new[] { new LOD(Mathf.Clamp(lg.size * 0.87f / 26f, 0.05f, 0.9f), new[] { pres }), new LOD(Mathf.Clamp(lg.size * 0.87f / 190f, 0.004f, 0.4f), new[] { loin }) });
            }
        }

        // ============================================================ COMPLEXE HELIX
        /// Guérite de contrôle : murets, montants, vitres brisées, comptoir ; l'entrée est derrière (-z).
        static void Guerite(MeshBuilder mb, MeshBuilder d)
        {
            B(mb, BE, 0f, 0f, 0f, 3f, 0.3f, 3f); B(d, 0, 0f, 0f, 0f, 3f, 0.3f, 3f);
            foreach (float x in new[] { -1.15f, 1.15f }) foreach (float z in new[] { -1.15f, 1.15f }) B(mb, AC, x, 1.35f, z, 0.1f, 2.4f, 0.1f);
            foreach (var (x, z, l, p) in new[] { (0f, 1.15f, 2.3f, 0.07f), (-1.15f, 0f, 0.07f, 2.3f), (1.15f, 0f, 0.07f, 2.3f) })
            {
                B(mb, BL, x, 0.65f, z, l, 1f, p); B(d, 0, x, 1.3f, z, l + 0.1f, 2.4f, p + 0.05f); B(mb, RI, x, 0.24f, z, l * 1.01f, 0.18f, p * 1.3f); B(mb, AC, x, 1.18f, z, l, 0.06f, p + 0.06f); B(mb, BL, x, 2.42f, z, l, 0.26f, p);
            }
            // un seul carreau tient encore ; ailleurs, des éclats dans la feuillure
            B(mb, VI, -1.15f, 1.75f, -0.05f, 0.02f, 1.1f, 2f);
            for (int i = 0; i < 6; i++) Bloc(mb, VI, new Vector3(-0.95f + i * 0.38f, 1.26f + 0.05f * (i % 3), 1.15f), new Vector3(0.24f, 0.14f + 0.12f * (i % 2), 0.015f), Quaternion.Euler(0f, 0f, 20f + 37f * i));
            B(mb, TG, 0f, 2.62f, 0.12f, 2.9f, 0.1f, 3.1f); B(mb, RI, 0f, 2.55f, 1.62f, 2.9f, 0.16f, 0.05f); B(d, 0, 0f, 2.62f, 0f, 2.9f, 0.1f, 2.9f);
            B(mb, TG, 0f, 1.02f, 0.85f, 2.1f, 0.05f, 0.55f); B(mb, NO, 0.4f, 1.2f, 0.9f, 0.42f, 0.32f, 0.3f); B(mb, BL, -0.45f, 1.08f, 0.8f, 0.3f, 0.06f, 0.22f);
            Bloc(mb, BL, new Vector3(0.72f, 1.25f, -1.62f), new Vector3(0.8f, 2.1f, 0.05f), Quaternion.Euler(6f, 62f, 0f));
            Tube(mb, AC, new Vector3(0.9f, 2.6f, -0.9f), new Vector3(0.9f, 4.6f, -0.9f), 0.03f, 0.02f, 6);
        }

        /// Barrière levante ; `leve` : angle du bras. Le bras part vers -x.
        static void BarriereLevante(MeshBuilder mb, MeshBuilder d, float leve, bool arrachee)
        {
            B(mb, BE, 0f, 0f, 0f, 0.7f, 0.24f, 0.7f); B(mb, JA, 0f, 0.6f, 0f, 0.42f, 1f, 0.42f); B(mb, RI, 0f, 0.18f, 0f, 0.44f, 0.16f, 0.44f); B(mb, NO, 0f, 0.9f, 0.22f, 0.24f, 0.18f, 0.02f); B(d, 0, 0f, 0.6f, 0f, 0.5f, 1.2f, 0.5f);
            Vector3 o = new Vector3(0f, 1.02f, 0f); Quaternion q = Quaternion.Euler(0f, 0f, -leve); Vector3 V(float x) => o + q * new Vector3(x, 0f, 0f); float L = arrachee ? 1.3f : 5.4f;
            for (int i = 0; i * 0.6f < L; i++) Barre(mb, i % 2 == 0 ? RO : BL, V(-0.2f - i * 0.6f), V(-0.2f - Mathf.Min(L, (i + 1) * 0.6f)), 0.09f);
            Bloc(mb, NO, V(0.35f), new Vector3(0.5f, 0.26f, 0.2f), q);
            if (!arrachee) return;
            // le reste du bras, plié, au bord du fossé
            Vector3 a = new Vector3(0.8f, 0.07f, 1.1f), b = new Vector3(1.5f, 0.12f, 3.2f), c = new Vector3(2.7f, 0.3f, 4.3f);
            foreach (var (u, v) in new[] { (a, b), (b, c) }) { int n = Mathf.RoundToInt((v - u).magnitude / 0.6f); for (int i = 0; i < n; i++) Barre(mb, i % 2 == 0 ? BL : RO, Vector3.Lerp(u, v, i / (float)n), Vector3.Lerp(u, v, (i + 1f) / n), 0.09f); }
        }

        /// Support du grand panneau : deux poteaux, cadre rouillé, bandeau d'interdiction peint à la main ; face vers +z.
        static void SupportPanneau(MeshBuilder mb, MeshBuilder d)
        {
            foreach (float s in new[] { -1f, 1f }) { Tube(mb, AC, new Vector3(s * 1.95f, -0.6f, 0f), new Vector3(s * 1.95f, 3.75f, 0f), 0.07f, 0.07f, 9); B(mb, BE, s * 1.95f, 0.02f, 0f, 0.5f, 0.22f, 0.5f); B(d, 0, s * 1.95f, 1.8f, 0f, 0.2f, 3.8f, 0.2f); Tube(mb, RI, new Vector3(s * 1.95f, 0.1f, 0f), new Vector3(s * 1.95f, 0.75f, 0f), 0.074f, 0.073f, 9); }
            B(mb, RI, 0f, 2.75f, 0.06f, 4.5f, 1.78f, 0.07f); B(mb, JA, 0f, 1.45f, 0.08f, 3.6f, 0.62f, 0.05f); Ecrire(mb, NO, "ACCÈS INTERDIT", new Vector3(0f, 1.43f, 0.112f), 0.27f, Quaternion.identity);
            for (int i = 0; i < 7; i++) { float x = -2f + 0.63f * i, l = 0.25f + 0.5f * Hach(i, 3f); B(mb, RI, x, 3.6f - l / 2f, 0.118f, 0.05f + 0.07f * Hach(i, 8f), l, 0.004f); }
            Bloc(mb, RI, new Vector3(1.7f, 2.1f, 0.13f), new Vector3(0.7f, 0.5f, 0.01f), Quaternion.Euler(0f, 0f, 24f));
        }

        /// Sas de décontamination : tunnel de toile sur arceaux, rampes de douche, caillebotis, bacs. On le traverse selon z.
        static void SasToile(MeshBuilder mb, MeshBuilder d, System.Func<float, float, float> G)
        {
            const float L = 8.4f, W = 1.75f, H = 2.65f; float yb = G(0f, 0f);
            Vector3 A(float a, float z) { float t = Mathf.PI * a; return new Vector3(-Mathf.Cos(t) * W, yb + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 0.55f) * H, z); }
            for (int i = 0; i <= 5; i++) { float z = -L / 2f + L * i / 5f; for (int k = 0; k < 12; k++) Barre(mb, AC, A(k / 12f, z), A((k + 1) / 12f, z), 0.05f); foreach (float x in new[] { -W, W }) B(mb, BE, x, G(x, z) + 0.05f, z, 0.35f, 0.2f, 0.35f); }
            // toile intacte sur trois travées, déchirée sur la quatrième, arrachée sur la dernière
            float zt = -L / 2f + L * 0.6f; Toile(mb, TL, (u, v) => { Vector3 p = A(u * 0.985f + 0.0075f, Mathf.Lerp(-L / 2f - 0.1f, zt, v)); p += (p - new Vector3(0f, yb + 1.1f, p.z)).normalized * (0.05f - 0.07f * Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3f))); return p; }, 14, 12);
            Toile(mb, TL, (u, v) => { float z = Mathf.Lerp(zt, zt + L * (0.2f + 0.05f * Mathf.Sin(u * 17f)), v); Vector3 p = A(u * 0.62f + 0.01f, z); return p + (p - new Vector3(0f, yb + 1.1f, p.z)).normalized * 0.04f + Vector3.down * 0.25f * v * Mathf.Sin(u * 9f); }, 10, 5);
            Toile(mb, TL, (u, v) => new Vector3(W * 0.95f + 0.5f * v + 0.12f * Mathf.Sin(u * 11f), yb + Mathf.Lerp(1.5f, 0.04f, Mathf.Sqrt(v)), Mathf.Lerp(zt + 0.1f, L / 2f - 0.3f, u)), 8, 5);
            // caillebotis, rampes de douche, tuyau d'alimentation, égouttures
            for (int i = 0; i < 26; i++) { float z = -L / 2f + 0.3f + i * 0.31f; BP(mb, BO, 0f, G(0f, z) + 0.07f, z, 1.5f, 0.05f, 0.2f); }
            foreach (float z in new[] { -2.3f, 0f }) { for (int k = 1; k < 11; k++) Tube(mb, TG, A(k / 12f, z) * 0.94f + Vector3.up * yb * 0.06f, A((k + 1) / 12f, z) * 0.94f + Vector3.up * yb * 0.06f, 0.028f, 0.028f, 6); for (int k = 2; k < 11; k += 2) { Vector3 p = A(k / 12f, z) * 0.93f + Vector3.up * yb * 0.07f; Tube(mb, RI, p, p + (new Vector3(0f, yb + 1f, z) - p).normalized * 0.12f, 0.02f, 0.045f, 7); } }
            Cable(mb, NO, new Vector3(W + 0.1f, G(W, -2.3f) + 0.5f, -2.3f), new Vector3(W + 0.6f, G(W + 0.6f, -4f) + 0.05f, -4f), 0.15f, 0.05f);
            // lanières de plastique à l'entrée, panneau
            for (int i = 0; i < 7; i++) if (i != 3 && i != 4) Bloc(mb, BL, new Vector3(-1.05f + i * 0.35f, yb + 1.35f, -L / 2f + 0.05f), new Vector3(0.3f, 1.9f - 0.25f * (i % 3), 0.012f), Quaternion.Euler(4f * (i % 2), 6f * i - 18f, 0f));
            B(mb, JA, 0f, yb + H + 0.32f, -L / 2f - 0.06f, 2.9f, 0.5f, 0.04f); Ecrire(mb, NO, "DÉCONTAMINATION".Replace('É', 'E'), new Vector3(0f, yb + H + 0.32f, -L / 2f - 0.09f), 0.22f, Quaternion.Euler(0f, 180f, 0f));
            foreach (float x in new[] { -W, W }) B(d, 0, x, yb + 1f, x < 0f ? 0f : -1.6f, 0.2f, 2f, x < 0f ? L : L * 0.6f);
        }

        /// Groupes électrogènes sur dalle : deux capotages, échappements, réservoir en berceau, armoire ; le second a brûlé.
        static void Groupes(MeshBuilder mb, MeshBuilder d, System.Func<float, float, float> G)
        {
            B(mb, BE, 0f, 0.02f, 0f, 9.4f, 0.4f, 4.6f, 3f); B(d, 0, 0f, 0.02f, 0f, 9.4f, 0.4f, 4.6f); const float y = 0.22f;
            for (int i = 0; i < 2; i++)
            {
                float x = -2.7f + i * 3.6f; bool brule = i == 1; int c = brule ? RI : VE;
                B(mb, NO, x, y + 0.12f, 0.2f, 2.9f, 0.24f, 1.3f); B(mb, c, x, y + 1.02f, 0.2f, 2.8f, 1.56f, 1.24f); B(mb, brule ? NO : TG, x, y + 1.84f, 0.2f, 2.9f, 0.08f, 1.34f); B(d, 0, x, y + 0.95f, 0.2f, 2.9f, 1.9f, 1.34f);
                for (int k = 0; k < 9; k++) { Bloc(mb, NO, new Vector3(x - 1.41f, y + 0.6f + k * 0.1f, 0.2f), new Vector3(0.03f, 0.05f, 0.9f), Quaternion.Euler(0f, 0f, 30f)); Bloc(mb, NO, new Vector3(x + 0.75f, y + 0.6f + k * 0.1f, 0.83f), new Vector3(0.9f, 0.05f, 0.03f), Quaternion.Euler(-30f, 0f, 0f)); }
                Tube(mb, RI, new Vector3(x + 0.9f, y + 1.8f, 0f), new Vector3(x + 0.9f, y + 2.7f, 0f), 0.09f, 0.09f, 10); Bloc(mb, RI, new Vector3(x + 0.9f, y + 2.76f, 0.06f), new Vector3(0.24f, 0.02f, 0.24f), Quaternion.Euler(-35f, 0f, 0f));
                if (!brule) { B(mb, AC, x - 0.75f, y + 1.1f, 0.84f, 0.9f, 1.1f, 0.03f); B(mb, NO, x - 0.75f, y + 1.35f, 0.862f, 0.6f, 0.4f, 0.02f); for (int k = 0; k < 3; k++) B(mb, k == 0 ? RO : k == 1 ? JA : VE, x - 0.95f + k * 0.2f, y + 0.98f, 0.866f, 0.06f, 0.06f, 0.03f); }
                else
                {
                    // capot béant, bloc moteur noirci, porte arrachée au sol
                    B(mb, NO, x - 0.7f, y + 1.05f, 0.83f, 1.1f, 1.2f, 0.02f); Tube(mb, RI, new Vector3(x - 1.05f, y + 0.85f, 0.8f), new Vector3(x - 0.4f, y + 0.85f, 0.8f), 0.2f, 0.2f, 12, 1f, true); for (int k = 0; k < 4; k++) B(mb, AC, x - 1.02f + k * 0.2f, y + 1.14f, 0.86f, 0.1f, 0.22f, 0.1f);
                    Bloc(mb, RI, new Vector3(x - 0.9f, y + 0.1f, 1.62f), new Vector3(1.1f, 0.05f, 1.15f), Quaternion.Euler(-7f, 24f, 0f)); for (int k = 0; k < 9; k++) { float a = k * 2.4f, r = 0.3f + 0.13f * k; Tube(mb, k % 2 == 0 ? NO : BI, new Vector3(x - 0.6f + Mathf.Cos(a) * r, y + 0.003f + k * 0.0006f, 1.2f + Mathf.Sin(a) * r * 0.5f), new Vector3(x - 0.6f + Mathf.Cos(a) * r, y + 0.006f + k * 0.0006f, 1.2f + Mathf.Sin(a) * r * 0.5f), 0.5f, 0.42f, 12, 1f, true); }
                }
            }
            // réservoir en berceau et sa tuyauterie
            Tube(mb, BL, new Vector3(3.6f, y + 1.15f, -1.5f), new Vector3(3.6f, y + 1.15f, 1.5f), 0.62f, 0.62f, 20, 2f, true); foreach (float z in new[] { -1f, 1f }) { B(mb, AC, 3.6f, y + 0.3f, z, 1.1f, 0.6f, 0.14f); Tube(mb, RI, new Vector3(3.6f, y + 1.15f, z - 0.04f), new Vector3(3.6f, y + 1.15f, z + 0.04f), 0.635f, 0.635f, 20); } B(d, 0, 3.6f, y + 0.9f, 0f, 1.3f, 1.8f, 3f);
            for (int k = 0; k < 4; k++) Bloc(mb, RI, new Vector3(3.6f - 0.6f, y + 1f - 0.05f * k, -1.2f + 0.8f * k), new Vector3(0.05f, 0.5f, 0.12f), Quaternion.Euler(0f, 0f, 8f));
            foreach (var (a, b) in new[] { (new Vector3(3.6f, y + 0.55f, 1.62f), new Vector3(3.6f, y + 0.08f, 1.62f)), (new Vector3(3.6f, y + 0.08f, 1.62f), new Vector3(-3.4f, y + 0.08f, 1.62f)), (new Vector3(-3.4f, y + 0.08f, 1.62f), new Vector3(-3.4f, y + 0.5f, 0.85f)) }) Tube(mb, JA, a, b, 0.04f, 0.04f, 7);
            // armoire de couplage, câbles jetés vers le bâtiment
            B(mb, TG, -4.35f, y + 0.95f, -1.2f, 0.5f, 1.9f, 1.1f); B(mb, JA, -4.35f + 0.255f, y + 1.35f, -1.2f, 0.01f, 0.26f, 0.26f); B(d, 0, -4.35f, y + 0.95f, -1.2f, 0.5f, 1.9f, 1.1f);
            for (int i = 0; i < 3; i++) { Vector3 a = new Vector3(-4.35f, y + 0.3f, -1.5f + 0.25f * i), b = new Vector3(-4f + 0.5f * i, 0f, -3.1f - 0.4f * i); b.y = G(b.x, b.z) + 0.04f; Cable(mb, NO, a, b, 0.12f, 0.06f, 6); Vector3 e = new Vector3(b.x + 1.2f, 0f, b.z - 1.3f); e.y = G(e.x, e.z) + 0.04f; Fil(mb, NO, b, e, 0.06f); }
            // garde-corps sur l'arrière, plots de fermeture
            Lisses(mb, d, JA, new Vector3(-4.4f, y, -2.15f), new Vector3(4.4f, y, -2.15f), 2.2f);
        }

        /// Façade soufflée de l'intérieur : trou noir aux bords déchiquetés, fers tordus, panneaux pliés, éventail de gravats. Mur dans le plan z = 0, dehors vers +z.
        static void Breche(MeshBuilder mb, MeshBuilder d, System.Random h, System.Func<float, float, float> G)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble(); const int N = 16; const float cy = 1.75f, zf = 0.2f; float y0 = G(0f, 0.3f);
            var r = new float[N]; for (int i = 0; i < N; i++) r[i] = U(1.55f, 2.5f); Vector3 P(int i, float k, float z) { float a = (i % N) * 2f * Mathf.PI / N; return new Vector3(Mathf.Cos(a) * r[i % N] * 1.25f * k, y0 + Mathf.Max(-0.1f, cy + Mathf.Sin(a) * r[i % N] * k), z); }
            for (int i = 0; i < N; i++)
            {
                mb.Quad(NO, new Vector3(0f, y0 + cy, zf), P(i, 1f, zf), (P(i, 1f, zf) + P(i + 1, 1f, zf)) / 2f, P(i + 1, 1f, zf), Vector3.forward);
                // lèvre de béton : morceaux restés accrochés, tournés vers l'extérieur
                for (int k = 0; k < 5; k++) { float t = (k + U(0f, 1f)) / 5f; Vector3 p = Vector3.Lerp(P(i, U(0.9f, 1.08f), zf), P(i + 1, U(0.9f, 1.08f), zf), t); if (p.y < y0 + 0.1f) continue; Bloc(mb, BE, p + Vector3.forward * U(-0.02f, 0.1f), new Vector3(U(0.2f, 0.6f), U(0.14f, 0.36f), U(0.1f, 0.24f)), Quaternion.Euler(U(-25f, 25f), U(-25f, 25f), U(0f, 360f)), 1.5f); }
                // fers à béton
                if (i % 2 == 0) { Vector3 p = P(i, 1f, zf), q = p + new Vector3(-p.x * 0.18f, (cy + y0 - p.y) * 0.25f, U(0.4f, 0.8f)), e = q + new Vector3(U(-0.3f, 0.3f), U(-0.5f, 0.1f), U(0.15f, 0.45f)); if (p.y > y0 + 0.2f) { Tube(mb, RI, p, q, 0.014f, 0.013f, 5); Tube(mb, RI, q, e, 0.013f, 0.011f, 5); } }
            }
            // ce qui pend du trou : gaines crevées, faisceaux de câbles, ferraillage du plancher
            foreach (var (x, y, l, ra, m) in new[] { (-0.9f, 2.7f, 0.9f, 0.17f, TG), (0.35f, 2.95f, 1.25f, 0.2f, TG), (1.2f, 1.1f, 0.6f, 0.09f, RI) }) { Vector3 p = new Vector3(x, y0 + y, zf - 0.05f), q = p + new Vector3(0.1f * x, -0.16f * l, l * 0.6f), e = q + new Vector3(0.05f, -0.34f * l, l * 0.3f); Tube(mb, m, p, q, ra, ra, 11); Tube(mb, m, q, e, ra, ra * 0.92f, 11); Tube(mb, NO, e, e + (e - q).normalized * 0.005f, ra * 0.86f, ra * 0.86f, 11, 1f, true); Tube(mb, RI, q + (p - q) * 0.1f, q + (p - q) * 0.02f, ra * 1.12f, ra * 1.12f, 11); }
            for (int i = 0; i < 9; i++) { float x = -1.5f + 0.36f * i; Vector3 p = new Vector3(x, y0 + 3.05f - 0.12f * Mathf.Abs(i - 4), zf), q = p + new Vector3(U(-0.2f, 0.2f), -U(0.5f, 1.5f), U(0.12f, 0.45f)); Cable(mb, i % 4 == 1 ? JA : i % 4 == 3 ? RO : NO, p, q, 0.1f, 0.025f, 4); }
            foreach (float y in new[] { 0.35f, 0.62f }) for (int i = 0; i < 7; i++) Tube(mb, RI, new Vector3(-1.4f + 0.45f * i, y0 + y, zf), new Vector3(-1.5f + 0.47f * i + U(-0.1f, 0.1f), y0 + y - U(0.02f, 0.2f), zf + U(0.3f, 0.75f)), 0.014f, 0.012f, 5);
            // panneaux de bardage pliés, éclats
            foreach (var (x, y, rx, ry, rz) in new[] { (-2.5f, 3.1f, -22f, 28f, 14f), (2.4f, 3.4f, -34f, -20f, -9f), (0.7f, 4.35f, -58f, 4f, 5f) }) { Quaternion q = Quaternion.Euler(rx, ry, rz); Bloc(mb, BL, new Vector3(x, y0 + y, zf + 0.42f), new Vector3(1.5f, 1.3f, 0.05f), q); Bloc(mb, RI, new Vector3(x, y0 + y, zf + 0.42f) + q * new Vector3(0f, -0.62f, 0f), new Vector3(1.5f, 0.12f, 0.07f), q); }
            foreach (var (x, z, a) in new[] { (-3.1f, 3.6f, 25f), (2.6f, 4.4f, 130f) }) Bloc(mb, BL, new Vector3(x, G(x, z) + 0.16f, z), new Vector3(1.9f, 0.05f, 1.2f), Quaternion.Euler(9f, a, 5f));
            // gravats : gros au pied, menus au loin
            for (int i = 0; i < 46; i++)
            {
                float t = Mathf.Pow(U(0f, 1f), 1.5f), a = U(-62f, 62f) * Mathf.Deg2Rad, R = 0.5f + 5f * t, x = Mathf.Sin(a) * R, z = 0.35f + Mathf.Cos(a) * R, k = Mathf.Lerp(0.75f, 0.14f, t) * U(0.6f, 1.2f); Vector3 p = new Vector3(x, G(x, z) + k * 0.2f, z), s = new Vector3(k, k * U(0.45f, 0.8f), k * U(0.6f, 1f)); Quaternion q = Quaternion.Euler(U(-30f, 30f), U(0f, 360f), U(-30f, 30f));
                Bloc(mb, i % 7 == 3 ? NO : i % 9 == 4 ? RI : BE, p, s, q, 1.5f); if (k > 0.42f) Bloc(d, 0, p, s, q);
            }
            foreach (var (x, z, a) in new[] { (-1.3f, 1.7f, 40f), (0.9f, 2.5f, -25f) }) { Vector3 p = new Vector3(x, G(x, z) + 0.2f, z); Quaternion q = Quaternion.Euler(12f, a, 8f); Bloc(mb, BE, p, new Vector3(1.5f, 0.28f, 1f), q, 1.5f); Bloc(d, 0, p, new Vector3(1.5f, 0.28f, 1f), q); for (int k = 0; k < 4; k++) Tube(mb, RI, p + q * new Vector3(0.7f, 0f, -0.36f + 0.24f * k), p + q * new Vector3(1.15f + 0.1f * k, 0.1f * k, -0.36f + 0.26f * k), 0.013f, 0.012f, 5); }
            // ruban de chantier, rompu devant
            Vector3[] pi = { new Vector3(-4f, 0f, 1f), new Vector3(-3.7f, 0f, 5.6f), new Vector3(-0.9f, 0f, 6.9f), new Vector3(3.9f, 0f, 5.5f), new Vector3(4.1f, 0f, 1f) };
            for (int i = 0; i < pi.Length; i++) { pi[i].y = G(pi[i].x, pi[i].z); Tube(mb, AC, pi[i] + Vector3.down * 0.3f, pi[i] + new Vector3(0.05f * (i % 3), 1.1f, 0.06f * (i % 2)), 0.025f, 0.025f, 6); }
            for (int i = 0; i + 1 < pi.Length; i++) if (i != 2) for (int k = 0; k < 8; k++) { float t0 = k / 8f, t1 = (k + 1) / 8f; Vector3 S(float t) => Vector3.Lerp(pi[i], pi[i + 1], t) + Vector3.up * (1f - 0.5f * t * (1f - t)); Vector3 u = S(t0), v = S(t1), n = Vector3.Cross(v - u, Vector3.up).normalized; foreach (float e in new[] { -1f, 1f }) mb.Quad(k % 2 == 0 ? RO : BL, u, v, v + Vector3.up * 0.07f, u + Vector3.up * 0.07f, n * e); }
        }

        /// Boudin de barbelés posé au sol de a à b.
        static void Boudin(MeshBuilder mb, Vector3 a, Vector3 b, float r = 0.42f)
        {
            Vector3 d = b - a; float L = d.magnitude; d /= L; Vector3 u = Vector3.Cross(d, Vector3.up).normalized; int n = Mathf.RoundToInt(L * 2.6f * 9f); Vector3 av = default;
            for (int i = 0; i <= n; i++) { float t = i / (float)n, w = i * 2f * Mathf.PI / 9f; Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * (r + Mathf.Sin(w) * r) + u * Mathf.Cos(w) * r * (1f + 0.15f * Mathf.Sin(i * 0.37f)); if (i > 0) Fil(mb, i % 2 == 0 ? AC : RI, av, p, 0.022f); av = p; }
        }

        /// Nappe de tuyaux sur une façade (plan z = 0, dehors vers +z), avec coudes, colliers, vannes et une fuite.
        static void Nappe(MeshBuilder mb, float L, float bas, float haut)
        {
            float x0 = -L / 2f + 0.8f, x1 = L / 2f - 0.8f; int[] m = { TG, JA, RI };
            for (int i = 0; i < 3; i++)
            {
                float y = haut - i * 0.42f, r = i == 0 ? 0.15f : 0.095f, z = 0.42f + 0.05f * i, xa = x0 + i * 0.5f, xb = x1 - i * 0.6f; int c = m[i];
                Tube(mb, c, new Vector3(xa - r, y, z), new Vector3(xb + r, y, z), r, r, 12, 2f, true); Tube(mb, c, new Vector3(xa, y + r, z), new Vector3(xa, bas - 0.4f, z), r, r, 12, 2f, true); Tube(mb, c, new Vector3(xb, y - r, z), new Vector3(xb, haut + 1.1f + r, z), r, r, 12, 2f, true); Tube(mb, c, new Vector3(xb, haut + 1.1f, z + r), new Vector3(xb, haut + 1.1f, -1.4f), r, r, 12, 2f, true);
                for (int k = 0; k <= 4; k++) { float x = Mathf.Lerp(xa, xb, (k + 0.5f) / 5f); Tube(mb, AC, new Vector3(x - 0.05f, y, z), new Vector3(x + 0.05f, y, z), r * 1.35f, r * 1.35f, 12, 2f, true); }
                Tube(mb, RO, new Vector3(xa, bas + 1.35f + 0.3f * i, z + r), new Vector3(xa, bas + 1.35f + 0.3f * i, z + r + 0.16f), 0.02f, 0.02f, 6); for (int k = 0; k < 8; k++) { Quaternion q = Quaternion.Euler(0f, 0f, 45f * k), q2 = Quaternion.Euler(0f, 0f, 45f * (k + 1)); Vector3 o = new Vector3(xa, bas + 1.35f + 0.3f * i, z + r + 0.16f); Barre(mb, RO, o + q * Vector3.up * 0.13f, o + q2 * Vector3.up * 0.13f, 0.022f); if (k % 2 == 0) Barre(mb, RO, o, o + q * Vector3.up * 0.13f, 0.016f); }
            }
            for (float x = x0 + 1.6f; x < x1 - 1f; x += 2.9f) { B(mb, AC, x, haut - 0.45f, 0.2f, 0.09f, 1.35f, 0.12f); foreach (float y in new[] { haut - 0.2f, haut - 0.6f, haut - 1.02f }) B(mb, AC, x, y - 0.12f, 0.36f, 0.09f, 0.05f, 0.44f); }
            for (int i = 0; i < 5; i++) B(mb, RI, x0 + 3.1f + 0.13f * i, haut - 1.9f - 0.2f * (i % 3), 0.15f, 0.1f, 1.3f + 0.4f * (i % 3), 0.006f);
        }

        void Helix3(Site s)
        {
            Transform t = s.g.Find("Bunker"); if (t == null || !t.TryGetComponent(out MeshRenderer mr)) return; Bounds b = mr.bounds; Vector3 o = s.p.position; float sol = b.min.y + 0.8f; int lampes = 0;
            void Lampe(Vector3 v, float f, float portee) { if (lampes++ < 1) Eclairer(v, f, portee, s.g); }
            // --- contrôle d'accès au passage de la route
            if (Entree(s.p, s.p.radius * 1.02f, out Cadre e))
            {
                float cote = 0f;
                foreach (float f in new[] { 1f, -1f })
                    for (float z = 0f; z > -14f && cote == 0f; z -= 3.5f)
                        for (float x = 6f; x < 9f && cote == 0f; x += 1f)
                            if (Poser(s, e, f * x, z, 0f, 3.4f, 3.6f, 3f, out Cadre k)) { var mb = Dessin(); var d = Dur(); Guerite(mb, d); Fini("Guérite de contrôle", mb, d, s.g, k.o, k.R); cote = f; }
                bool panneau = false;
                foreach (var (x, z) in new[] { (6.8f, 7f), (-6.8f, 7f), (7.6f, 12f), (-7.6f, 12f), (8f, 3f), (-8f, 3f) })
                {
                    if (panneau || !Poser(s, e, x, z, x > 0f ? -16f : 16f, 4.8f, 1f, 4f, out Cadre k)) continue; panneau = true;
                    var mb = Dessin(); var d = Dur(); SupportPanneau(mb, d); Fini("Panneau du complexe", mb, d, s.g, k.o, k.R);
                    var f = new MeshBuilder(1); Vector3 P(float u, float v) => new Vector3(-u * 2.18f, 2.75f + v * 0.825f, 0.105f); f.Quad(0, P(-1f, -1f), P(1f, -1f), P(1f, 1f), P(-1f, 1f), Vector3.forward);
                    if (mEnseigneHelix != null) Forme("Enseigne Helix usée", f, s.g, k.o, k.R, new[] { mEnseigneHelix });
                }
                foreach (float f in new[] { -1f, 1f })
                {
                    if (Poser(s, e, f * 4.9f, 2.6f, f < 0f ? 180f : 0f, 1f, 1f, 1.2f, out Cadre k, 4f)) { var mb = Dessin(); var d = Dur(); BarriereLevante(mb, d, f == cote ? 68f : 0f, f != cote); Fini("Barrière levante", mb, d, s.g, k.o, k.R); }
                    // barrage : blocs de béton et sacs de sable en épi, sur les bas-côtés seulement
                    foreach (var (x, z, a) in new[] { (5f, 9.5f, 62f), (6.9f, 10.6f, 78f), (5.2f, -6f, 118f) }) { Vector3 v = e.V(f * x, 0f, z); if (Vide(new Vector3(v.x, HeightAt(v.x, v.z), v.z), new Vector3(2.2f, 1.2f, 1.2f), e.lacet + f * a)) AuTerrain((int)(z + x) % 2 == 0 ? "concrete_road_barrier" : "concrete_road_barrier_02", v.x, v.z, e.lacet + f * a, s.g); }
                    if (Poser(s, e, f * 7.6f, 16.5f, f * 20f, 2.4f, 1f, 1.1f, out Cadre q, 4.6f)) Sandbags(q.o.x, q.o.z, q.lacet, s.g);
                }
                if (Poser(s, e, -cote * 8.4f, 17f, 24f, 2.6f, 5f, 1.8f, out Cadre w, 5.2f)) AuTerrain("sf_epave_suv", w.o.x, w.o.z, w.lacet, s.g, true);
                // le couloir d'entrée est dégagé : on voit le complexe depuis la route
                Vector3 m = e.V(0f, 0f, 16f); coupes.Add((new Vector2(m.x, m.z), e.lacet, 20f, 36f));
            }
            // --- façade éventrée : la face où il reste le plus de place
            int soufflee = -1; Cadre br = default; var faces = new[] { (new Vector3(-1f, 0f, 0f), -90f, b.extents.x, b.extents.z), (new Vector3(1f, 0f, 0f), 90f, b.extents.x, b.extents.z), (new Vector3(0f, 0f, 1f), 0f, b.extents.z, b.extents.x) };
            for (int i = 0; i < 3 && soufflee < 0; i++)
            {
                var (n, lacet, ep, dl) = faces[i]; Quaternion q = Quaternion.Euler(0f, lacet, 0f);
                foreach (float dx in new[] { 0f, 3f, -3f, 5f, -5f })
                {
                    if (Mathf.Abs(dx) > dl - 3.5f) continue; Vector3 v = new Vector3(b.center.x, sol, b.center.z) + n * (ep + 0.35f) + q * new Vector3(dx, 0f, 0f), c = v + n * 3.7f;
                    if (!Convient(s, c.x, c.z, 7.4f, 6.4f, 2.4f, lacet, 1.2f, 4.7f, s.p.radius * 1.6f, out _)) continue;
                    s.pris.Add((new Vector2(c.x, c.z), lacet, 8f, 6.6f)); Emprise(c, q, 8f, 6.6f); soufflee = i; v -= n * 0.35f; v.y = HeightAt(v.x, v.z); br = new Cadre(this, v, lacet); break;
                }
            }
            if (soufflee >= 0)
            {
                var mb = Dessin(); var d = Dur(); Cadre c = br; Breche(mb, d, s.h, (x, z) => c.Sol(x, z)); Fini("Façade soufflée", mb, d, s.g, c.o, c.R);
                Decal(dTache, s.g, c.V(0f, c.Sol(0f, 2.6f) + 0.2f, 2.6f), Vector3.up, new Vector3(7.5f, 6.5f, 1.4f), 1f, 90f, c.R * Vector3.forward);
                Decal(dTache, s.g, c.V(0f, 3.6f, 0.3f), c.R * Vector3.forward, new Vector3(6.5f, 5.5f, 0.9f), 1f, 110f);
                foreach (var (id, x, z, a) in new[] { ("Barrel_01", 2.9f, 1.3f, 0f), ("wheelchair_01", -2.6f, 4.9f, 130f), ("medical_box", 0.2f, 4.6f, 40f), ("Barrel_02", -3.2f, 2.2f, 60f), ("metal_office_desk", 2.4f, 3.2f, 200f) }) Ici(s, c, id, x, z, a);
                var go = new GameObject("Alarme") { hideFlags = Hide }; go.transform.SetParent(s.g, false); go.transform.position = c.V(0.4f, 2.1f, 0.75f); Lights.Point(go, new Color(1f, 0.13f, 0.07f), 900f, 9f, shadows: false).gameObject.AddComponent<Blink>();
            }
            // --- tuyauterie sur une façade libre
            { int i = soufflee == 1 ? 0 : 1; var (n, lacet, ep, dl) = faces[i]; var mb = Dessin(); Nappe(mb, dl * 2f, 0.1f, 5.7f); Vector3 v = new Vector3(b.center.x, sol, b.center.z) + n * (ep + 0.05f); Fin("Tuyauterie", mb, s.g, v, Quaternion.Euler(0f, lacet, 0f), false); }
            // --- groupes électrogènes derrière ou sur le côté, sas de toile dans l'axe de l'entrée
            Vector3 dq = b.center - o;
            foreach (var (x, z) in new[] { (dq.x + b.extents.x + 7f, dq.z + 4f), (dq.x, dq.z + b.extents.z + 6f), (dq.x - b.extents.x - 7f, dq.z + 4f) })
                if (Loger(s, 9.8f, 5f, 3.2f, x, z, out Cadre c, float.NaN, 7f, 0.9f)) { var mb = Dessin(); var d = Dur(); Groupes(mb, d, (u, v) => c.Sol(u, v)); Fini("Groupes électrogènes", mb, d, s.g, c.o, c.R); Ici(s, c, "metal_jerrycan", 2.2f, 1.9f, 20f); Ici(s, c, "Barrel_02", 4.9f, 1.4f, 0f); Lampe(c.V(-1.2f, 3.1f, 2.2f), 500f, 13f); break; }
            float xp = dq.x - 6f, zp = dq.z - b.extents.z;
            for (float r = 8.5f; r < 17f; r += 1.5f)
            {
                var axe = new Cadre(this, new Vector3(o.x + xp, HeightAt(o.x + xp, o.z + zp - r), o.z + zp - r), 0f); if (!Poser(s, axe, 0f, 0f, 0f, 4.4f, 9f, 3.2f, out Cadre c, 4.7f, 0.7f)) continue;
                var mb = Dessin(); var d = Dur(); SasToile(mb, d, (u, v) => c.Sol(u, v)); Fini("Sas de décontamination", mb, d, s.g, c.o, c.R); Ici(s, c, "plastic_container", 2.6f, -2.6f, 80f); Ici(s, c, "trashbag", 2.7f, 0.4f, 0f); Ici(s, c, "WetFloorSign_01", 0.9f, -5.2f, 200f); Ici(s, c, "Barrel_01", -2.6f, 3.2f, 0f); break;
            }
            // --- barrage devant l'entrée : le passage du milieu reste ouvert
            foreach (float f in new[] { -1f, 1f })
            {
                var axe = new Cadre(this, new Vector3(o.x + xp, o.y, o.z + zp - 6f), 0f); if (!Poser(s, axe, f * 6.6f, 0f, f * 14f, 6f, 1.6f, 1.2f, out Cadre c, 4.3f)) continue;
                var mb = Dessin(); Vector3 V(float x) => new Vector3(x, c.Sol(x, -0.4f), -0.4f); Boudin(mb, V(-2.9f), V(0f)); Boudin(mb, V(0f), V(2.9f)); Fin("Barbelés", mb, s.g, c.o, c.R, false);
                foreach (float x in new[] { -1.9f, 0f, 1.9f }) { Vector3 v = c.V(x, 0f, 0.45f); Sandbags(v.x, v.z, c.lacet, s.g); }
            }
        }

        // ============================================================ CARGO ÉCHOUÉ (repère du navire : +z vers le large, pont à y = 7)
        /// Vraie étrave à la place du bloc : bordés galbés, pavois, brèche du pavois côté passerelle. Matières : 0 coque, 1 pont, 2 rouille.
        static void Etrave(MeshBuilder mb, float cote)
        {
            float[] zs = { -36f, -37.4f, -39.4f, -41f, -42.6f, -44f, -45.4f, -46.7f, -47.6f, -48f }, ys = { -3f, -0.4f, 1.9f, 4.4f, 7.05f, 8.15f };
            Vector3 P(float e, int i, int j) { float y = ys[j], t = (-36f - zs[i]) / 12f, bas = Mathf.Clamp01((7.05f - y) / 10f), w = 7.02f * Mathf.Pow(1f - Mathf.Pow(t, 2.1f), 0.72f) * (1f - 0.42f * bas * t); return new Vector3(e * w, y, -36f - t * (12f - bas * 3.6f + (j == 5 ? 0.35f : 0f))); }
            foreach (float e in new[] { -1f, 1f })
                for (int i = 0; i + 1 < zs.Length; i++)
                    for (int j = 0; j + 1 < ys.Length; j++)
                    {
                        if (j == 4 && i == 1 && e == cote) continue; Vector3 a = P(e, i, j), b = P(e, i + 1, j), c = P(e, i + 1, j + 1), d = P(e, i, j + 1);
                        Vector3 N(int u, int v) { Vector3 n = Vector3.Cross(P(e, Mathf.Min(u + 1, zs.Length - 1), v) - P(e, Mathf.Max(u - 1, 0), v), P(e, u, Mathf.Min(v + 1, 4)) - P(e, u, Mathf.Max(Mathf.Min(v, 4) - 1, 0))).normalized; return n.x * e < 0f ? -n : n; }
                        Vector2 U(Vector3 v) => new Vector2(v.z, v.y) / 2f; int m = j == 0 || (j == 1 && (i * 7 + (e > 0f ? 3 : 0)) % 4 != 0) ? 2 : 0;
                        Lisse(mb, m, a, b, c, d, N(i, j), N(i + 1, j), N(i + 1, j + 1), N(i, j + 1), U(a), U(b), U(c), U(d));
                        if (j == 4) { Lisse(mb, 0, a, b, c, d, -N(i, j), -N(i + 1, j), -N(i + 1, j + 1), -N(i, j + 1), U(a), U(b), U(c), U(d)); Barre(mb, 2, d, c, 0.12f); }
                    }
            for (int i = 0; i + 1 < zs.Length; i++) { Vector3 a = P(-1f, i, 4), b = P(1f, i, 4), c = P(1f, i + 1, 4), d = P(-1f, i + 1, 4); mb.Quad(1, a, b, c, d, Vector3.up, new Vector2(a.x, a.z) / 2f, new Vector2(b.x, b.z) / 2f, new Vector2(c.x, c.z) / 2f, new Vector2(d.x, d.z) / 2f); }
        }

        /// Treuil de pont : bâti, tambour et câble, joues, moteur, frein. L'axe suit x.
        static void Treuil(MeshBuilder mb, MeshBuilder d, Vector3 c, float lacet)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f); Vector3 V(float x, float y, float z) => c + q * new Vector3(x, y, z);
            Bloc(mb, AC, V(0f, 0.1f, 0f), new Vector3(2.3f, 0.2f, 1.3f), q); foreach (float x in new[] { -0.75f, 0.45f }) { Bloc(mb, VE, V(x, 0.5f, 0f), new Vector3(0.12f, 0.8f, 0.7f), q); Tube(mb, RI, V(x + (x < 0f ? 0.14f : -0.14f), 0.62f, 0f), V(x + (x < 0f ? 0.19f : -0.19f), 0.62f, 0f), 0.52f, 0.52f, 18, 2f, true); }
            Tube(mb, NO, V(-0.56f, 0.62f, 0f), V(0.26f, 0.62f, 0f), 0.36f, 0.36f, 16); for (int k = 0; k < 9; k++) Tube(mb, RI, V(-0.54f + k * 0.09f, 0.62f, 0f), V(-0.5f + k * 0.09f, 0.62f, 0f), 0.385f, 0.385f, 14);
            Bloc(mb, VE, V(0.85f, 0.52f, 0f), new Vector3(0.5f, 0.62f, 0.6f), q); Tube(mb, TG, V(0.85f, 0.55f, 0.3f), V(0.85f, 0.55f, 0.75f), 0.2f, 0.2f, 12, 1f, true); Tube(mb, RI, V(-0.8f, 0.62f, 0f), V(-1.25f, 0.62f, 0f), 0.17f, 0.24f, 12, 1f, true);
            Barre(mb, RO, V(0.45f, 0.9f, 0.3f), V(0.55f, 1.35f, 0.55f), 0.04f); Bloc(d, 0, V(0f, 0.55f, 0f), new Vector3(2.4f, 1.1f, 1.3f), q);
        }

        /// Tôle crevée : trou noir irrégulier et lèvres rouillées retournées, dans le plan (u, v) de normale n.
        static void Dechirure(MeshBuilder mb, Vector3 c, Vector3 u, Vector3 v, float l, float h, System.Random g, float saillie = 0.35f)
        {
            Vector3 n = Vector3.Cross(u, v).normalized; const int N = 12; var r = new float[N]; for (int i = 0; i < N; i++) r[i] = 0.62f + 0.38f * (float)g.NextDouble(); Vector3 P(int i, float k) { float a = i % N * 2f * Mathf.PI / N; return c + (u * Mathf.Cos(a) * l + v * Mathf.Sin(a) * h) * r[i % N] * k; }
            for (int i = 0; i < N; i++)
            {
                Vector3 a = P(i, 1f), b = P(i + 1, 1f); mb.Quad(NO, c + n * 0.02f, a + n * 0.02f, (a + b) / 2f + n * 0.02f, b + n * 0.02f, n);
                if (i % 5 == 4) continue; float s = saillie * (0.5f + (float)g.NextDouble()); Vector3 a2 = P(i, 1.16f) + n * s, b2 = P(i + 1, 1.12f) + n * s * 0.8f, m = Vector3.Cross(b - a, a2 - a).normalized; foreach (float e in new[] { -1f, 1f }) mb.Quad(RI, a, b, b2, a2, m * e, Vector2.zero, new Vector2(0.4f, 0f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.3f));
            }
        }

        /// Tout ce qui manquait au navire : rouille des œuvres vives, écubiers et chaînes, treuils, mât de charge, panneau de cale, passerelle vitrée, cheminée, canots, mâture.
        static void Navire(MeshBuilder mb, MeshBuilder d, System.Random h)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble();
            foreach (float e in new[] { -1f, 1f })
            {
                // bande de rouille au bord rongé, plaques rapportées, coulures sous les dalots
                for (int i = 0; i < 36; i++) { float z = -35f + i * 2f, t = 1.5f + 0.7f * Mathf.Sin(i * 0.8f + e) + U(0f, 0.9f); B(mb, RI, e * 7.02f, (t - 5f) / 2f, z, 0.05f, t + 5f, 2.01f); }
                for (int i = 0; i < 9; i++) B(mb, i % 3 == 0 ? RI : AC, e * 7.045f, U(2.8f, 5.6f), -31f + i * 7.3f + U(-1.5f, 1.5f), 0.05f, U(0.9f, 1.9f), U(1.2f, 2.6f));
                for (int i = 0; i < 17; i++) { float z = -34f + i * 4.1f, l = U(0.8f, 3.6f); B(mb, NO, e * 7.05f, 6.82f, z, 0.06f, 0.16f, 0.4f); B(mb, RI, e * 7.055f, 6.75f - l / 2f, z, 0.03f, l, U(0.1f, 0.24f)); B(mb, RI, e * 7.06f, 6.75f - l * 0.35f, z + 0.12f, 0.03f, l * 0.7f, 0.08f); }
                // jambettes du pavois et lisse
                for (int i = 0; i < 24; i++) Barre(mb, AC, new Vector3(e * 6.82f, 8.1f, -35f + i * 3f), new Vector3(e * 6.4f, 7.1f, -35f + i * 3f), 0.07f); B(mb, RI, e * 6.9f, 8.18f, 0f, 0.22f, 0.07f, 72f);
                // ancre sous l'écubier, chaîne jusqu'au guindeau
                Tube(mb, NO, new Vector3(e * 4.35f, 5.7f, -42.4f), new Vector3(e * 4.9f, 5.55f, -42.9f), 0.34f, 0.4f, 14, 1f, true); Barre(mb, RI, new Vector3(e * 4.95f, 5.5f, -43f), new Vector3(e * 4.75f, 3.7f, -42.8f), 0.2f); Barre(mb, RI, new Vector3(e * 4.85f, 3.7f, -43.6f), new Vector3(e * 4.85f, 3.7f, -41.9f), 0.24f); foreach (float z in new[] { -43.6f, -41.9f }) Barre(mb, RI, new Vector3(e * 4.85f, 3.7f, z), new Vector3(e * 5.05f, 4.4f, z), 0.18f);
                for (int k = 0; k < 14; k++) { Vector3 p = Vector3.Lerp(new Vector3(e * 1.3f, 7.75f, -40.6f), new Vector3(e * 2.6f, 7.12f, -43.4f), k / 13f); Bloc(mb, RI, p, new Vector3(0.16f, 0.05f, 0.24f), Quaternion.LookRotation(new Vector3(e * 1.3f, -0.6f, -2.8f)) * Quaternion.Euler(0f, 0f, k % 2 * 90f)); }
                Treuil(mb, d, new Vector3(e * 1.35f, 7.1f, -40.2f), e > 0f ? 0f : 180f);
                foreach (float z in new[] { -35.2f, 0.6f, 18f }) for (int k = 0; k < 2; k++) { Tube(mb, NO, new Vector3(e * 6.2f, 7.1f, z + k * 0.6f), new Vector3(e * 6.2f, 7.6f, z + k * 0.6f), 0.14f, 0.14f, 10); Tube(mb, NO, new Vector3(e * 6.2f, 7.6f, z + k * 0.6f), new Vector3(e * 6.2f, 7.68f, z + k * 0.6f), 0.2f, 0.2f, 10, 1f, true); }
            }
            Dechirure(mb, new Vector3(7.06f, 2.6f, -13f), Vector3.back, Vector3.up, 2.6f, 1.5f, h, 0.55f); Dechirure(mb, new Vector3(-7.06f, 3.4f, 4f), Vector3.forward, Vector3.up, 1.7f, 0.9f, h, 0.4f);
            foreach (float e in new[] { -1f, 1f }) Ecrire(mb, BL, "SAINT-ELME", new Vector3(e * 7.06f, 5.7f, -27f), 0.85f, Quaternion.Euler(0f, e * 90f, 0f));
            // --- mât de charge : fût, traverse, une corne levée, l'autre tombée en travers
            Tube(mb, JA, new Vector3(0f, 7f, -0.6f), new Vector3(0f, 14f, -0.6f), 0.42f, 0.34f, 16); Tube(mb, RI, new Vector3(0f, 7f, -0.6f), new Vector3(0f, 8.3f, -0.6f), 0.435f, 0.425f, 16); Tube(mb, JA, new Vector3(0f, 14f, -0.6f), new Vector3(0f, 19.5f, -0.6f), 0.3f, 0.14f, 12); B(mb, AC, 0f, 14.1f, -0.6f, 3.4f, 0.22f, 0.8f); B(d, 0, 0f, 12f, -0.6f, 0.8f, 10f, 0.8f);
            for (int k = 0; k < 22; k++) Barre(mb, RI, new Vector3(-0.2f, 7.5f + k * 0.3f, -1.05f), new Vector3(0.2f, 7.5f + k * 0.3f, -1.05f), 0.03f);
            Vector3 c0 = new Vector3(0f, 8.7f, -0.1f), c1 = new Vector3(-4.6f, 15.8f, 8.4f); Tube(mb, JA, c0, c1, 0.17f, 0.11f, 12, 2f, true); Cable(mb, NO, new Vector3(-1.5f, 14.2f, -0.6f), c1, 0.25f, 0.035f); Cable(mb, NO, new Vector3(-1f, 14.2f, -0.6f), c1, 0.5f, 0.035f);
            Fil(mb, NO, c1, c1 + Vector3.down * 4.2f, 0.04f); Bloc(mb, JA, c1 + Vector3.down * 4.4f, new Vector3(0.3f, 0.5f, 0.2f), Quaternion.identity); Tube(mb, RI, c1 + Vector3.down * 4.6f, c1 + new Vector3(0.12f, -5.05f, 0f), 0.05f, 0.03f, 6);
            Vector3 f0 = new Vector3(0.7f, 7.35f, 0.7f), f1 = new Vector3(3.9f, 8.35f, 13.6f); Tube(mb, JA, f0, f1, 0.17f, 0.11f, 12, 2f, true); for (int k = 0; k < 5; k++) { Vector3 p = Vector3.Lerp(f0, f1, 0.1f + 0.2f * k); Tube(mb, RI, p, p + (f1 - f0).normalized * U(0.3f, 0.9f), 0.175f, 0.17f, 12); } Cable(mb, NO, f1, new Vector3(6.5f, 7.12f, 11.5f), 0.1f, 0.035f); Cable(mb, NO, new Vector3(1.5f, 14.1f, -0.6f), new Vector3(5.9f, 7.15f, 3.4f), 1.1f, 0.035f, 12);
            Treuil(mb, d, new Vector3(-2.4f, 7.1f, 0.3f), 0f); Treuil(mb, d, new Vector3(2.6f, 7.1f, -0.5f), 180f);
            // --- panneau de cale : hiloire, prélarts et panneaux dont deux ont glissé
            foreach (float e in new[] { -1f, 1f }) { B(mb, AC, e * 3f, 7.5f, 10f, 0.14f, 0.95f, 12f); B(mb, RI, e * 3.02f, 7.25f, 10f, 0.16f, 0.3f, 12.02f); B(mb, AC, 0f, 7.5f, 10f + e * 6f, 6.1f, 0.95f, 0.14f); for (int k = 0; k < 6; k++) Bloc(mb, AC, new Vector3(e * 3.15f, 7.4f, 5f + k * 2f), new Vector3(0.24f, 0.7f, 0.06f), Quaternion.identity); }
            B(mb, NO, 0f, 7.2f, 10f, 5.8f, 0.1f, 11.8f); B(d, 0, 0f, 7.5f, 10f, 6.2f, 0.98f, 12.1f);
            for (int k = 0; k < 6; k++) { if (k == 3) continue; bool g = k == 2 || k == 4; Bloc(mb, k % 2 == 0 ? TV : TG, new Vector3(g ? (k == 2 ? 0.5f : -0.6f) : 0f, 8.02f + (g ? 0.14f : 0f), 5f + k * 2f + (k == 2 ? 0.5f : 0f)), new Vector3(6.1f, 0.12f, 1.94f), Quaternion.Euler(g ? 5f : 0f, g ? 7f * (k - 3) : 0f, g ? 2f : 0f)); }
            Bloc(mb, TL, new Vector3(-1.4f, 8.13f, 5.2f), new Vector3(3f, 0.03f, 2.3f), Quaternion.Euler(0f, 6f, 1f));
            // --- château : hublots cerclés, portes, échelles, coursives ; passerelle vitrée tout autour
            foreach (float y in new[] { 12f, 15f }) { for (float x = -5f; x <= 5.1f; x += 2f) { Tube(mb, AC, new Vector3(x, y, 24f), new Vector3(x, y, 23.92f), 0.34f, 0.34f, 14, 1f, true); Tube(mb, VI, new Vector3(x, y, 23.93f), new Vector3(x, y, 23.9f), 0.26f, 0.26f, 14, 1f, true); if (h.NextDouble() < 0.6) B(mb, RI, x, y - 0.75f, 23.985f, 0.12f, U(0.5f, 1.1f), 0.02f); } B(mb, AC, 0f, y - 1.5f, 23.9f, 13.1f, 0.1f, 0.25f); }
            foreach (float e in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 9.2f, 12f, 15f }) for (float z = 25.5f; z < 33.5f; z += 2.3f) { if (y < 10f && z > 27f && z < 29f) continue; Tube(mb, AC, new Vector3(e * 6.5f, y, z), new Vector3(e * 6.58f, y, z), 0.34f, 0.34f, 14, 1f, true); Tube(mb, VI, new Vector3(e * 6.57f, y, z), new Vector3(e * 6.6f, y, z), 0.26f, 0.26f, 14, 1f, true); if (h.NextDouble() < 0.6) B(mb, RI, e * 6.515f, y - 0.8f, z, 0.02f, U(0.6f, 1.3f), 0.13f); }
                B(mb, AC, e * 6.53f, 8.15f, 28f, 0.08f, 2f, 0.95f); B(mb, RI, e * 6.575f, 7.6f, 28f, 0.02f, 0.7f, 0.8f); Tube(mb, NO, new Vector3(e * 6.58f, 8.2f, 28f), new Vector3(e * 6.64f, 8.2f, 28f), 0.16f, 0.16f, 10, 1f, true);
                // canots sous bossoirs : l'un pend par l'arrière
                float yb = 13.6f, pend = e > 0f ? 0f : 24f; Quaternion q = Quaternion.Euler(pend, 0f, 0f); Vector3 o = new Vector3(e * 7.75f, yb, 29.5f); var mc = new MeshBuilder(NB); Corps(mc, JA, new[] { (new Vector3(0f, 0.25f, -2.9f), 0.05f, 0.1f), (new Vector3(0f, 0.1f, -2.5f), 0.45f, 0.42f), (new Vector3(0f, 0f, -1.4f), 0.85f, 0.72f), (new Vector3(0f, 0f, 1.4f), 0.85f, 0.72f), (new Vector3(0f, 0.1f, 2.5f), 0.45f, 0.42f), (new Vector3(0f, 0.25f, 2.9f), 0.05f, 0.1f) }, 14); Joindre(mb, mc, o, q);
                Bloc(mb, NO, o + q * new Vector3(0f, 0.22f, 0f), new Vector3(1.76f, 0.1f, 4.2f), q); Bloc(mb, RI, o + q * new Vector3(0f, -0.7f, 0f), new Vector3(0.1f, 0.14f, 4.6f), q);
                foreach (float z in new[] { 27.3f, 31.7f }) { Barre(mb, BL, new Vector3(e * 6.55f, 14.4f, z), new Vector3(e * 6.9f, 16f, z), 0.18f); Barre(mb, BL, new Vector3(e * 6.9f, 16f, z), new Vector3(e * 7.85f, 16.2f, z), 0.16f); if (e > 0f || z > 30f) Fil(mb, NO, new Vector3(e * 7.8f, 16.1f, z), o + q * new Vector3(0f, 0.6f, z - 29.5f), 0.035f); else Fil(mb, NO, new Vector3(e * 7.8f, 16.1f, z), new Vector3(e * 7.95f, 12.6f, z + 0.3f), 0.035f); }
                Lisses(mb, null, BL, new Vector3(e * 6.4f, 17f, 32f), new Vector3(e * 6.4f, 17f, 33.9f), 1f); Lisses(mb, null, BL, new Vector3(e * 7.9f, 19.2f, 26.6f), new Vector3(e * 7.9f, 19.2f, 31.4f), 1.6f); Lisses(mb, null, BL, new Vector3(-7.9f, 19.2f, 29f + e * 2.4f), new Vector3(7.9f, 19.2f, 29f + e * 2.4f), 1.8f);
                B(mb, VI, e * 8.01f, 18.3f, 29f, 0.03f, 1.05f, 4.4f); for (int k = 0; k <= 4; k++) B(mb, BL, e * 8.03f, 18.3f, 26.8f + k * 1.1f, 0.06f, 1.1f, 0.1f);
            }
            B(mb, VI, 0f, 18.3f, 26.4f, 15.7f, 1.05f, 0.03f); for (int k = 0; k <= 12; k++) B(mb, BL, -7.8f + k * 1.3f, 18.3f, 26.37f, 0.12f, 1.1f, 0.07f); foreach (float y in new[] { 17.74f, 18.86f }) B(mb, BL, 0f, y, 26.36f, 15.9f, 0.1f, 0.1f); Bloc(mb, NO, new Vector3(1.95f, 18.35f, 26.35f), new Vector3(1f, 0.8f, 0.02f), Quaternion.Euler(0f, 0f, 9f)); for (int k = 0; k < 6; k++) B(mb, RI, -7f + k * 2.6f, 17.2f, 26.47f, 0.16f, U(0.4f, 0.8f), 0.03f);
            // cheminée, mâture de passerelle, manches à air
            Tube(mb, BL, new Vector3(0f, 17f, 32.6f), new Vector3(0f, 20.4f, 32.9f), 1.25f, 1.15f, 22); Tube(mb, RO, new Vector3(0f, 19.2f, 32.795f), new Vector3(0f, 20.1f, 32.875f), 1.2f, 1.175f, 22); Tube(mb, NO, new Vector3(0f, 20.4f, 32.9f), new Vector3(0f, 21.2f, 32.97f), 1.16f, 1.13f, 22, 2f, true); foreach (float x in new[] { -0.4f, 0.4f }) Tube(mb, NO, new Vector3(x, 21f, 33f), new Vector3(x, 22.1f, 33.1f), 0.16f, 0.16f, 10); for (int k = 0; k < 5; k++) { float a = k * 1.26f; B(mb, RI, Mathf.Sin(a) * 1.24f, 18f, 32.68f + Mathf.Cos(a) * 1.24f, 0.12f, 1.7f, 0.05f); }
            Tube(mb, BL, new Vector3(0f, 19.2f, 29.6f), new Vector3(0f, 25.5f, 29.6f), 0.16f, 0.07f, 10); Barre(mb, BL, new Vector3(-1.7f, 23.6f, 29.6f), new Vector3(1.7f, 23.6f, 29.6f), 0.08f); Barre(mb, BL, new Vector3(-0.8f, 22f, 29.4f), new Vector3(0.8f, 22f, 29.2f), 0.2f); foreach (float x in new[] { -1.6f, 1.2f }) Tube(mb, AC, new Vector3(x, 23.6f, 29.6f), new Vector3(x, 25f, 29.6f), 0.02f, 0.012f, 5); Cable(mb, NO, new Vector3(0f, 25.2f, 29.6f), new Vector3(0f, 19.3f, -0.6f), 0.9f, 0.03f, 14);
            foreach (float x in new[] { -4.6f, 4.6f }) { Tube(mb, BL, new Vector3(x, 17f, 32.8f), new Vector3(x, 18.2f, 32.8f), 0.22f, 0.22f, 12); Tube(mb, BL, new Vector3(x, 18.2f, 32.9f), new Vector3(x, 18.35f, 32.3f), 0.24f, 0.42f, 12); Tube(mb, NO, new Vector3(x, 18.35f, 32.32f), new Vector3(x, 18.352f, 32.31f), 0.4f, 0.4f, 12, 1f, true); }
            // --- conteneurs du pont : flanc éventré, portes ouvertes et cargaison répandue
            Dechirure(mb, new Vector3(-4.68f, 11f, -28f), Vector3.forward, Vector3.up, 1.9f, 0.95f, h, 0.4f); Dechirure(mb, new Vector3(4.68f, 8.4f, -13f), Vector3.back, Vector3.up, 1.5f, 0.9f, h, 0.35f);
            foreach (float x in new[] { -3.4f, 3.4f })
            {
                B(mb, NO, x, 8.35f, -2.375f, 2.24f, 2.3f, 0.02f); foreach (float e in new[] { -1f, 1f }) { Quaternion q = Quaternion.Euler(0f, e * (x < 0f ? 118f : 150f - 60f * (e + 1f) / 2f), 0f); Vector3 a = new Vector3(x + e * 1.2f, 8.35f, -2.36f); Bloc(mb, x < 0f ? RI : TV, a + q * new Vector3(-e * 0.58f, 0f, 0f), new Vector3(1.16f, 2.36f, 0.06f), q); foreach (float t in new[] { 0.3f, 0.8f }) { Vector3 p = a + q * new Vector3(-e * t, 0f, 0.05f); Barre(mb, AC, p + Vector3.down * 1.1f, p + Vector3.up * 1.1f, 0.035f); } }
            }
            for (int i = 0; i < 9; i++) { float x = -3.4f + U(-1f, 1f), z = -2f + U(0f, 1.3f), k = U(0.3f, 0.55f); Bloc(mb, i % 3 == 0 ? BO : PA, new Vector3(x, 7.1f + k / 2f, z), new Vector3(k, k * 0.8f, k), Quaternion.Euler(U(-8f, 8f), U(0f, 90f), U(-8f, 8f))); }
        }

        static void Joindre(MeshBuilder mb, MeshBuilder a, Vector3 o, Quaternion q)
        {
            int n = mb.V.Count; for (int i = 0; i < a.V.Count; i++) { mb.V.Add(o + q * a.V[i]); mb.N.Add(q * a.N[i]); mb.UV.Add(a.UV[i]); }
            for (int s = 0; s < a.Sub.Count; s++) foreach (int i in a.Sub[s]) mb.Sub[s].Add(i + n);
        }

        /// Conteneur de 6 m tombé du bord : plancher, parois ondulées, toit crevé, une porte arrachée ; on peut y entrer par -z.
        static void ConteneurEventre(MeshBuilder mb, MeshBuilder d, int c, System.Random h)
        {
            const float L = 6.1f, W = 2.44f, H = 2.5f; Quaternion q = Quaternion.Euler(3f, 0f, 9f); Vector3 o = new Vector3(0f, -0.12f, 0f); Vector3 V(float x, float y, float z) => o + q * new Vector3(x, y, z);
            void K(int m, float x, float y, float z, float l, float ht, float p, bool dur = false) { Bloc(mb, m, V(x, y, z), new Vector3(l, ht, p), q); if (dur) Bloc(d, 0, V(x, y, z), new Vector3(l, ht, p), q); }
            K(BO, 0f, 0.14f, 0f, W, 0.12f, L, true); foreach (float e in new[] { -1f, 1f }) { K(RI, e * W / 2f, 0.12f, 0f, 0.12f, 0.2f, L); K(c, e * W / 2f, H, 0f, 0.1f, 0.12f, L); foreach (float z in new[] { -L / 2f, L / 2f }) K(c, e * (W / 2f - 0.02f), H / 2f, z, 0.14f, H, 0.14f); }
            foreach (float e in new[] { -1f, 1f }) for (int k = 0; k < 26; k++) { float z = -L / 2f + 0.15f + k * (L - 0.3f) / 25f; if (e > 0f && k > 9 && k < 16) continue; K(k % 11 == 5 ? RI : c, e * (W / 2f - (k % 2) * 0.05f), H / 2f + 0.05f, z, 0.03f, H - 0.2f, 0.24f); }
            K(c, 0f, H / 2f, L / 2f, W, H - 0.1f, 0.05f, true); for (int k = 0; k < 9; k++) if (k != 3 && k != 4) K(k == 2 ? RI : c, 0f, H + 0.02f, -L / 2f + 0.35f + k * 0.68f, W, 0.04f, 0.66f);
            Bloc(d, 0, V(-W / 2f, H / 2f, 0f), new Vector3(0.1f, H, L), q); foreach (float z in new[] { -1f, 1f }) Bloc(d, 0, V(W / 2f, H / 2f, z * 2.1f), new Vector3(0.1f, H, 1.8f), q); Bloc(d, 0, V(0f, H, 0f), new Vector3(W, 0.08f, L), q);
            // lèvres de tôle retournées sur le flanc crevé, porte pendante, porte au sol
            foreach (var (z, y, r) in new[] { (-0.75f, 1.6f, 48f), (0.85f, 1.1f, -52f), (0.1f, 2.15f, 0f) }) Bloc(mb, RI, V(W / 2f + 0.28f, y, z), new Vector3(0.03f, 0.95f, 0.75f), q * Quaternion.Euler(0f, r, z == 0.1f ? 62f : 12f));
            Quaternion p1 = q * Quaternion.Euler(0f, 112f, 0f); Bloc(mb, c, V(-W / 2f, H / 2f, -L / 2f - 0.08f) + p1 * new Vector3(0.6f, 0f, 0f), new Vector3(1.18f, H - 0.15f, 0.06f), p1); foreach (float t in new[] { 0.35f, 0.85f }) Barre(mb, AC, V(-W / 2f, 0.2f, -L / 2f - 0.08f) + p1 * new Vector3(t, 0f, 0.05f), V(-W / 2f, H - 0.1f, -L / 2f - 0.08f) + p1 * new Vector3(t, 0f, 0.05f), 0.035f);
            Bloc(mb, c, new Vector3(1.5f, 0.1f, -L / 2f - 1.3f), new Vector3(1.18f, 0.06f, H - 0.15f), Quaternion.Euler(2f, 38f, -4f));
            for (int i = 0; i < 12; i++) { float t = (float)h.NextDouble(), k = 0.3f + 0.3f * (float)h.NextDouble(); Vector3 v = i < 6 ? V(-0.7f + 1.4f * t, 0.2f + k / 2f, -1.6f + 0.75f * i) : new Vector3(-1.3f + 2.4f * t, k * 0.3f, -L / 2f - 0.5f - 0.35f * (i - 5)); Bloc(mb, i % 3 == 0 ? BO : i % 3 == 1 ? PA : TL, v, new Vector3(k, k * 0.75f, k), Quaternion.Euler(i * 7f, i * 53f, i * 5f)); }
        }

        void Cargo3(Site s)
        {
            Transform coque = s.g.Find("Coque"), proue = s.g.Find("Proue"); if (coque == null || mHull == null) return;
            Vector3 o = coque.position; Quaternion R = coque.rotation; Vector3 V(float x, float y, float z) => o + R * new Vector3(x, y - 1f, z);
            // la passerelle descend du côté de l'étrave où la grève est à sec et libre
            float cote = 0f, D = 0f; Vector3 bas = default, haut = default;
            foreach (float e in new[] { -1f, 1f })
            {
                if (cote != 0f) break; Vector3 a = V(e * 6.3f, 7.1f, -38.4f), dir = R * Vector3.right * e; dir.y = 0f; dir.Normalize(); D = 9f; for (int k = 0; k < 4; k++) { bas = a + dir * D; bas.y = HeightAt(bas.x, bas.z); D = Mathf.Clamp((a.y - bas.y) / 0.5f, 5f, 16f); }
                bas = a + dir * D; bas.y = HeightAt(bas.x, bas.z); Vector3 m = Vector3.Lerp(bas, a, 0.4f); m.y = bas.y; float la = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                if (bas.y > 0.6f && Vide(m, new Vector3(2.2f, 3f, D * 0.75f), la) && Vide(bas + dir * 1.5f, new Vector3(2.2f, 2f, 2.6f), la)) { cote = e; haut = a; }
            }
            if (proue != null) Eteindre(proue);
            var et = new MeshBuilder(3); Etrave(et, cote); for (int i = 0; i < et.V.Count; i++) et.V[i] += Vector3.down; Forme("Étrave", et, s.g, o, R, new[] { mHull, mDeck, palette[RI] }, true);
            var mb = Dessin(); var d = Dur(); Navire(mb, d, s.h); foreach (MeshBuilder b in new[] { mb, d }) for (int i = 0; i < b.V.Count; i++) b.V[i] += Vector3.down; Fini("Navire (détails)", mb, d, s.g, o, R);
            if (cote != 0f)
            {
                var pb = Dessin(); var pd = Dur(); Vector3 a = bas, b = haut, u = b - a; float L = u.magnitude; Vector3 t = Vector3.Cross(u, Vector3.up).normalized; Quaternion q = Quaternion.LookRotation(u); Vector3 up = q * Vector3.up; a -= bas; b -= bas;
                foreach (float e in new[] { -0.62f, 0.62f }) { Barre(pb, AC, a + t * e, b + t * e, 0.13f); Lisses(pb, null, JA, a + t * e * 1.05f + up * 0.05f, b + t * e * 1.05f + up * 0.05f, 1.5f); Bloc(pd, 0, (a + b) / 2f + t * e * 1.12f + Vector3.up * 0.5f, new Vector3(0.06f, 1.1f, L), q); }
                int n = Mathf.RoundToInt(L / 0.42f); for (int k = 0; k <= n; k++) if (k % 13 != 7) Bloc(pb, k % 9 == 4 ? RI : BO, Vector3.Lerp(a, b, k / (float)n) + up * 0.09f, new Vector3(1.22f, 0.04f, 0.32f), q); Bloc(pd, 0, (a + b) / 2f + up * 0.04f, new Vector3(1.3f, 0.12f, L + 0.5f), q);
                Vector3 h0 = u; h0.y = 0f; h0.Normalize(); Bloc(pb, BE, -h0 * 0.35f, new Vector3(1.9f, 0.34f, 1.3f), Quaternion.LookRotation(h0)); foreach (float e in new[] { -0.8f, 0.8f }) Cable(pb, NO, b + t * e + Vector3.up * 1.05f, Vector3.Lerp(a, b, 0.55f) + t * e * 0.9f + up * 1.05f, 0.1f, 0.03f);
                Fini("Passerelle d'embarquement", pb, pd, s.g, bas, Quaternion.identity); Emprise(bas, Quaternion.LookRotation(h0), 3f, 5f); s.pris.Add((new Vector2((bas.x + haut.x) / 2f, (bas.z + haut.z) / 2f), Mathf.Atan2(h0.x, h0.z) * Mathf.Rad2Deg, 3.4f, D + 5f));
            }
            Eclairer(V(0f, 13.4f, -1.5f), 900f, 20f, s.g, V(0f, 13.9f, -0.9f) - V(0f, 13.4f, -1.5f));
            foreach (float e in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) Decal(dCoulures, s.g, V(e * 7.1f, 5.1f, -30f + i * 17f), R * Vector3.right * e, new Vector3(9f, 4.6f, 0.7f), 3f, 130f);
            // --- la grève : conteneurs éventrés, cargaison, chaîne échouée
            int[] teintes = { RO, TV, JA };
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = Quaternion.Euler(0f, R.eulerAngles.y, 0f) * new Vector3(i == 0 ? -14f : i == 1 ? 13f : -20f, 0f, i == 0 ? -24f : i == 1 ? -31f : -46f) + o - s.p.position;
                if (!Loger(s, 4.6f, 9.4f, 3.2f, v.x, v.z, out Cadre k, R.eulerAngles.y + new[] { 24f, -38f, 71f }[i], 14f, 1.1f, 5f, 1.4f)) continue; var kb = Dessin(); var kd = Dur(); ConteneurEventre(kb, kd, teintes[i], s.h); Fini("Conteneur éventré", kb, kd, s.g, k.o + Vector3.up * 0.1f, k.R);
                Ici(s, k, "wooden_crate_01", 1.9f, 1.2f, 30f); Ici(s, k, i == 1 ? "Barrel_02" : "Barrel_01", -1.9f, 3.4f, 0f); Ici(s, k, "plastic_crate_01", 0.4f, -4.4f, 50f);
            }
        }

        // ============================================================ LABORATOIRE ABYSSE : la bouée de surface (origine au niveau de la mer)
        static void Bouee(MeshBuilder mb, MeshBuilder d, float toit)
        {
            const float y = 1.3f, E = 6.5f;
            // flotteurs jumeaux, traverses, chaînes de mouillage
            foreach (float x in new[] { -5f, 5f }) { Tube(mb, JA, new Vector3(x, -0.15f, -7.6f), new Vector3(x, -0.15f, 7.6f), 0.95f, 0.95f, 20, 2f); foreach (float s in new[] { -1f, 1f }) { Tube(mb, JA, new Vector3(x, -0.15f, s * 7.6f), new Vector3(x, 0.05f, s * 8.6f), 0.95f, 0.25f, 20, 2f, true); Tube(mb, NO, new Vector3(x, 0.1f, s * 7.9f), new Vector3(x * 1.7f, -7f, s * 16f), 0.06f, 0.06f, 6); Tube(mb, RI, new Vector3(x, -0.15f, s * 3f), new Vector3(x, -0.15f, s * 3.4f), 0.97f, 0.97f, 20); } B(mb, RI, x, -0.62f, 0f, 1.93f, 0.5f, 15f); }
            foreach (float z in new[] { -4.6f, 0f, 4.6f }) B(mb, AC, 0f, 0.75f, z, 11f, 0.35f, 0.35f);
            for (int c = 0; c < 4; c++)
            {
                Quaternion q = Quaternion.Euler(0f, c * 90f, 0f); Vector3 V(float x, float h, float z) => q * new Vector3(x, h, z);
                // rive : ceinture d'acier, bandes de danger, pneus de défense, garde-corps ouvert au milieu avec échelle
                Bloc(mb, AC, V(0f, 1.1f, E + 0.04f), new Vector3(E * 2f + 0.1f, 0.42f, 0.08f), q); for (int k = 0; k < 24; k++) if (Mathf.Abs(k - 11.5f) > 2f) Bloc(mb, k % 2 == 0 ? JA : NO, V(-E + 0.27f + k * 0.54f, 1.2f, E + 0.085f), new Vector3(0.3f, 0.2f, 0.012f), q * Quaternion.Euler(0f, 0f, 0f));
                foreach (float x in new[] { -4.4f, -2.7f, 2.7f, 4.4f }) { Vector3 p = V(x, 0.62f, E + 0.1f), n = V(0f, 0f, 1f); for (int k = 0; k < 14; k++) { float a = k * Mathf.PI / 7f, b = (k + 1) * Mathf.PI / 7f; Vector3 R(float t) => p + V(Mathf.Cos(t) * 0.33f, Mathf.Sin(t) * 0.33f, 0.1f); Tube(mb, NO, R(a), R(b), 0.13f, 0.13f, 8); } Fil(mb, NO, p + new Vector3(0f, 0.33f, 0f), V(x, 1.35f, E), 0.03f); }
                foreach (float s in new[] { -1f, 1f }) Lisses(mb, d, JA, V(s * 6.35f, y, 6.35f), V(s * 1.5f, y, 6.35f), 1.6f);
                foreach (float x in new[] { -0.32f, 0.32f }) Barre(mb, AC, V(x, -1.9f, E + 0.22f), V(x, 1.45f, E + 0.22f), 0.06f); for (int k = 0; k < 9; k++) Barre(mb, k < 5 ? RI : AC, V(-0.32f, -1.7f + k * 0.36f, E + 0.22f), V(0.32f, -1.7f + k * 0.36f, E + 0.22f), 0.045f);
                // cabine : soubassement, nervures, hublots grillagés, angles peints
                const float W = 4.52f; float hc = toit - y; Bloc(mb, RI, V(c == 0 ? 0f : 0f, y + 0.14f, W + 0.02f), new Vector3(c == 0 ? 0.01f : W * 2f, 0.28f, 0.05f), q); Bloc(mb, JA, V(W, y + hc / 2f, W), new Vector3(0.24f, hc, 0.24f), q); Bloc(mb, AC, V(0f, toit - 0.12f, W + 0.05f), new Vector3(W * 2f + 0.2f, 0.24f, 0.12f), q);
                for (int k = 0; k < 11; k++) { float x = -4f + 0.8f * k; if (c == 0 && Mathf.Abs(x) < 2f) continue; Bloc(mb, AC, V(x, y + hc / 2f, W + 0.03f), new Vector3(0.07f, hc - 0.2f, 0.09f), q); }
                foreach (float x in new[] { -2.8f, 2.8f }) { Tube(mb, AC, V(x, y + 1.75f, W), V(x, y + 1.75f, W + 0.13f), 0.36f, 0.36f, 16, 1f, true); Tube(mb, VI, V(x, y + 1.75f, W + 0.12f), V(x, y + 1.75f, W + 0.15f), 0.27f, 0.27f, 16, 1f, true); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Bloc(mb, RI, V(x + Mathf.Cos(a) * 0.315f, y + 1.75f + Mathf.Sin(a) * 0.315f, W + 0.14f), Vector3.one * 0.045f, q); } Bloc(mb, RI, V(x + 0.05f, y + 0.95f, W + 0.012f), new Vector3(0.14f, 0.9f, 0.01f), q); }
            }
            // --- entrée (+z) : encadrement épais, porte étanche rabattue avec son volant, seuil, enseigne
            float hp = Mathf.Min(2.45f, toit - y - 0.35f); foreach (float s in new[] { -1f, 1f }) { B(mb, JA, s * 1.55f, y + hp / 2f, 4.55f, 0.22f, hp, 0.34f); for (int k = 0; k < 4; k++) B(mb, AC, s * 1.55f, y + 0.4f + k * 0.62f, 4.74f, 0.12f, 0.16f, 0.08f); } B(mb, JA, 0f, y + hp + 0.1f, 4.55f, 3.3f, 0.24f, 0.34f); B(mb, RI, 0f, y + 0.02f, 4.9f, 2.9f, 0.05f, 0.9f); for (int k = 0; k < 7; k++) B(mb, AC, -1.3f + 0.43f * k, y + 0.05f, 4.9f, 0.05f, 0.03f, 0.88f);
            { Quaternion q = Quaternion.Euler(0f, -8f, 0f); Vector3 p = new Vector3(2.95f, y + 1.28f, 4.98f); Bloc(mb, AC, p, new Vector3(2.3f, 2.4f, 0.16f), q); Bloc(d, 0, p, new Vector3(2.3f, 2.4f, 0.16f), q); Bloc(mb, RI, p + q * new Vector3(0f, -0.9f, 0.085f), new Vector3(2.1f, 0.5f, 0.02f), q); foreach (float x in new[] { -0.7f, 0.7f }) Bloc(mb, JA, p + q * new Vector3(x, 0f, 0.09f), new Vector3(0.1f, 2.1f, 0.06f), q); Vector3 o = p + q * new Vector3(0f, 0.1f, 0.24f); Tube(mb, AC, p, o, 0.05f, 0.05f, 8); for (int k = 0; k < 14; k++) { Vector3 R(int i) => o + q * new Vector3(Mathf.Cos(i * Mathf.PI / 7f), Mathf.Sin(i * Mathf.PI / 7f), 0f) * 0.34f; Barre(mb, RO, R(k), R(k + 1), 0.045f); if (k % 5 == 0) Barre(mb, RO, o, R(k), 0.035f); } }
            B(mb, NO, 0f, toit + 0.62f, 4.35f, 4.2f, 0.92f, 0.08f); Ecrire(mb, BL, "ABYSSE", new Vector3(0f, toit + 0.62f, 4.395f), 0.58f, Quaternion.identity); foreach (float x in new[] { -1.6f, 1.6f }) Barre(mb, AC, new Vector3(x, toit + 0.9f, 4.3f), new Vector3(x, toit, 3.3f), 0.06f); for (int k = 0; k < 4; k++) B(mb, RI, -1.7f + 1.1f * k, toit + 0.3f, 4.396f, 0.09f, 0.26f + 0.12f * (k % 2), 0.004f);
            // --- toit : garde-corps, mât en treillis, radôme, panneaux solaires, évents
            foreach (float s in new[] { -1f, 1f }) { Lisses(mb, null, AC, new Vector3(s * 4.3f, toit, -4.3f), new Vector3(s * 4.3f, toit, 3.6f), 1.8f); } Lisses(mb, null, AC, new Vector3(-4.3f, toit, -4.3f), new Vector3(4.3f, toit, -4.3f), 1.8f);
            { Vector3 o = new Vector3(-2.6f, toit, -2.4f); const float H = 6.4f; Vector3 K(int i, float h) { float a = i * 2f * Mathf.PI / 3f, r = Mathf.Lerp(0.55f, 0.2f, h / H); return o + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r); } for (int i = 0; i < 3; i++) Barre(mb, RO, K(i, 0f), K(i, H), 0.07f); for (int k = 0; k < 8; k++) for (int i = 0; i < 3; i++) { Barre(mb, k % 2 == 0 ? BL : RO, K(i, k * 0.8f), K((i + 1) % 3, (k + 1) * 0.8f), 0.04f); Barre(mb, BL, K(i, k * 0.8f), K((i + 1) % 3, k * 0.8f), 0.035f); } Barre(mb, AC, o + new Vector3(-1f, 5.6f, 0f), o + new Vector3(1f, 5.6f, 0f), 0.05f); Tube(mb, AC, o + Vector3.up * H, o + Vector3.up * (H + 2f), 0.025f, 0.01f, 6); for (int k = 0; k < 3; k++) { Quaternion q = Quaternion.Euler(0f, k * 120f, 0f); Vector3 t = o + new Vector3(0.95f, 5.85f, 0f); Barre(mb, NO, t, t + q * Vector3.forward * 0.2f, 0.015f); Bloc(mb, NO, t + q * Vector3.forward * 0.22f, Vector3.one * 0.07f, q); } B(d, 0, o.x, toit + H / 2f, o.z, 0.8f, H, 0.8f); }
            { Vector3 o = new Vector3(2.4f, toit, -2.6f); Tube(mb, AC, o, o + Vector3.up * 0.6f, 0.4f, 0.4f, 14); float[] r = { 0.5f, 0.78f, 0.9f, 0.86f, 0.66f, 0.34f, 0.02f }, h = { 0.55f, 0.75f, 1.05f, 1.4f, 1.7f, 1.9f, 1.97f }; for (int k = 0; k < 6; k++) Tube(mb, BL, o + Vector3.up * h[k], o + Vector3.up * h[k + 1], r[k], r[k + 1], 20); }
            foreach (float x in new[] { 0.6f, 2.7f }) { Quaternion q = Quaternion.Euler(-28f, 0f, 0f); Bloc(mb, VI, new Vector3(x, toit + 0.62f, 2.65f), new Vector3(1.9f, 0.05f, 1.3f), q); Bloc(mb, AC, new Vector3(x, toit + 0.59f, 2.65f), new Vector3(1.98f, 0.04f, 1.38f), q); for (int k = 1; k < 4; k++) Bloc(mb, AC, new Vector3(x - 0.95f + 0.475f * k, toit + 0.62f, 2.65f) + q * Vector3.up * 0.028f, new Vector3(0.02f, 0.006f, 1.3f), q); foreach (float e in new[] { -0.8f, 0.8f }) Barre(mb, AC, new Vector3(x + e, toit, 3.1f), new Vector3(x + e, toit + 0.84f, 3.1f), 0.05f); }
            foreach (var (x, z) in new[] { (-3.5f, 0.1f), (-3.1f, 2.7f) }) { Tube(mb, BL, new Vector3(x, toit, z), new Vector3(x, toit + 0.7f, z), 0.17f, 0.17f, 12); Tube(mb, RI, new Vector3(x, toit + 0.7f, z), new Vector3(x, toit + 0.95f, z), 0.34f, 0.06f, 12, 1f, true); }
            // --- ombilicaux qui plongent, potence et cloche de plongée au-dessus de l'eau
            for (int k = 0; k < 4; k++) { float x = -2.4f + 0.62f * k; int m = k == 1 ? JA : k == 3 ? RI : NO; const float r = 0.13f; Tube(mb, m, new Vector3(x, y + 0.9f, -4.4f), new Vector3(x, y + 0.9f, -6.95f), r, r, 10); Tube(mb, m, new Vector3(x, y + 0.98f, -6.9f), new Vector3(x + 0.1f, -4.5f, -7.1f), r, r, 10); Tube(mb, AC, new Vector3(x, y + 0.9f, -5.7f), new Vector3(x, y + 0.9f, -5.55f), r * 1.4f, r * 1.4f, 10, 1f, true); B(mb, AC, x, y + 0.42f, -5.62f, 0.08f, 0.85f, 0.08f); }
            { Vector3 o = new Vector3(-5.75f, y, -3.6f), a = o + Vector3.up * 3.5f, b = new Vector3(-9f, y + 3.9f, -3.6f); Tube(mb, JA, o, a + Vector3.up * 0.3f, 0.17f, 0.14f, 12); B(mb, AC, o.x, y + 0.06f, o.z, 0.8f, 0.12f, 0.8f); B(d, 0, o.x, y + 1.8f, o.z, 0.4f, 3.6f, 0.4f); Barre(mb, JA, a, b, 0.2f); Barre(mb, JA, o + Vector3.up * 1.9f, Vector3.Lerp(a, b, 0.5f), 0.12f); Tube(mb, RI, o + new Vector3(-0.18f, 1.2f, -0.3f), o + new Vector3(-0.18f, 1.2f, 0.3f), 0.22f, 0.22f, 12, 1f, true); Fil(mb, NO, o + new Vector3(-0.2f, 1.4f, 0f), a, 0.03f);
              Vector3 c = new Vector3(-9f, 2.05f, -3.6f); Fil(mb, NO, b, c + Vector3.up * 1.35f, 0.045f); float[] r = { 0.72f, 0.98f, 1f, 0.84f, 0.5f, 0.12f }, h = { -0.9f, -0.55f, 0.25f, 0.75f, 1.05f, 1.2f }; for (int k = 0; k < 5; k++) Tube(mb, JA, c + Vector3.up * h[k], c + Vector3.up * h[k + 1], r[k], r[k + 1], 22); Tube(mb, NO, c + Vector3.up * -0.9f, c + Vector3.up * -0.89f, 0.72f, 0.72f, 22, 1f, true); Tube(mb, RI, c + Vector3.up * -0.62f, c + Vector3.up * -0.45f, 1.04f, 1.04f, 22, 2f, true); for (int k = 0; k < 4; k++) { Vector3 n = Quaternion.Euler(0f, 45f + 90f * k, 0f) * Vector3.forward; Tube(mb, AC, c + n * 0.9f + Vector3.up * 0.1f, c + n * 1.08f + Vector3.up * 0.1f, 0.27f, 0.27f, 14, 1f, true); Tube(mb, VI, c + n * 1.07f + Vector3.up * 0.1f, c + n * 1.1f + Vector3.up * 0.1f, 0.2f, 0.2f, 14, 1f, true); Vector3 t = Quaternion.Euler(0f, 90f * k, 0f) * Vector3.forward; Tube(mb, TG, c + t * 1.13f + Vector3.up * -0.4f, c + t * 1.13f + Vector3.up * 0.5f, 0.11f, 0.11f, 10, 1f, true); } }
            // bouées d'amarrage dérivant autour
            foreach (var (x, z, m) in new[] { (11.5f, 6f, RO), (-10.5f, 9f, JA), (9f, -11f, RO) }) { Vector3 o = new Vector3(x, 0f, z); float[] r = { 0.1f, 0.42f, 0.6f, 0.6f, 0.4f, 0.1f }, h = { -0.6f, -0.45f, -0.15f, 0.2f, 0.45f, 0.58f }; Quaternion q = Quaternion.Euler(12f, x * 9f, 7f); for (int k = 0; k < 5; k++) Tube(mb, k == 2 ? BL : m, o + q * Vector3.up * h[k], o + q * Vector3.up * h[k + 1], r[k], r[k + 1], 16); Tube(mb, AC, o + q * Vector3.up * 0.55f, o + q * Vector3.up * 1.2f, 0.03f, 0.03f, 6); Tube(mb, NO, o + Vector3.down * 0.5f, new Vector3(x * 0.6f, -1.4f, z * 0.6f), 0.02f, 0.02f, 5); }
        }

        void Labo3(Site s)
        {
            Vector3 o = new Vector3(s.p.position.x, 0f, s.p.position.z); Physics.SyncTransforms(); float toit = 4.6f;
            foreach (var (x, z) in new[] { (3.9f, 3.9f), (-3.9f, -3.9f) }) if (Physics.Raycast(o + new Vector3(x, 12f, z), Vector3.down, out RaycastHit t, 11f, ~0, QueryTriggerInteraction.Ignore) && t.point.y > 3f) { toit = t.point.y; break; }
            var mb = Dessin(); var d = Dur(); Bouee(mb, d, toit); Fini("Bouée du laboratoire", mb, d, s.g, o, Quaternion.identity);
            Eclairer(o + new Vector3(0f, Mathf.Min(toit - 0.3f, 4.2f), 5.1f), 500f, 11f, s.g, new Vector3(0f, 0.15f, -0.4f));
            foreach (var (id, x, z, a) in new[] { ("bh_bouteille_air", 5.2f, 1.6f, 90f), ("bh_bouteille_air", 5.25f, 2.05f, 90f), ("bh_bouteille_air", 5.2f, 2.5f, 90f), ("old_military_crate", 5.3f, -3.2f, 90f), ("metal_jerrycan", 5.5f, -4.7f, 20f), ("wooden_crate_02", -5.4f, 3.6f, 12f), ("Barrel_02", -5.5f, 4.9f, 0f), ("industrial_storage_cart", 1.9f, -5.4f, 90f) })
            { Vector3 v = o + new Vector3(x, 1.3f, z); if (PropLibrary.Has(id) && Degage(v, 1.1f)) PropLibrary.SpawnNative(id, v, a + Avant(id), s.g, true, Hide); }
        }

        // ============================================================ ENTRÉES DE LIEUX : panneau, clôtures le long du chemin, arbres écartés
        /// Grand panneau de planches sur deux poteaux, face vers +z ; `acier` : tôle peinte sur tubes au lieu du bois.
        static void PanneauRoute(MeshBuilder mb, MeshBuilder d, string titre, string sous, bool acier)
        {
            float l = Mathf.Max(titre.Length * 0.74f * 0.46f + 0.7f, 3.4f); int p = acier ? AC : BO;
            foreach (float s in new[] { -1f, 1f }) { float x = s * (l / 2f - 0.35f); if (acier) Tube(mb, p, new Vector3(x, -0.7f, -0.08f), new Vector3(x, 3.5f, -0.08f), 0.07f, 0.07f, 9); else { Tube(mb, BO, new Vector3(x, -0.7f, -0.1f), new Vector3(x, 3.75f + 0.1f * s, -0.1f), 0.14f, 0.11f, 9, 2f, true); Poutre(mb, BO, new Vector3(x, 0.2f, -1.1f), new Vector3(x, 1.9f, -0.15f), 0.1f); } B(d, 0, x, 1.7f, -0.1f, 0.25f, 3.6f, 0.25f); }
            if (acier) { B(mb, JA, 0f, 2.75f, 0f, l, 1.25f, 0.05f); B(mb, RI, 0f, 2.09f, 0.01f, l + 0.06f, 0.09f, 0.07f); B(mb, RI, 0f, 3.41f, 0.01f, l + 0.06f, 0.07f, 0.07f); for (int k = 0; k < 6; k++) B(mb, RI, -l / 2f + 0.4f + k * (l - 0.8f) / 5f, 3.38f - 0.12f - 0.12f * (k % 3), 0.0275f, 0.05f + 0.05f * (k % 2), 0.24f + 0.24f * (k % 3), 0.004f); }
            else for (int k = 0; k < 5; k++) Planche(mb, BO, new Vector3(0.05f * ((k * 3) % 4 - 1.5f), 2.25f + k * 0.26f, 0.02f), new Vector3(l + 0.12f * ((k * 7) % 3 - 1), 0.24f, 0.045f), Quaternion.Euler(0f, 0f, 0.5f * ((k * 5) % 3 - 1)));
            Ecrire(mb, acier ? NO : BL, titre, new Vector3(0f, 2.95f, acier ? 0.031f : 0.049f), 0.46f, Quaternion.identity); if (sous != null) Ecrire(mb, acier ? RO : BL, sous, new Vector3(0f, 2.42f, acier ? 0.031f : 0.049f), 0.27f, Quaternion.identity);
        }

        /// Chemin d'accès lisible : panneau tourné vers qui arrive, clôtures à moitié tombées de chaque côté, couloir d'arbres dégagé.
        void Jalonner(Site s, Cadre e, string titre, string sous, bool acier, float loin)
        {
            bool pose = false;
            foreach (var (x, z) in new[] { (7f, 5f), (-7f, 5f), (7.6f, 9f), (-7.6f, 9f), (8.4f, 14f), (-8.4f, 14f), (7f, 1f), (-7f, 1f) })
            {
                if (pose || !Poser(s, e, x, z, x > 0f ? -18f : 18f, 5.4f, 1.6f, 3.9f, out Cadre k, 4.5f, 1f)) continue; pose = true;
                var mb = Dessin(); var d = Dur(); PanneauRoute(mb, d, titre, sous, acier); Fini("Panneau d'entrée", mb, d, s.g, k.o, k.R);
            }
            foreach (float f in new[] { -1f, 1f })
            {
                var mb = Dessin(); var d = Dur(); Vector3 av = default; bool ok = false; int n = 0; float t0 = 0f;
                for (float z = -3f; z < loin; z += 2.6f)
                {
                    // le poteau suit la chaussée : premier point à plus de 5 m de son axe
                    Vector3 v = default; bool bon = false; for (float x = 4.8f; x < 13f && !bon; x += 0.6f) { v = e.V(f * x, 0f, z); bon = RoadDistAt(v.x, v.z) > 5f; }
                    v.y = HeightAt(v.x, v.z); bon &= v.y > 0.8f && Vide(v, new Vector3(0.5f, 1.4f, 0.5f), 0f); if (bon) foreach (var o in s.pris) if ((o.c - new Vector2(v.x, v.z)).magnitude < Mathf.Max(o.l, o.d) / 2f + 0.5f) { bon = false; break; }
                    float h = Hach(v.x, v.z); if (h < 0.12f) bon = false; if (!bon) { ok = false; continue; }
                    Vector3 p = v - e.o, haut = p + new Vector3((h - 0.5f) * 0.3f, acier ? 1.75f : 1.3f, (Hach(v.z, v.x) - 0.5f) * 0.3f);
                    if (acier) { Tube(mb, h > 0.6f ? RI : AC, p + Vector3.down * 0.4f, haut, 0.035f, 0.035f, 7); Barre(mb, RI, haut, haut + e.R * new Vector3(f * 0.28f, 0.26f, 0f), 0.04f); } else Tube(mb, BO, p + Vector3.down * 0.4f, haut, 0.09f, 0.07f, 7, 2f, true);
                    if (ok && (p - av).magnitude < 4.2f)
                    {
                        Vector3 a0 = av + Vector3.up * t0, b0 = haut; Vector3 A(float t) => Vector3.Lerp(av, a0, t); Vector3 C(float t) => Vector3.Lerp(p, b0, t);
                        if (acier) { foreach (float t in new[] { 0.25f, 0.55f, 0.8f, 0.98f }) if (Hach(v.x + t, 5f) > 0.22f) Cable(mb, RI, A(t), C(t), 0.05f + 0.12f * Hach(t, v.z), 0.018f, 4); }
                        else foreach (float t in new[] { 0.42f, 0.86f }) { float r = Hach(v.x + t * 9f, v.z); if (r < 0.18f) continue; Vector3 u = A(t), w = C(t); if (r < 0.36f) w = Vector3.Lerp(p, u, 0.2f) + Vector3.up * 0.08f; Tube(mb, BO, u, w, 0.05f, 0.042f, 6, 2f, true); }
                        Vector3 q = p - av; Bloc(d, 0, (av + p) / 2f + Vector3.up * 0.6f, new Vector3(0.1f, 1.2f, q.magnitude), Quaternion.LookRotation(q));
                    }
                    av = p; t0 = haut.y - p.y; ok = true; n++;
                }
                if (n > 2) Fini("Clôture du chemin", mb, d, s.g, e.o, Quaternion.identity);
            }
            Vector3 m = e.V(0f, 0f, loin * 0.62f); coupes.Add((new Vector2(m.x, m.z), e.lacet, 24f, loin * 1.5f));
        }

        // ============================================================ CARRIÈRE SAINT-ROCH
        /// Front de taille : deux gradins de roche sciée, traces de forage, éboulis au pied. Large de L selon x, le vide vers +z.
        static void Front(MeshBuilder mb, float L, float haut, System.Random h, System.Func<float, float, float> G)
        {
            float o = (float)h.NextDouble() * 60f; float Br(float x, float y) => Mathf.PerlinNoise(o + x, o * 0.7f + y) - 0.5f;
            // profil (z, part de hauteur) : pied, premier gradin, banquette, second gradin, crête, retombée
            Vector2[] p = { new Vector2(4.2f, 0f), new Vector2(3.7f, 0.2f), new Vector2(3.55f, 0.47f), new Vector2(1.3f, 0.5f), new Vector2(0.9f, 0.74f), new Vector2(0.75f, 0.99f), new Vector2(-1.2f, 1f), new Vector2(-3.4f, 0.72f), new Vector2(-6f, 0f) }; const int S = 34; int V = (p.Length - 1) * 3;
            Vector3 P(int i, int j)
            {
                float u = i / (float)S, x = (u - 0.5f) * L, t = j / 3f; int k = Mathf.Min(p.Length - 2, (int)t); Vector2 q = Vector2.Lerp(p[k], p[k + 1], t - k);
                // blocs sciés : le parement avance et recule par pans, avec des arêtes franches
                float pan = Mathf.Floor(x / 2.3f + Mathf.Floor(q.y * 4f) * 0.37f), saut = (Mathf.PerlinNoise(o + pan * 3.7f, Mathf.Floor(q.y * 4f) * 1.9f) - 0.5f) * 1.5f, bord = Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.9f)), nat = j < V - 2 ? 1f : 0f;
                float y = q.y * haut * bord * (1f + 0.22f * Br(x * 0.22f, q.y * 2f)), z = q.x * (0.5f + 0.5f * bord) + saut * nat * bord + Br(x * 1.3f, y * 1.3f) * 0.45f; x += Br(y * 1.1f, x) * 0.5f; return new Vector3(x, G(x, z) * (1f - q.y * 0.6f) + y - (q.y < 0.01f ? 0.5f : 0f), z);
            }
            // le maillage tourne toujours dans le même sens : la normale de chaque triangle sort du rocher
            void T(Vector3 a, Vector3 b, Vector3 c) { Vector3 n = Vector3.Cross(b - a, c - a).normalized; if (n == Vector3.zero) return; bool plat = Mathf.Abs(n.y) > 0.6f; Vector2 U(Vector3 v) => (plat ? new Vector2(v.x, v.z) : new Vector2(v.x, v.y)) / 3f; foreach (Vector3 v in new[] { a, b, c }) { mb.Sub[0].Add(mb.V.Count); mb.V.Add(v); mb.N.Add(n); mb.UV.Add(U(v)); } }
            for (int i = 0; i < S; i++) for (int j = 0; j < V; j++) { Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); T(a, b, c); T(a, c, d); }
        }

        void Carriere3(Site s)
        {
            if (Entree(s.p, s.p.radius * 1.02f, out Cadre e)) { Jalonner(s, e, "CARRIERE SAINT-ROCH", "DANGER - TIRS DE MINES", true, 34f); Eclairer(e.V(5.2f, 3.4f, 1f), 400f, 12f, s.g); }
            // front de taille dans le relief le plus haut du pourtour, hors des routes
            float mieux = float.MinValue; Cadre f = default; Vector3 o = s.p.position;
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f; Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward, c = o + dir * (s.p.radius + 7f); float h = 0f; bool bon = true;
                for (int k = -2; k <= 2 && bon; k++) foreach (float z in new[] { -5f, 0f, 7f }) { Vector3 v = c + Quaternion.Euler(0f, a, 0f) * new Vector3(k * 6.5f, 0f, z); float y = HeightAt(v.x, v.z); h += y / 15f; if (RoadDistAt(v.x, v.z) < 9f || y < 1.5f || Mathf.Abs(y - o.y) > 9f) { bon = false; break; } Poi autre = PoiNear(v.x, v.z, 6f); if (autre != null && autre != s.p) { bon = false; break; } }
                if (!bon || h <= mieux) continue; c.y = HeightAt(c.x, c.z); if (!Vide(c, new Vector3(27f, 6f, 9f), a + 180f)) continue; mieux = h; f = new Cadre(this, c, a + 180f);
            }
            if (mieux > float.MinValue)
            {
                var mb = new MeshBuilder(1); Cadre c = f; Front(mb, 28f, 7.6f, s.h, (x, z) => c.Sol(x, z)); Forme("Front de taille", mb, s.g, c.o, c.R, new[] { mGravier }, true); coupes.Add((new Vector2(c.o.x, c.o.z), c.lacet, 31f, 17f)); Physics.SyncTransforms();
                var b = Dessin(); var d = Dur(); float U(float i, float j) => i + (j - i) * Al(s.h);
                // blocs équarris au pied, trous de mine, échelle
                for (int i = 0; i < 15; i++) { float x = U(-11.5f, 11.5f), z = U(5f, 8.5f), l = U(0.7f, 1.7f); Vector3 v = c.V(x, 0f, z); if (RoadDistAt(v.x, v.z) < 5f || !Vide(new Vector3(v.x, HeightAt(v.x, v.z), v.z), new Vector3(l, 0.8f, 0.9f), c.lacet)) continue; Vector3 q = new Vector3(x, c.Sol(x, z) + 0.28f, z), t = new Vector3(l, U(0.6f, 0.9f), U(0.7f, 1f)); Quaternion r = Quaternion.Euler(U(-5f, 5f), U(0f, 180f), U(-4f, 4f)); Bloc(b, BE, q, t, r, 1.6f); Bloc(d, 0, q, t, r); for (int k = 0; k < 4; k++) Bloc(b, NO, q + r * new Vector3(-t.x * 0.36f + k * t.x * 0.24f, 0.08f, t.z / 2f + 0.004f), new Vector3(0.035f, t.y * 0.62f, 0.008f), r); }
                Fini("Blocs équarris", b, d, s.g, c.o, c.R);
            }
        }

        // ============================================================ RANCH DES TROIS-CHÊNES
        /// Squelette de bovin blanchi : échine, côtes à demi enfouies, crâne et cornes, os épars. Couché le long de z.
        static void Carcasse(MeshBuilder mb, int os, Vector3 o, float lacet, float k)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 4f); Vector3 V(float x, float y, float z) => o + q * new Vector3(x, y, z) * k;
            for (int i = 0; i < 13; i++) { float z = -0.95f + i * 0.14f; Vector3 S(int j) { float w = -0.95f + j * 0.14f; return V(0.03f * Mathf.Sin(j * 1.7f), 0.5f - 0.32f * w * w - (w > 0.6f ? (w - 0.6f) * 0.5f : 0f), w); } Tube(mb, os, S(i), S(i + 1), 0.045f * k, 0.045f * k, 6); if (i > 1) Barre(mb, os, S(i), S(i) + q * new Vector3(0f, 0.12f, -0.03f) * k, 0.025f * k); }
            for (int i = 0; i < 9; i++) foreach (float s in new[] { -1f, 1f }) { if (i == 3 && s > 0f || i == 7 && s < 0f) continue; float z = -0.35f + i * 0.115f, r = 0.36f - 0.05f * Mathf.Abs(i - 4) * 0.8f; Vector3 C(float a) => V(s * Mathf.Sin(a) * r, 0.5f - 0.32f * z * z - (1f - Mathf.Cos(a)) * 0.31f, z + 0.05f * a); for (int j = 0; j < 5; j++) Tube(mb, os, C(j * 0.44f), C((j + 1) * 0.44f), (0.02f - 0.0016f * j) * k, (0.0184f - 0.0016f * j) * k, 5); }
            Bloc(mb, os, V(0f, 0.3f, -0.85f), new Vector3(0.34f, 0.12f, 0.22f) * k, q * Quaternion.Euler(24f, 0f, 0f), 1f);
            // crâne, orbites, cornes
            Vector3 c = V(0.12f, 0.17f, 1.22f); Quaternion t = q * Quaternion.Euler(14f, 26f, 8f); Tube(mb, os, c - t * Vector3.forward * 0.14f * k, c + t * Vector3.forward * 0.06f * k, 0.115f * k, 0.13f * k, 9, 1f, true); Tube(mb, os, c + t * Vector3.forward * 0.06f * k, c + t * Vector3.forward * 0.42f * k, 0.12f * k, 0.065f * k, 9, 1f, true);
            foreach (float s in new[] { -1f, 1f }) { Bloc(mb, NO, c + t * new Vector3(s * 0.105f, 0.04f, 0.07f) * k, new Vector3(0.05f, 0.05f, 0.06f) * k, t); Vector3 a = c + t * new Vector3(s * 0.1f, 0.07f, -0.1f) * k, b = c + t * new Vector3(s * 0.32f, 0.12f, -0.1f) * k; Tube(mb, os, a, b, 0.035f * k, 0.027f * k, 7); Tube(mb, os, b, c + t * new Vector3(s * 0.42f, 0.3f, -0.05f) * k, 0.027f * k, 0.006f * k, 7); }
            for (int i = 0; i < 6; i++) { float a = i * 1.9f, r = 0.65f + 0.17f * i; Vector3 p = V(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r - 0.2f), d = q * new Vector3(Mathf.Cos(i * 2.7f), 0.03f, Mathf.Sin(i * 2.7f)) * (0.16f + 0.03f * (i % 3)) * k; Tube(mb, os, p - d, p + d, 0.022f * k, 0.022f * k, 6, 1f, true); foreach (float e in new[] { -1f, 1f }) Tube(mb, os, p + d * e, p + d * e * 1.2f, 0.036f * k, 0.03f * k, 6, 1f, true); }
        }

        void Ranch3(Site s, Plan q)
        {
            int n = 0;
            foreach (Vector2 porte in q.portes)
            {
                Vector3 v = q.V(porte.x, porte.y), dehors = q.R * new Vector3(porte.x, 0f, porte.y).normalized; if (Mathf.Abs(porte.x) > Mathf.Abs(porte.y)) dehors = q.R * new Vector3(Mathf.Sign(porte.x), 0f, 0f); else dehors = q.R * new Vector3(0f, 0f, Mathf.Sign(porte.y));
                bool route = false; for (float a = -35f; a <= 35f && !route; a += 5f) { Vector3 w = v + Quaternion.Euler(0f, a, 0f) * dehors * 16f; route = RoadDistAt(w.x, w.z) < 3f; }
                bool face = n == 0; n++; if (!route && !face) continue; v.y = HeightAt(v.x, v.z);
                Jalonner(s, new Cadre(this, v, Mathf.Atan2(dehors.x, dehors.z) * Mathf.Rad2Deg), "RANCH DES TROIS-CHENES", face ? "BETAIL - FERMEZ LA BARRIERE" : null, false, face ? 40f : 22f);
            }
            Cadre c0 = new Cadre(this, new Vector3(q.V(0f, -41f).x, q.p.position.y, q.V(0f, -41f).z), Quaternion.Euler(0f, q.quart * 90f + 180f, 0f).eulerAngles.y);
            // crâne sur l'arche, lanterne, charrette et bidons près de l'entrée, bête morte dans l'enclos
            Eclairer(c0.V(-3.4f, 3.6f, 0.4f), 300f, 11f, s.g);
            if (Poser(s, c0, 9.5f, -3f, 12f, 2.4f, 4f, 1.8f, out Cadre k, 4.6f)) { var mb = Dessin(); var d = Dur(); Charrette(mb, d); Fini("Charrette", mb, d, s.g, k.o, k.R); }
            foreach (var (x, z, a) in new[] { (-17f, -29f, 40f), (-33f, 31f, 210f), (9f, -52f, 120f) })
            {
                Vector3 v = q.V(x, z); var w = new Cadre(this, new Vector3(v.x, HeightAt(v.x, v.z), v.z), q.quart * 90f); if (!Poser(s, w, 0f, 0f, a, 1.8f, 3f, 0.9f, out Cadre b, 4.6f)) continue;
                var mb = Dessin(); Carcasse(mb, PL, Vector3.up * -0.04f, 0f, 1.15f); Fin("Carcasse", mb, s.g, b.o, b.R, false);
            }
        }

        /// Charrette à ridelles, une roue cassée : la caisse penche.
        static void Charrette(MeshBuilder mb, MeshBuilder d)
        {
            Quaternion q = Quaternion.Euler(3f, 0f, -9f); Vector3 o = new Vector3(0f, 0.62f, 0f); Vector3 V(float x, float y, float z) => o + q * new Vector3(x, y, z);
            for (int k = 0; k < 6; k++) Planche(mb, BO, V(-0.62f + k * 0.25f, 0.1f, 0f), new Vector3(0.23f, 0.05f, 2.7f), q); foreach (float s in new[] { -1f, 1f }) { Poutre(mb, BO, V(s * 0.5f, 0f, -1.35f), V(s * 0.42f, -0.12f, 3.1f), 0.1f); for (int k = 0; k < 5; k++) Poutre(mb, BO, V(s * 0.72f, 0.1f, -1.2f + 0.6f * k), V(s * 0.88f, 0.72f, -1.2f + 0.6f * k), 0.05f); foreach (float y in new[] { 0.35f, 0.66f }) Planche(mb, BO, V(s * (0.72f + 0.16f * (y - 0.1f) / 0.62f), y, 0f), new Vector3(0.035f, 0.16f, 2.6f), q * Quaternion.Euler(0f, 0f, -s * 14f)); }
            Poutre(mb, BO, V(-0.95f, -0.08f, 0f), V(0.95f, -0.08f, 0f), 0.11f); Bloc(d, 0, V(0f, 0.3f, 0f), new Vector3(1.7f, 0.8f, 2.7f), q);
            void Roue_(Vector3 c, Quaternion r, float part) { int n = Mathf.RoundToInt(12 * part); for (int k = 0; k < n; k++) { Vector3 R(int i) => c + r * new Vector3(0f, Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f)) * 0.56f; Vector3 a = R(k), b = R(k + 1); Poutre(mb, BO, a, b, 0.08f); Barre(mb, RI, a + (a - c) * 0.08f, b + (b - c) * 0.08f, 0.05f); if (k % 2 == 0) Poutre(mb, BO, c, a, 0.05f); } Tube(mb, BO, c - r * Vector3.right * 0.12f, c + r * Vector3.right * 0.12f, 0.1f, 0.1f, 10, 1f, true); }
            Roue_(V(-0.98f, -0.06f, 0f), q, 1f); Roue_(new Vector3(1.25f, 0.1f, 0.5f), Quaternion.Euler(0f, 30f, 82f), 0.7f);
            for (int k = 0; k < 7; k++) Bloc(mb, PA, V(-0.4f + 0.13f * k, 0.22f + 0.05f * (k % 3), -0.9f + 0.27f * k), new Vector3(0.7f, 0.16f, 0.5f), q * Quaternion.Euler(7f * (k % 3), 40f * k, 5f));
        }

        // ============================================================ TERRES SAUVAGES : marais et terres arides
        /// Touffe de roseaux : tiges et feuilles longues et pliées, quelques massettes.
        static void Roseaux(MeshBuilder mb, Vector3 o, float k, System.Random h)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble(); int n = 9 + h.Next(6);
            for (int i = 0; i < n; i++)
            {
                float a = U(0f, 6.28f), r = U(0f, 0.32f), H = U(1.1f, 2.1f) * k; Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), p = o + dir * r, t = new Vector3(-dir.z, 0f, dir.x); float pli = U(0.12f, 0.55f), w = U(0.012f, 0.024f);
                Vector3 S(float u) => p + Vector3.up * H * (u - 0.22f * pli * u * u * u) + dir * H * pli * u * u; Vector3 N = (dir + Vector3.up * 0.7f).normalized;
                for (int j = 0; j < 3; j++) { float u0 = j / 3f, u1 = (j + 1) / 3f, w0 = w * (1f - u0 * u0), w1 = w * (1f - u1 * u1); mb.Quad(0, S(u0) - t * w0, S(u0) + t * w0, S(u1) + t * w1, S(u1) - t * w1, N); }
                if (i % 4 == 0) { Vector3 q = p + new Vector3(U(-0.1f, 0.1f), 1.75f * k, U(-0.1f, 0.1f)); mb.Quad(0, p - t * 0.007f, p + t * 0.007f, q + t * 0.005f, q - t * 0.005f, N); mb.Quad(0, p - dir * 0.007f, p + dir * 0.007f, q + dir * 0.005f, q - dir * 0.005f, N); Tube(mb, 1, q + Vector3.down * 0.24f, q, 0.022f, 0.02f, 5, 1f, true); }
            }
        }

        /// Arbuste épineux desséché : branches qui se divisent, en rubans croisés.
        static void Epineux(MeshBuilder mb, Vector3 o, float k, System.Random h)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble();
            void Br(Vector3 p, Vector3 d, float l, float w, int n) { Vector3 q = p + d * l; Fil(mb, 0, p, q, w); if (n == 0) return; int c = n == 3 ? 1 : 3; for (int i = 0; i < c; i++) Br(Vector3.Lerp(p, q, U(0.55f, 1f)), (d + new Vector3(U(-0.85f, 0.85f), U(-0.35f, 0.6f), U(-0.85f, 0.85f))).normalized, l * U(0.55f, 0.8f), w * 0.62f, n - 1); }
            int m = 5 + h.Next(3); for (int i = 0; i < m; i++) { float a = i * 6.283f / m + U(-0.4f, 0.4f); Br(o + Vector3.down * 0.04f, new Vector3(Mathf.Cos(a), U(0.5f, 1.5f), Mathf.Sin(a)).normalized, U(0.28f, 0.42f) * k, 0.03f * k, 2); }
        }

        void Sauvage()
        {
            Transform g = Group("Terres sauvages"); var veille = new GameObject("Veille").AddComponent<DecorSauvage>(); veille.gameObject.hideFlags = Hide; veille.transform.SetParent(g, false);
            var gene = new Dictionary<long, List<Vector2>>(); long Cle(float x, float z) => (long)Mathf.FloorToInt(x / 8f) * 100000L + Mathf.FloorToInt(z / 8f);
            void Note(float x, float z) { long k = Cle(x, z); if (!gene.TryGetValue(k, out var l)) gene[k] = l = new List<Vector2>(); l.Add(new Vector2(x, z)); }
            foreach (var l in new[] { Crates, Barrels, Sulfur, Berries, Mushrooms, Amanitas, Nettles, Ores, Rocks }) foreach (Transform t in l) if (t != null) Note(t.position.x, t.position.z); foreach (Fixture f in Fixtures) Note(f.pos.x, f.pos.z); foreach (Post f in SoldierPosts) Note(f.pos.x, f.pos.z); foreach (Vector4 w in Wilds) Note(w.x, w.z);
            var arbres = new Dictionary<long, List<Vector2>>(); if (Terrain != null) foreach (TreeInstance t in Terrain.terrainData.treeInstances) { float x = t.position.x * size - half, z = t.position.z * size - half; long k = Cle(x, z); if (!arbres.TryGetValue(k, out var l)) arbres[k] = l = new List<Vector2>(); l.Add(new Vector2(x, z)); }
            bool Loin(Dictionary<long, List<Vector2>> d, float x, float z, float r) { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (d.TryGetValue(Cle(x + i * 8f, z + j * 8f), out var l)) foreach (Vector2 v in l) if ((v - new Vector2(x, z)).sqrMagnitude < r * r) return false; return true; }
            Mares(g, veille, (x, z, r) => Loin(gene, x, z, r)); Secheresse(g, veille, (x, z, r) => Loin(gene, x, z, r), (x, z, r) => Loin(arbres, x, z, r));
        }

        /// Eau stagnante dans les creux naturels du marais : 45 cm de fond au plus (on y marche), rien n'est creusé.
        void Mares(Transform g, DecorSauvage veille, System.Func<float, float, float, bool> libre)
        {
            const float Fond = 0.42f; const int Maxi = 170; int n = heightRes, nb = 0; var pris = new HashSet<int>(); var h = new System.Random(seed * 7919 + 31 * 104729 + 17);
            for (int i = 2; i < n - 2; i++)
                for (int j = 2; j < n - 2; j++)
                {
                    float b = hm[i, j]; if (b < 1.05f || b > 9.5f || pris.Contains(i * n + j)) continue; float x = j * Cell - half, z = i * Cell - half; if (BiomeAt(x, z) != Biome.Marsh || PoiNear(x, z, 3f) != null || RoadDistAt(x, z) < 6f) continue;
                    bool creux = true; for (int u = -1; u <= 1 && creux; u++) for (int v = -1; v <= 1; v++) if (hm[i + u, j + v] < b) { creux = false; break; } if (!creux) continue;
                    // on remplit de proche en proche jusqu'au débordement, à la profondeur permise ou à une route
                    var file = new SortedSet<(float, int)> { (b, i * n + j) }; var vu = new HashSet<int> { i * n + j }; var eau = new List<int>(); float niveau = b;
                    while (file.Count > 0)
                    {
                        var (w, c) = file.Min; file.Remove(file.Min); if (w < niveau - 1e-5f) break; niveau = Mathf.Max(niveau, w); int ci = c / n, cj = c % n; if (niveau > b + Fond || eau.Count >= Maxi || RoadDistAt(cj * Cell - half, ci * Cell - half) < 5f) break; eau.Add(c);
                        for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++) { int a = ci + u, e = cj + v; if ((u != 0 || v != 0) && a > 0 && e > 0 && a < n - 1 && e < n - 1 && vu.Add(a * n + e)) file.Add((hm[a, e], a * n + e)); }
                    }
                    niveau = Mathf.Min(niveau, b + Fond) - 0.012f; eau.RemoveAll(c => hm[c / n, c % n] >= niveau); if (niveau - b < 0.09f || eau.Count < 3) continue; foreach (int c in eau) pris.Add(c);
                    Mare(g, veille, eau, niveau, h, libre); if (++nb >= 60) return;
                }
        }

        void Mare(Transform g, DecorSauvage veille, List<int> eau, float niveau, System.Random h, System.Func<float, float, float, bool> libre)
        {
            int n = heightRes; Vector3 m = Vector3.zero; foreach (int c in eau) m += new Vector3(c % n * Cell - half, niveau, c / n * Cell - half) / eau.Count; m.y = niveau; var carres = new HashSet<int>(); foreach (int c in eau) foreach (int e in new[] { c, c - 1, c - n, c - n - 1 }) carres.Add(e);
            var nappe = new MeshBuilder(1); var tiges = new MeshBuilder(2); float R = 0f; float U(float a, float b) => a + (b - a) * (float)h.NextDouble(); int touffes = 0; var bord = new List<Vector3>(); float ph = U(0f, 50f);
            foreach (int c in carres)
            {
                Vector3 P(int u, int v) => new Vector3((c % n + v) * Cell - half - m.x, 0f, (c / n + u) * Cell - half - m.z); Vector2 T(Vector3 v) => new Vector2(v.x + m.x, v.z + m.z) / 3f; Vector3 a = P(0, 0), b = P(0, 1), d = P(1, 1), e = P(1, 0);
                nappe.Quad(0, a, b, d, e, Vector3.up, T(a), T(b), T(d), T(e)); R = Mathf.Max(R, d.magnitude, a.magnitude);
                // roseaux sur la berge et dans les hauts-fonds, par massifs : une partie de la rive reste ouverte
                for (int k = 0; k < 3 && touffes < 60; k++) { float x = a.x + U(0f, Cell), z = a.z + U(0f, Cell), f = HeightAt(x + m.x, z + m.z) - niveau; if (f > 0.1f || f < -0.3f) continue; if (f > -0.07f && k == 0) bord.Add(new Vector3(x, f, z)); if (Mathf.PerlinNoise(ph + (x + m.x) / 5f, (z + m.z) / 5f) < 0.47f || !libre(x + m.x, z + m.z, 1f)) continue; Roseaux(tiges, new Vector3(x, f - 0.03f, z), U(0.75f, 1.1f), h); touffes++; }
            }
            GameObject o = Forme("Mare", nappe, g, m, Quaternion.identity, new[] { mEauMorte }); Portee(o, 260f, false); veille.Suivre(o, m, R + 1.5f);
            if (touffes > 0) { if (tiges.Sub[1].Count == 0) tiges.Sub.RemoveAt(1); GameObject t = Forme("Roseaux", tiges, g, m, Quaternion.identity, tiges.Sub.Count > 1 ? new[] { mRoseau, mBoisSec } : new[] { mRoseau }); Portee(t, 95f, false); veille.Suivre(t, m, R + 1.5f); }
            // troncs morts à demi noyés
            int troncs = Mathf.Clamp(eau.Count / 14, 0, 3); for (int k = 0; k < 8 && troncs > 0 && bord.Count > 0; k++)
            {
                Vector3 v = bord[h.Next(bord.Count)] * 0.86f + m; float lacet = U(0f, 360f), ech = U(0.8f, 1.2f); if (!libre(v.x, v.z, 2.2f)) continue; GameObject t = Vegetation.Has("dead_tree_trunk_02") ? Vegetation.Prefab("dead_tree_trunk_02", g) : null; if (t == null) break;
                t.name = "Tronc noyé"; t.transform.SetPositionAndRotation(new Vector3(v.x, Mathf.Min(HeightAt(v.x, v.z), niveau) - 0.06f, v.z), Quaternion.Euler(U(-7f, 7f), lacet, U(-5f, 5f))); t.transform.localScale = t.transform.localScale * ech;
                MeshFilter mf = t.GetComponentInChildren<MeshFilter>(); if (mf != null && mf.sharedMesh != null) { BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size * 0.8f; }
                PropLibrary.TuneLods(t, t.GetComponent<LODGroup>(), null, 2f); veille.Suivre(t, t.transform.position, 4f); troncs--;
            }
        }

        /// Terres arides : épineux secs par taches, carcasses, clôtures couchées, épaves au bord des routes.
        void Secheresse(Transform g, DecorSauvage veille, System.Func<float, float, float, bool> libre, System.Func<float, float, float, bool> sansArbre)
        {
            var h = new System.Random(seed * 7919 + 32 * 104729 + 17); float U(float a, float b) => a + (b - a) * (float)h.NextDouble(); float ph = U(0f, 90f);
            var secs = new Dictionary<(int, int), (MeshBuilder mb, Vector3 o)>(); int buissons = 0, os = 0, clos = 0, epaves = 0; string[] autos = { "sf_epave_pickup", "sf_epave_berline", "sf_epave_suv", "sf_epave_berline2" }; var pris = new List<Vector2>();
            bool Isole(float x, float z, float r) { foreach (Vector2 v in pris) if ((v - new Vector2(x, z)).magnitude < r) return false; return true; }
            for (int essai = 0; essai < 14000; essai++)
            {
                float x = U(-half + 20f, half - 20f), z = U(-half + 20f, half - 20f), sorte = U(0f, 1f); if (BiomeAt(x, z) != Biome.Arid) continue; float y = HeightAt(x, z), route = RoadDistAt(x, z); if (y < 1.6f || route < 4.6f || PoiNear(x, z, 4f) != null || SlopeAt(x, z) > 0.55f || !libre(x, z, 1.6f)) continue;
                Vector3 p = new Vector3(x, y, z);
                if (sorte < 0.86f)
                {
                    if (buissons >= 320 || Mathf.PerlinNoise(ph + x / 26f, ph + z / 26f) < 0.46f || !sansArbre(x, z, 1.1f)) continue; var k = (Mathf.FloorToInt(x / 48f), Mathf.FloorToInt(z / 48f)); if (!secs.TryGetValue(k, out var s)) { s = (new MeshBuilder(1), new Vector3((k.Item1 + 0.5f) * 48f, y, (k.Item2 + 0.5f) * 48f)); secs[k] = s; }
                    Epineux(s.mb, p - s.o, U(0.8f, 1.7f), h); buissons++;
                }
                else if (sorte < 0.9f)
                {
                    if (os >= 8 || route < 7f || !Isole(x, z, 90f) || !sansArbre(x, z, 2f)) continue; var mb = Dessin(); Carcasse(mb, PL, Vector3.up * -0.05f, 0f, U(0.95f, 1.15f)); GameObject o = Fin("Carcasse", mb, g, p, Quaternion.FromToRotation(Vector3.up, NormaleSol(x, z)) * Quaternion.Euler(0f, U(0f, 360f), 0f), false); Portee(o, 85f); veille.Suivre(o, p, 3f); pris.Add(new Vector2(x, z)); os++;
                }
                else if (sorte < 0.95f)
                {
                    if (clos >= 10 || route < 6f || !Isole(x, z, 60f)) continue; var mb = Dessin(); if (!ClotureTombee(mb, p, U(0f, 360f), h, libre, sansArbre)) continue; GameObject o = Fin("Clôture couchée", mb, g, p, Quaternion.identity, false); Portee(o, 110f, false); veille.Suivre(o, p, 12f); pris.Add(new Vector2(x, z)); clos++;
                }
                else
                {
                    if (epaves >= 8 || route < 5.6f || route > 14f || !Isole(x, z, 110f) || !sansArbre(x, z, 3f) || !libre(x, z, 4f)) continue; GameObject o = AuTerrain(autos[epaves % 4], x, z, U(0f, 360f), g, true); if (o == null) continue; veille.Suivre(o, p, 5f); pris.Add(new Vector2(x, z)); epaves++;
                }
            }
            foreach (var s in secs.Values) { GameObject o = Forme("Épineux secs", s.mb, g, s.o, Quaternion.identity, new[] { mBoisSec }); Portee(o, 90f, false); }
        }

        /// File de piquets penchés ou couchés, fil de fer détendu ; faux si la place manque.
        bool ClotureTombee(MeshBuilder mb, Vector3 o, float lacet, System.Random h, System.Func<float, float, float, bool> libre, System.Func<float, float, float, bool> sansArbre)
        {
            float U(float a, float b) => a + (b - a) * (float)h.NextDouble(); var pieds = new List<Vector3>(); float a0 = lacet; Vector3 v = Vector3.zero;
            for (int i = 0; i < 9; i++) { float x = o.x + v.x, z = o.z + v.z, y = HeightAt(x, z); if (y < 1.4f || RoadDistAt(x, z) < 5f || PoiNear(x, z, 2f) != null || !libre(x, z, 1f) || !sansArbre(x, z, 0.8f) || (i > 0 && Mathf.Abs(y - o.y - pieds[i - 1].y) > 1f)) break; pieds.Add(new Vector3(v.x, y - o.y, v.z)); a0 += U(-5f, 5f); v += Quaternion.Euler(0f, a0, 0f) * Vector3.forward * U(2.4f, 2.9f); }
            if (pieds.Count < 5) return false; Vector3[] tete = new Vector3[pieds.Count];
            for (int i = 0; i < pieds.Count; i++) { bool couche = h.NextDouble() < 0.35; Quaternion q = Quaternion.Euler(0f, U(0f, 360f), 0f) * Quaternion.Euler(couche ? U(74f, 86f) : U(2f, 24f), 0f, 0f); tete[i] = pieds[i] + q * Vector3.up * 1.35f; if (couche) tete[i].y = HeightAt(o.x + tete[i].x, o.z + tete[i].z) - o.y + 0.08f; Tube(mb, BO, pieds[i] - (tete[i] - pieds[i]).normalized * (couche ? 0.05f : 0.35f), tete[i], 0.075f, 0.06f, 7, 2f, true); }
            for (int i = 0; i + 1 < pieds.Count; i++) foreach (float t in new[] { 0.4f, 0.68f, 0.93f }) if (h.NextDouble() < 0.8) { Vector3 a = Vector3.Lerp(pieds[i], tete[i], t), b = Vector3.Lerp(pieds[i + 1], tete[i + 1], t); float f = Mathf.Min(U(0.05f, 0.4f), Mathf.Max(0.02f, (a.y - pieds[i].y + b.y - pieds[i + 1].y) / 2f - 0.05f)); Cable(mb, RI, a, b, f, 0.016f, 5); }
            return true;
        }
    }

    /// <summary>Range le décor sauvage quand un joueur bâtit dessus : une mare ou une épave ne traverse jamais une base.</summary>
    public sealed class DecorSauvage : MonoBehaviour
    {
        readonly List<(GameObject o, Vector3 c, float r)> liste = new List<(GameObject, Vector3, float)>(); int tour;

        public void Suivre(GameObject o, Vector3 c, float r) { if (o != null) liste.Add((o, c, r)); }

        void Update()
        {
            // un seul élément par image : le coût reste invisible même avec de grandes bases
            if (liste.Count == 0) return; tour = (tour + 1) % liste.Count; var (o, c, r) = liste[tour]; if (o == null) return; bool pris = false;
            foreach (BuildingBlock b in BuildingBlock.All) { if (b == null) continue; Vector3 v = b.transform.position - c; if (v.x * v.x + v.z * v.z < r * r && Mathf.Abs(v.y) < 6f) { pris = true; break; } }
            if (o.activeSelf == pris) o.SetActive(!pris);
        }
    }
}
