using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Deuxième passe sur les lieux pauvres : camp des nomades, quarantaine, station radio, plateformes, épuration, triage, décharge, dôme, hôpital, supermarché.
    /// Tout vient en dernier, avec un tirage propre à chaque lieu : aucune caisse, aucun arbre, aucun minerai, aucun personnage ne change de place.
    /// </summary>
    public partial class WorldGenerator
    {
        // Constructions du joueur dans une partie faite avant cette passe : le lieu où il a bâti garde son ancien dessin.
        // Bit 2 du numéro de règles : la question a été réglée pour cette partie ; bits 3 à 7 : lieux à laisser tels quels.
        public static readonly List<Vector3> Bases = new List<Vector3>();
        public static int BasesGraine = -1;
        static readonly string[] enrichis = { "nomades", "camp", "radio", "plateforme", "petite_plateforme", "epuration", "gare", "decharge", "dome", "hopital", "supermarche" };

        void Enrichir()
        {
            if (monde < 2 || !Reel || Kenney.On) return;
            Palette_();
            if (mGravier == null) { mGravier = Photo("T_rock", null, 0.08f); Mats.Tiling(mGravier, new Vector2(1f, 1f)); }
            if ((monde & 4) == 0 && BasesGraine == seed)
            {
                for (int i = 0; i < enrichis.Length; i++)
                {
                    Poi q = Pois.Find(x => x.id == enrichis[i]); if (q == null) continue;
                    foreach (Vector3 v in Bases) if (new Vector2(v.x - q.position.x, v.z - q.position.z).magnitude < q.radius * 1.2f + 4f) monde |= 1 << (3 + i % 5);
                }
                monde |= 4;
            }
            foreach (Poi p in Pois)
            {
                int i = System.Array.IndexOf(enrichis, p.id); if (i < 0 || (monde >> (3 + i % 5) & 1) != 0 || plans.ContainsKey(p.id)) continue;
                Transform g = _root.Find(p.displayName); if (g == null) continue;
                Site s = Reperer(p, g, i);
                switch (p.id)
                {
                    case "nomades": Nomades2(s); break;
                    case "camp": Quarantaine2(s); break;
                    case "radio": Radio2(s); break;
                    case "plateforme": case "petite_plateforme": Plateforme2(s); break;
                    case "epuration": Epuration2(s); break;
                    case "gare": Triage2(s); break;
                    case "decharge": Decharge2(s); break;
                    case "dome": Dome2(s); break;
                    case "hopital": Hopital2(s); break;
                    case "supermarche": Supermarche2(s); break;
                }
                Physics.SyncTransforms();
            }
        }

        // ============================================================ repérage et mise en place
        /// Un lieu en cours d'aménagement : ce qu'il faut laisser libre (caisses, machines, portes, personnages) et ce qui vient d'être posé.
        sealed class Site
        {
            public Poi p; public Transform g; public System.Random h;
            public readonly List<(Vector2 c, float r)> libres = new List<(Vector2, float)>();
            public readonly List<(Vector2 c, float lacet, float l, float d)> pris = new List<(Vector2, float, float, float)>();
        }

        /// Repère local posé au sol : x à droite, z devant.
        readonly struct Cadre
        {
            public readonly WorldGenerator w; public readonly Vector3 o; public readonly float lacet; public readonly Quaternion R;
            public Cadre(WorldGenerator w, Vector3 o, float lacet) { this.w = w; this.o = o; this.lacet = lacet; R = Quaternion.Euler(0f, lacet, 0f); }
            public Vector3 V(float x, float y, float z) => o + R * new Vector3(x, y, z);
            public float Sol(float x, float z) { Vector3 v = V(x, 0f, z); return w.HeightAt(v.x, v.z) - o.y; }
            public Vector3 Pose(float x, float z) => V(x, Sol(x, z), z);
            public float Route(float x, float z) { Vector3 v = V(x, 0f, z); return w.RoadDistAt(v.x, v.z); }
        }

        Site Reperer(Poi p, Transform g, int rang)
        {
            var s = new Site { p = p, g = g, h = new System.Random(seed * 7919 + rang * 104729 + 17) };
            float loin = p.radius * 1.3f + 12f;
            void Z(Vector3 v, float r) { if (new Vector2(v.x - p.position.x, v.z - p.position.z).magnitude < loin) s.libres.Add((new Vector2(v.x, v.z), r)); }
            foreach (Fixture f in Fixtures) { Z(f.pos, 1.7f); Z(f.pos + Quaternion.Euler(0f, f.yaw, 0f) * Vector3.forward * 1.3f, 1.5f); Z(f.pos - Quaternion.Euler(0f, f.yaw, 0f) * Vector3.forward * 1.3f, 1.3f); }
            foreach (Post q in SoldierPosts) if (q.pos.y - HeightAt(q.pos.x, q.pos.z) < 3f) Z(q.pos, 1.4f);
            foreach (var l in new[] { Crates, Barrels, Sulfur, Berries, Mushrooms, Amanitas, Nettles, Ores }) foreach (Transform t in l) if (t != null) Z(t.position, 1.2f);
            foreach (CardDoor d in CardDoors) if (d != null) Z(d.transform.position, 3f);
            foreach (Transform t in Openings) if (t != null) Z(t.position, 2.2f);
            foreach (Bati b in batis)
                for (int c = 0; c < 4; c++)
                {
                    if (b.murs[c] == null) continue;
                    Mur(b, c, out Vector2 dep, out Vector2 dir, out Vector2 dehors, out _);
                    foreach (Vector4 o in b.murs[c]) if (o.z < 0.5f) { Vector2 v = dep + dir * o.x + dehors * 1.5f; Z(new Vector3(v.x, 0f, v.y), 1.5f); v += dehors * 1.8f; Z(new Vector3(v.x, 0f, v.y), 1.2f); }
                }
            return s;
        }

        static bool Croise(Vector2 a, float la, float l1, float d1, Vector2 b, float lb, float l2, float d2)
        {
            Vector2 Ax(float y) { float r = y * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(r), -Mathf.Sin(r)); }
            Vector2 Az(float y) { float r = y * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), Mathf.Cos(r)); }
            Vector2 x1 = Ax(la), z1 = Az(la), x2 = Ax(lb), z2 = Az(lb), t = b - a;
            foreach (Vector2 e in new[] { x1, z1, x2, z2 })
                if (Mathf.Abs(Vector2.Dot(t, e)) > (Mathf.Abs(Vector2.Dot(x1, e)) * l1 + Mathf.Abs(Vector2.Dot(z1, e)) * d1 + Mathf.Abs(Vector2.Dot(x2, e)) * l2 + Mathf.Abs(Vector2.Dot(z2, e)) * d2) / 2f) return false;
            return true;
        }

        bool Convient(Site s, float x, float z, float l, float d, float haut, float lacet, float pente, float route, float bord, out Vector3 pos)
        {
            pos = default; Vector2 c = new Vector2(x, z); Quaternion q = Quaternion.Euler(0f, lacet, 0f);
            int nx = Mathf.Max(1, Mathf.CeilToInt(l / 2.4f)), nz = Mathf.Max(1, Mathf.CeilToInt(d / 2.4f)); float bas = float.MaxValue, top = float.MinValue;
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    Vector3 v = q * new Vector3((i / (float)nx - 0.5f) * l, 0f, (j / (float)nz - 0.5f) * d); float vx = x + v.x, vz = z + v.z;
                    if (RoadDistAt(vx, vz) < route || new Vector2(vx - s.p.position.x, vz - s.p.position.z).magnitude > bord) return false;
                    float y = HeightAt(vx, vz); bas = Mathf.Min(bas, y); top = Mathf.Max(top, y);
                    if (bas < 0.9f || top - bas > pente) return false;
                }
            foreach (var (o, r) in s.libres)
            {
                Vector3 v = Quaternion.Inverse(q) * new Vector3(o.x - x, 0f, o.y - z);
                float ex = Mathf.Max(0f, Mathf.Abs(v.x) - l / 2f), ez = Mathf.Max(0f, Mathf.Abs(v.z) - d / 2f); if (ex * ex + ez * ez < r * r) return false;
            }
            foreach (var o in s.pris) if (Croise(c, lacet, l + 1.1f, d + 1.1f, o.c, o.lacet, o.l, o.d)) return false;
            pos = new Vector3(x, bas + 0.01f, z);
            return Vide(pos, new Vector3(l + 0.3f, haut + top - bas, d + 0.3f), lacet);
        }

        /// Cherche la place la plus proche d'un point idéal (en mètres depuis le centre), l'avant tourné vers le centre si `lacet` vaut NaN. La place est réservée.
        bool Loger(Site s, float l, float d, float haut, float ix, float iz, out Cadre c, float lacet = float.NaN, float loin = 22f, float pente = 0.55f, float route = 4.7f, float bord = 1.06f)
        {
            Vector3 o = s.p.position;
            for (float r = 0f; r <= loin; r += 1.5f)
            {
                int n = r == 0f ? 1 : Mathf.Max(6, Mathf.RoundToInt(r * 2.4f));
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2f * Mathf.PI / n, x = o.x + ix + Mathf.Cos(a) * r, z = o.z + iz + Mathf.Sin(a) * r;
                    float face = float.IsNaN(lacet) ? Mathf.Round(Mathf.Atan2(o.x - x, o.z - z) * Mathf.Rad2Deg / 5f) * 5f : lacet;
                    for (int k = 0; k < (float.IsNaN(lacet) ? 3 : 2); k++)
                    {
                        float y = float.IsNaN(lacet) ? face + (k == 0 ? 0f : k == 1 ? 25f : -25f) : face + k * 90f;
                        if (!Convient(s, x, z, l, d, haut, y, pente, route, s.p.radius * bord, out Vector3 v)) continue;
                        s.pris.Add((new Vector2(x, z), y, l, d)); Emprise(v, Quaternion.Euler(0f, y, 0f), l, d); c = new Cadre(this, v, y);
                        return true;
                    }
                }
            }
            c = default; return false;
        }

        static MeshBuilder Dur() => new MeshBuilder(1);

        /// Pose un dessin avec une collision simplifiée : on ne bute pas dans les fils ni les petites pièces.
        GameObject Fini(string nom, MeshBuilder mb, MeshBuilder dur, Transform g, Vector3 p, Quaternion r)
        {
            GameObject o = Fin(nom, mb, g, p, r, false);
            if (o != null && dur != null && dur.V.Count > 0) o.AddComponent<MeshCollider>().sharedMesh = dur.Build(nom + " (choc)");
            return o;
        }

        /// Modèle posé dans un repère, au sol ou à la hauteur `y` ; la place a déjà été réservée.
        GameObject Ici(Site s, Cadre c, string id, float x, float z, float lacet, float y = float.NaN, bool choc = true)
        {
            if (!PropLibrary.Has(id)) return null;
            Vector3 v = Encombrement(id), w = float.IsNaN(y) ? c.Pose(x, z) : c.V(x, y, z);
            if (float.IsNaN(y)) w.y = Pied(w.x, w.z, v.x, v.y, c.lacet + lacet, out _);
            return PropLibrary.SpawnNative(id, w, c.lacet + lacet + Avant(id), s.g, choc, Hide);
        }

        /// Modèle mis à l'échelle, sans la boîte de collision d'origine (tentes : elle englobe les haubans).
        GameObject AEchelle(string id, Vector3 p, float lacet, float k, Transform g, bool choc = false)
        {
            if (!PropLibrary.Has(id)) return null;
            Vector3 v = PropLibrary.NativeDims(id); GameObject o = PropLibrary.Spawn(id, p, 0f, Mathf.Max(v.x, v.z) * k, g, choc, false, Hide);
            if (o != null) o.transform.rotation = Quaternion.Euler(0f, lacet, 0f) * PropLibrary.BaseRot(id);
            return o;
        }

        static void Eteindre(Transform t) { if (t.TryGetComponent(out MeshRenderer r)) r.enabled = false; }
        static void Effacer(Transform t) { Eteindre(t); if (t.TryGetComponent(out Collider c)) c.enabled = false; }
        static List<Transform> Nommes(Transform g, string nom) { var l = new List<Transform>(); foreach (Transform t in g) if (t.name == nom) l.Add(t); return l; }

        // ------------------------------------------------------------ briques de dessin
        /// Volume dont la coupe (x, y) est un polygone convexe, tiré de z0 à z1 ; `q` tourne le tout.
        static void Profil(MeshBuilder mb, int sub, Vector2[] s, float z0, float z1, Quaternion q, Vector3 o, float carreau = 2f)
        {
            Vector2 m = Vector2.zero; foreach (Vector2 v in s) m += v / s.Length; float u = 0f;
            Vector3 P(Vector2 v, float z) => o + q * new Vector3(v.x, v.y, z);
            for (int i = 0; i < s.Length; i++)
            {
                Vector2 a = s[i], b = s[(i + 1) % s.Length], e = b - a; Vector2 n = new Vector2(e.y, -e.x).normalized; if (Vector2.Dot(n, (a + b) / 2f - m) < 0f) n = -n; float w = e.magnitude;
                mb.Quad(sub, P(a, z0), P(b, z0), P(b, z1), P(a, z1), q * new Vector3(n.x, n.y, 0f), new Vector2(z0, u) / carreau, new Vector2(z0, u + w) / carreau, new Vector2(z1, u + w) / carreau, new Vector2(z1, u) / carreau); u += w;
                foreach (float z in new[] { z0, z1 }) mb.Quad(sub, P(m, z), P(a, z), P((a + b) / 2f, z), P(b, z), q * Vector3.forward * (z == z0 ? -1f : 1f), m / carreau, a / carreau, (a + b) / 2f / carreau, b / carreau);
            }
        }

        /// Toile tendue : surface lissée, toujours visible des deux côtés.
        static void Toile(MeshBuilder mb, int sub, System.Func<float, float, Vector3> f, int nu, int nv, float carreau = 2f)
        {
            Vector3 N(float u, float v) { const float e = 0.02f; Vector3 n = Vector3.Cross(f(u, Mathf.Min(1f, v + e)) - f(u, Mathf.Max(0f, v - e)), f(Mathf.Min(1f, u + e), v) - f(Mathf.Max(0f, u - e), v)); return n.sqrMagnitude < 1e-12f ? Vector3.up : n.normalized; }
            float lu = (f(1f, 0.5f) - f(0f, 0.5f)).magnitude, lv = (f(0.5f, 1f) - f(0.5f, 0f)).magnitude;
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float u0 = i / (float)nu, u1 = (i + 1f) / nu, v0 = j / (float)nv, v1 = (j + 1f) / nv; Vector3 a = f(u0, v0), b = f(u1, v0), c = f(u1, v1), d = f(u0, v1), na = N(u0, v0), nb = N(u1, v0), nc = N(u1, v1), nd = N(u0, v1);
                    Vector2 U(float u, float v) => new Vector2(u * lu, v * lv) / carreau;
                    Lisse(mb, sub, a, b, c, d, na, nb, nc, nd, U(u0, v0), U(u1, v0), U(u1, v1), U(u0, v1));
                    if (sub != TL) Lisse(mb, sub, a, b, c, d, -na, -nb, -nc, -nd, U(u0, v0), U(u1, v0), U(u1, v1), U(u0, v1));
                }
        }

        static void Roue(MeshBuilder mb, Vector3 c, float r, float large, bool selonX = true)
        {
            Vector3 e = (selonX ? Vector3.forward : Vector3.right) * large / 2f;
            Tube(mb, NO, c - e, c + e, r, r, 18, 1f, true); Tube(mb, RI, c - e * 1.06f, c + e * 1.06f, r * 0.55f, r * 0.55f, 12, 1f, true); Tube(mb, NO, c - e * 1.1f, c + e * 1.1f, r * 0.18f, r * 0.18f, 8, 1f, true);
        }

        /// Garde-corps en tube, avec plinthe et montants, de a à b.
        static void Lisses(MeshBuilder mb, MeshBuilder dur, int sub, Vector3 a, Vector3 b, float pas = 1.6f, float h = 1.05f)
        {
            float l = (b - a).magnitude; if (l < 0.05f) return; int n = Mathf.Max(1, Mathf.RoundToInt(l / pas));
            for (int i = 0; i <= n; i++) { Vector3 v = Vector3.Lerp(a, b, i / (float)n); Barre(mb, sub, v, v + Vector3.up * h, 0.055f); }
            foreach (float y in new[] { h, h * 0.55f }) Barre(mb, sub, a + Vector3.up * y, b + Vector3.up * y, 0.05f);
            Barre(mb, sub, a + Vector3.up * 0.07f, b + Vector3.up * 0.07f, 0.03f);
            if (dur != null) { Vector3 d = b - a; Bloc(dur, 0, (a + b) / 2f + Vector3.up * h / 2f, new Vector3(0.06f, h, l), Quaternion.LookRotation(d)); }
        }

        /// Mât à projecteurs sur plot de béton ; la lumière part vers `lacet`.
        void MatProjecteur(Vector3 sol, float lacet, float h, Transform g, int couleur = AC, float force = 2400f)
        {
            var mb = Dessin(); var d = Dur(); Quaternion r = Quaternion.Euler(0f, lacet, 0f);
            B(mb, BE, 0f, 0.05f, 0f, 0.7f, 0.7f, 0.7f); B(d, 0, 0f, 0.05f, 0f, 0.7f, 0.7f, 0.7f); B(d, 0, 0f, h / 2f, 0f, 0.2f, h, 0.2f);
            Tube(mb, couleur, Vector3.zero, Vector3.up * h, 0.1f, 0.065f, 10); B(mb, TG, 0.16f, 1.3f, 0f, 0.14f, 0.5f, 0.3f);
            Barre(mb, couleur, new Vector3(-0.75f, h, 0f), new Vector3(0.75f, h, 0f), 0.09f);
            foreach (float x in new[] { -0.55f, 0.55f }) { Quaternion q = Quaternion.Euler(32f, x * 24f, 0f); Bloc(mb, NO, new Vector3(x, h - 0.22f, 0.14f), new Vector3(0.52f, 0.36f, 0.22f), q); Bloc(mb, BL, new Vector3(x, h - 0.22f, 0.14f) + q * Vector3.forward * 0.115f, new Vector3(0.46f, 0.3f, 0.01f), q); }
            Fini("Mât d'éclairage", mb, d, g, sol, r); footprints.Add(new Rect(sol.x - 0.5f, sol.z - 0.5f, 1f, 1f));
            Eclairer(sol + r * new Vector3(0f, h - 0.6f, 0.7f), force, 20f, g, r * new Vector3(0f, 0.38f, -0.45f));
        }

        void Feu(Site s, Cadre c, float x, float z, bool lumiere)
        {
            Vector3 v = c.Pose(x, z); var mb = Dessin();
            PropLibrary.Spawn("stone_fire_pit", v - Vector3.up * 0.1f, c.lacet, 1.5f, s.g, true, false, Hide);
            for (int i = 0; i < 5; i++) { Quaternion q = Quaternion.Euler(0f, i * 72f + 11f, 0f); Tube(mb, i == 2 ? NO : BO, q * new Vector3(0f, 0.08f, 0.42f), q * new Vector3(0f, 0.42f, 0.02f), 0.05f, 0.04f, 7, 1f, true); }
            // trépied et marmite
            for (int i = 0; i < 3; i++) { Quaternion q = Quaternion.Euler(0f, i * 120f, 0f); Barre(mb, RI, q * new Vector3(0f, -0.05f, 0.85f), new Vector3(0f, 1.55f, 0f), 0.035f); }
            Fil(mb, NO, new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1f, 0f), 0.02f); Tube(mb, NO, new Vector3(0f, 0.7f, 0f), new Vector3(0f, 0.98f, 0f), 0.17f, 0.2f, 14, 1f, true);
            GameObject o = Fin("Feu de camp", mb, s.g, v, c.R, false);
            if (o != null) Gore.Fire(o.transform, new Vector3(0f, 0.12f, 0f));
            if (lumiere) Eclairer(v + Vector3.up * 0.9f, 300f, 11f, s.g);
        }

        /// Guirlande d'ampoules entre deux poteaux.
        static void Guirlande(MeshBuilder mb, Vector3 a, Vector3 b, float fleche)
        {
            Cable(mb, NO, a, b, fleche, 0.02f, 10); int n = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / 0.8f));
            for (int i = 1; i < n; i++) { float t = i / (float)n; Vector3 v = Vector3.Lerp(a, b, t) + Vector3.down * (fleche * 4f * t * (1f - t) + 0.07f); Bloc(mb, NO, v + Vector3.up * 0.045f, Vector3.one * 0.035f, Quaternion.identity); Bloc(mb, i % 3 == 0 ? BL : JA, v, new Vector3(0.05f, 0.07f, 0.05f), Quaternion.Euler(0f, 45f, 0f)); }
        }

        /// Corde à linge : deux poteaux et des vêtements qui pendent.
        static void Linge(MeshBuilder mb, Vector3 a, Vector3 b, System.Random h)
        {
            foreach (Vector3 v in new[] { a, b }) { Tube(mb, BO, v + Vector3.down * 0.4f, v + Vector3.up * 2f, 0.05f, 0.04f, 7); Poutre(mb, BO, v + new Vector3(0f, 1.95f, 0f) + Vector3.Cross((b - a).normalized, Vector3.up) * 0.35f, v + new Vector3(0f, 1.95f, 0f) - Vector3.Cross((b - a).normalized, Vector3.up) * 0.35f, 0.05f); }
            float L = (b - a).magnitude; Vector3 d = (b - a) / L, n = Vector3.Cross(d, Vector3.up); int[] m = { TL, BL, SA, TL, VE, BL, RO, TL };
            foreach (float s in new[] { -0.3f, 0.3f })
            {
                Vector3 p = a + Vector3.up * 1.95f + n * s, q = b + Vector3.up * 1.95f + n * s; Cable(mb, NO, p, q, 0.12f, 0.012f, 6);
                for (float t = 0.35f + 0.4f * Al(h); t < L - 0.9f;)
                {
                    float w = 0.45f + 0.55f * Al(h), hh = 0.5f + 0.65f * Al(h), f = 0.1f * Mathf.Sin(t * 5f + s); float t0 = t; int c = m[h.Next(m.Length)];
                    Vector3 Pt(float u, float v) { float k = (t0 + u * w) / L; return Vector3.Lerp(p, q, k) + Vector3.down * (0.48f * k * (1f - k) + v * hh) + n * (f * v * v + 0.03f * Mathf.Sin(u * 9f) * v); }
                    if (w > 0.85f || c == SA) Toile(mb, c, Pt, 3, 3, 1.5f);                                  // drap, couverture
                    else { Toile(mb, c, Pt, 2, 2, 1.5f); foreach (float e in new[] { -0.14f, 1f }) { float ee = e; Toile(mb, c, (u, v) => Pt(ee + u * 0.14f, v * 0.5f), 1, 1, 1.5f); } }      // chemise et ses manches
                    t += w + 0.2f + 0.5f * Al(h);
                }
            }
        }

        // ============================================================ CAMP DES NOMADES
        void Nomades2(Site s)
        {
            float R = s.p.radius; HabillerConteneurs(s);
            // les grands morceaux d'abord (car, marché, enclos), puis les foyers et les roulottes ; chacun prend la place libre la plus proche de son coin
            if (Loger(s, 13f, 8.4f, 4.4f, R * 0.5f, R * 0.12f, out Cadre bus, loin: 60f)) CarHabite(s, bus);
            if (Loger(s, 12.5f, 9f, 3.4f, R * 0.15f, -R * 0.34f, out Cadre m, loin: 60f)) Marche(s, m);
            if (Loger(s, 11f, 9f, 2.6f, -R * 0.55f, R * 0.5f, out Cadre e, loin: 60f)) Enclos(s, e);
            int feux = 0;
            foreach (float a in new[] { 50f, 170f, 290f })
            {
                float t = a * Mathf.Deg2Rad;
                if (Loger(s, 12f, 9.5f, 3.4f, Mathf.Sin(t) * R * 0.5f, Mathf.Cos(t) * R * 0.5f, out Cadre c, loin: 40f)) Bivouac(s, c, feux++);
            }
            for (int i = 0; i < 4; i++)
            {
                float t = (100f + 78f * i) * Mathf.Deg2Rad;
                if (Loger(s, 7.6f, 5.8f, 3.2f, Mathf.Sin(t) * R * 0.68f, Mathf.Cos(t) * R * 0.68f, out Cadre c)) Roulotte(s, c, new[] { RO, VE, JA, BL }[i], i % 2 == 0);
            }
            for (int i = 0; i < 3; i++)
                if (Loger(s, 5.2f, 3.4f, 2.4f, Mathf.Sin(i * 2.1f + 0.6f) * R * 0.75f, Mathf.Cos(i * 2.1f + 0.6f) * R * 0.75f, out Cadre c)) Reserve(s, c, i);
        }

        /// Les conteneurs du cercle : montants, coins, portes à crémone, et pour certains une fenêtre découpée, un auvent et un toit de fortune.
        void HabillerConteneurs(Site s)
        {
            int n = 0;
            foreach (Transform t in Nommes(s.g, "Conteneur"))
            {
                Vector3 v = t.position - s.p.position; bool dedans = Vector3.Dot(t.rotation * Vector3.forward, -v) > 0f; float lacet = t.eulerAngles.y + (dedans ? 0f : 180f), bas = -1.3f;
                var c = new Cadre(this, t.position, lacet); var mb = Dessin(); const float L = 6.2f, H = 2.6f, D = 2.5f;
                foreach (float x in new[] { -L / 2f, L / 2f })
                {
                    foreach (float z in new[] { -D / 2f, D / 2f }) { B(mb, RI, x, 0f, z, 0.17f, H + 0.05f, 0.17f); foreach (float y in new[] { -H / 2f, H / 2f }) B(mb, AC, x, y, z, 0.22f, 0.16f, 0.2f); }
                    foreach (float y in new[] { -H / 2f + 0.03f, H / 2f - 0.03f }) B(mb, RI, x, y, 0f, 0.13f, 0.15f, D);
                }
                foreach (float z in new[] { -D / 2f, D / 2f }) foreach (float y in new[] { -H / 2f + 0.03f, H / 2f - 0.03f }) B(mb, RI, 0f, y, z, L, 0.15f, 0.11f);
                foreach (float z in new[] { -0.85f, -0.32f, 0.32f, 0.85f }) { Tube(mb, AC, new Vector3(L / 2f + 0.05f, bas + 0.1f, z), new Vector3(L / 2f + 0.05f, -bas - 0.1f, z), 0.022f, 0.022f, 6); B(mb, AC, L / 2f + 0.06f, -0.15f, z + 0.1f, 0.03f, 0.05f, 0.3f); }
                B(mb, NO, L / 2f + 0.012f, 0f, 0f, 0.02f, H - 0.3f, 0.03f);
                if (n % 2 == 0)
                {
                    // habité : porte et fenêtre découpées, auvent de toile, tuyau de poêle, bâche et pneus sur le toit
                    B(mb, VI, -1.5f, 0.25f, D / 2f + 0.012f, 1.1f, 0.7f, 0.02f); foreach (float x in new[] { -2.08f, -1.5f, -0.92f }) B(mb, BO, x, 0.25f, D / 2f + 0.03f, 0.07f, 0.8f, 0.05f); foreach (float y in new[] { -0.13f, 0.63f }) B(mb, BO, -1.5f, y, D / 2f + 0.03f, 1.24f, 0.07f, 0.06f);
                    B(mb, BO, 0.8f, -0.25f, D / 2f + 0.03f, 0.95f, 2f, 0.06f); B(mb, AC, 1.15f, -0.3f, D / 2f + 0.08f, 0.04f, 0.14f, 0.05f);
                    float dy = c.Sol(-2.7f, D / 2f + 2.2f), dy2 = c.Sol(2.3f, D / 2f + 2.2f); bool route = c.Route(-2.7f, D / 2f + 2.2f) < 4.6f || c.Route(2.3f, D / 2f + 2.2f) < 4.6f;
                    if (!route)
                    {
                        foreach (var (x, y) in new[] { (-2.7f, dy), (2.3f, dy2) }) Tube(mb, BO, new Vector3(x, y - 0.4f, D / 2f + 2.2f), new Vector3(x, 0.72f, D / 2f + 2.2f), 0.05f, 0.045f, 7);
                        Toile(mb, TL, (u, w) => new Vector3(Mathf.Lerp(-2.8f, 2.4f, u), Mathf.Lerp(1.22f, 0.74f, w) - 0.16f * 4f * w * (1f - w) - 0.1f * 4f * u * (1f - u) * w, D / 2f + 2.3f * w), 8, 5);
                    }
                    Tube(mb, RI, new Vector3(2.2f, H / 2f, -0.5f), new Vector3(2.2f, H / 2f + 1.05f, -0.5f), 0.075f, 0.075f, 10); Tube(mb, RI, new Vector3(2.2f, H / 2f + 1.1f, -0.5f), new Vector3(2.2f, H / 2f + 1.25f, -0.5f), 0.16f, 0.02f, 10);
                    Toile(mb, TL, (u, w) => new Vector3(Mathf.Lerp(-2.9f, 0.9f, u), H / 2f + 0.05f + 0.13f * Mathf.Abs(Mathf.Sin(u * 7f + w * 3f)), Mathf.Lerp(-1.2f, 1.2f, w)), 8, 4);
                    for (int k = 0; k < 3; k++) { Vector3 q = new Vector3(-2.3f + k * 1.3f, H / 2f + 0.2f, 0.5f - 0.4f * k); Tube(mb, NO, q, q + Vector3.up * 0.17f, 0.31f, 0.31f, 14, 1f, true); }
                    if (!route && n % 4 == 0) { Ici(s, c, "plastic_monobloc_chair_01", -1.8f, D / 2f + 1f, 20f); Ici(s, c, "wooden_crate_01", -0.7f, D / 2f + 0.9f, 8f); }
                }
                Fin("Conteneur (détails)", mb, s.g, t.position, c.R, false); n++;
            }
        }

        /// Un foyer : grand vélum sur mâts, tapis, feu et sièges, deux petites tentes, linge, bois et eau.
        void Bivouac(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); float G(float x, float z) => c.Sol(x, z);
            // vélum : faîtage sur deux mâts, bords bas sur piquets, toile qui fléchit
            const float vx = -2.6f, vz = -1.9f, L = 6.4f, P = 4.6f; float y0 = G(vx, vz);
            Vector3 V(float u, float v)
            {
                float a = Mathf.Abs(v - 0.5f) * 2f, faite = 2.75f - 0.28f * Mathf.Sin(u * Mathf.PI), bord = 1.55f + 0.2f * Mathf.Cos(u * Mathf.PI * 4f);
                return new Vector3(vx + (u - 0.5f) * L * (1f - 0.05f * a), y0 + Mathf.Lerp(faite, bord, Mathf.Pow(a, 0.8f)), vz + (v - 0.5f) * P);
            }
            Toile(mb, TL, V, 14, 12);
            foreach (float u in new[] { 0.04f, 0.96f }) { Vector3 t = V(u, 0.5f); Tube(mb, BO, new Vector3(t.x, G(t.x, t.z) - 0.3f, t.z), t + Vector3.up * 0.22f, 0.065f, 0.055f, 8); Bloc(d, 0, new Vector3(t.x, y0 + 1.2f, t.z), new Vector3(0.14f, 2.8f, 0.14f), Quaternion.identity); }
            for (int i = 0; i < 3; i++)
                foreach (float v in new[] { 0f, 1f })
                {
                    Vector3 t = V(0.02f + 0.48f * i, v), k = new Vector3(t.x + (i - 1) * 0.5f, 0f, t.z + (v - 0.5f) * 1.5f); k.y = G(k.x, k.z);
                    Tube(mb, BO, new Vector3(t.x, G(t.x, t.z) - 0.3f, t.z), t + Vector3.up * 0.06f, 0.04f, 0.035f, 6); Fil(mb, BL, t, k, 0.016f); Tube(mb, BO, k + Vector3.down * 0.2f, k + Vector3.up * 0.16f, 0.025f, 0.025f, 5);
                }
            // tapis et paillasses sous le vélum
            foreach (var (x, z, l, p, m, r) in new[] { (vx - 0.9f, vz, 2.6f, 1.9f, TL, 6f), (vx + 1.7f, vz - 0.3f, 1.9f, 2.6f, SA, -9f) }) Bloc(mb, m, new Vector3(x, G(x, z) + 0.02f, z), new Vector3(l, 0.05f, p), Quaternion.Euler(0f, r, 0f));
            for (int i = 0; i < 2; i++) { float x = vx - 1.6f + i * 1.15f, z = vz - 1f; Bloc(mb, i == 0 ? PA : TL, new Vector3(x, G(x, z) + 0.13f, z), new Vector3(0.8f, 0.18f, 1.8f), Quaternion.Euler(0f, 4f - 9f * i, 0f)); Bloc(mb, BL, new Vector3(x, G(x, z) + 0.26f, z - 0.68f), new Vector3(0.5f, 0.1f, 0.3f), Quaternion.Euler(0f, 8f, 0f)); }
            // linge derrière, tas de bois fendu
            Vector3 la = new Vector3(1.9f, G(1.9f, -3.9f), -3.9f), lb = new Vector3(5.6f, G(5.6f, -3.5f), -3.5f); Linge(mb, la, lb, s.h);
            for (int i = 0; i < 16; i++) { int e = i < 7 ? 0 : i < 12 ? 1 : 2, k = i - (e == 0 ? 0 : e == 1 ? 7 : 12); float x = 4.6f + (k + e * 0.5f) * 0.17f, y = G(5.2f, 3.9f) + 0.09f + e * 0.15f; Tube(mb, BO, new Vector3(x, y, 3.55f + 0.05f * Al(s.h)), new Vector3(x, y, 4.2f + 0.05f * Al(s.h)), 0.085f, 0.08f, 7, 1f, true); }
            B(d, 0, 5.1f, G(5.2f, 3.9f) + 0.2f, 3.9f, 1.3f, 0.5f, 0.75f);
            Fini("Bivouac", mb, d, s.g, c.o, c.R);
            // feu et cercle de sièges, tentes basses, petites affaires
            Feu(s, c, 1.7f, 1.7f, true);
            foreach (var (id, x, z, r) in new[] { ("painted_wooden_bench", 1.7f, 3.9f, 180f), ("plastic_monobloc_chair_01", 3.6f, 2.2f, 255f), ("wooden_crate_01", 0f, 2.9f, 30f), ("old_tyre", 3.1f, 0.2f, 0f), ("bh_collecteur_eau", -5.2f, 1.4f, 0f), ("Barrel_01", -5.2f, 2.9f, 40f), ("wooden_bucket_01", -4.3f, 2.4f, 0f), ("vintage_oil_lamp", vx + 0.6f, vz + 0.6f, 0f) }) Ici(s, c, id, x, z, r + 10f * (Al(s.h) - 0.5f));
            foreach (var (x, z, r) in new[] { (-2.6f, 3.1f, 170f), (4.2f, -1.4f, 262f) })
            {
                if (n == 1 && x > 0f) { Ici(s, c, "vintage_day_bed", x, z, r); continue; }
                Vector3 v = c.Pose(x, z); AEchelle("sf_tente_bache", v, c.lacet + r, n == 2 ? 1.35f : 1.5f, s.g, true);
            }
        }

        /// Roulotte de tôle : coque arrondie, bandeau peint, hublots, porte ouverte sur un marchepied, auvent et bouteille de gaz.
        void Roulotte(Site s, Cadre c, int couleur, bool feu)
        {
            var mb = Dessin(); var d = Dur(); float dy = c.Sol(0f, -1f);
            var S = new[] { new Vector2(-2.35f, 0.5f), new Vector2(2.2f, 0.5f), new Vector2(2.5f, 0.95f), new Vector2(2.5f, 1.55f), new Vector2(2.1f, 2.4f), new Vector2(1.55f, 2.62f), new Vector2(-1.75f, 2.62f), new Vector2(-2.3f, 2.4f), new Vector2(-2.55f, 1.6f), new Vector2(-2.55f, 0.85f) };
            Vector3 o = new Vector3(0f, dy, -1.2f); const float W = 1.02f; int fond = couleur == BL ? TG : BL;
            Profil(mb, fond, S, -W, W, Quaternion.identity, o); Bloc(d, 0, o + new Vector3(0f, 1.5f, 0f), new Vector3(5f, 2.2f, 2f), Quaternion.identity);
            foreach (float z in new[] { -W, W }) { float f = Mathf.Sign(z); B(mb, couleur, 0f, o.y + 1.05f, o.z + z + f * 0.012f, 4.96f, 0.36f, 0.025f); B(mb, AC, 0f, o.y + 1.25f, o.z + z + f * 0.02f, 4.96f, 0.04f, 0.03f); B(mb, RI, 0f, o.y + 0.56f, o.z + z + f * 0.01f, 4.5f, 0.14f, 0.03f); }
            foreach (var (x, z, l) in new[] { (-1.45f, W, 1.25f), (1.55f, W, 0.8f), (-1.2f, -W, 1.3f), (1f, -W, 1.1f) })
            {
                float f = Mathf.Sign(z); B(mb, AC, x, o.y + 1.82f, o.z + z + f * 0.012f, l + 0.12f, 0.72f, 0.03f); B(mb, VI, x, o.y + 1.82f, o.z + z + f * 0.03f, l, 0.6f, 0.02f);
                if (f > 0f) Bloc(mb, BO, new Vector3(x + 0.1f, o.y + 1.86f, o.z + z + 0.05f), new Vector3(l * 0.95f, 0.16f, 0.025f), Quaternion.Euler(0f, 0f, 9f));
            }
            foreach (float e in new[] { -1f, 1f }) Bloc(mb, VI, o + new Vector3(e * 2.4f, 1.85f, 0f), new Vector3(0.03f, 0.55f, 1.5f), Quaternion.Euler(0f, 0f, e * (e > 0f ? 25f : 17f)));
            // porte entrebâillée, seuil noir, marchepied
            B(mb, NO, 0.35f, o.y + 1.42f, o.z + W + 0.014f, 0.68f, 1.72f, 0.03f); Bloc(mb, couleur, new Vector3(0.02f - 0.2f, o.y + 1.42f, o.z + W + 0.3f), new Vector3(0.66f, 1.7f, 0.04f), Quaternion.Euler(0f, 58f, 0f)); B(mb, BO, 0.35f, o.y + 0.3f, o.z + W + 0.28f, 0.8f, 0.08f, 0.35f); foreach (float x in new[] { 0f, 0.7f }) B(mb, BO, x, o.y + 0.1f, o.z + W + 0.28f, 0.06f, 0.4f, 0.3f);
            foreach (float z in new[] { -0.86f, 0.86f }) { Roue(mb, o + new Vector3(-0.35f, 0.33f, z), 0.33f, 0.2f); Tube(mb, NO, o + new Vector3(-0.35f, 0.5f, z * 1.2f), o + new Vector3(-0.35f, 0.5f, z * 1.21f), 0.46f, 0.46f, 16, 1f, true); }
            Barre(mb, RI, o + new Vector3(-1.9f, 0.47f, -0.5f), o + new Vector3(-1.9f, 0.47f, 0.5f), 0.08f); foreach (float z in new[] { -0.6f, 0.6f }) Barre(mb, RI, o + new Vector3(2.2f, 0.47f, z), o + new Vector3(3.5f, 0.45f, 0f), 0.08f); Tube(mb, RI, o + new Vector3(3.35f, -0.2f, 0f), o + new Vector3(3.35f, 0.7f, 0f), 0.04f, 0.04f, 8);
            foreach (float z in new[] { -0.17f, 0.17f }) { Tube(mb, z < 0f ? RI : BL, o + new Vector3(2.85f, 0.5f, z), o + new Vector3(2.85f, 1f, z), 0.14f, 0.14f, 12); Tube(mb, AC, o + new Vector3(2.85f, 1f, z), o + new Vector3(2.85f, 1.12f, z), 0.13f, 0.05f, 12, 1f, true); }
            foreach (float x in new[] { -2f, 1.9f }) foreach (float z in new[] { -0.8f, 0.8f }) B(mb, BE, x, o.y + 0.2f, o.z + z, 0.32f, 0.6f, 0.2f);
            Tube(mb, RI, o + new Vector3(-1.7f, 2.55f, -0.5f), o + new Vector3(-1.7f, 3.25f, -0.5f), 0.06f, 0.06f, 9); Tube(mb, RI, o + new Vector3(-1.7f, 3.28f, -0.5f), o + new Vector3(-1.7f, 3.4f, -0.5f), 0.13f, 0.02f, 9); B(mb, BL, 0.6f, o.y + 2.68f, o.z, 0.55f, 0.14f, 0.55f); B(mb, VI, -0.5f, o.y + 2.75f, o.z - 0.1f, 1f, 0.04f, 1.1f);
            // auvent de toile, tapis de paille
            float zf = 2.35f; foreach (float x in new[] { -2.3f, 0.1f, 2.4f }) { Tube(mb, BO, new Vector3(x, c.Sol(x, zf) - 0.35f, zf), new Vector3(x, dy + 1.95f, zf), 0.045f, 0.04f, 7); Bloc(d, 0, new Vector3(x, dy + 0.9f, zf), new Vector3(0.1f, 2f, 0.1f), Quaternion.identity); }
            Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(-2.4f, 2.5f, u), dy + Mathf.Lerp(2.5f, 1.96f, v) - 0.13f * 4f * v * (1f - v) - 0.08f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * v, Mathf.Lerp(-0.2f, zf + 0.1f, v)), 10, 6);
            Bloc(mb, PA, new Vector3(-0.9f, c.Sol(-0.9f, 1.1f) + 0.02f, 1.1f), new Vector3(2.2f, 0.04f, 1.5f), Quaternion.Euler(0f, -5f, 0f));
            Fini("Roulotte", mb, d, s.g, c.o, c.R);
            foreach (var (id, x, z, r) in new[] { (feu ? "ArmChair_01" : "plastic_monobloc_chair_01", -1.6f, 0.9f, 15f), ("wooden_crate_02", -0.4f, 1.3f, 24f), ("plastic_crate_01", 1.7f, 0.5f, 4f), ("metal_jerrycan", 2.1f, 1.2f, 60f), (feu ? "Barrel_02" : "propane_tank", -3.3f, -0.6f, 0f) }) Ici(s, c, id, x, z, r);
        }

        /// Vieux car transformé en logis : vitres aveuglées de planches, terrasse sur le toit, échelle, grand auvent.
        void CarHabite(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); const float L = 9.6f; float dy = Mathf.Min(c.Sol(-4f, -2f), c.Sol(4f, -2f)); Vector3 o = new Vector3(0f, dy, -2.3f); Quaternion q = Quaternion.Euler(0f, 90f, 0f);
            // coupe : z du car -> x du profil ; bas de caisse blanc sale, bandeau vitré, pavillon rouillé
            Profil(mb, JA, new[] { new Vector2(-1.22f, 0.48f), new Vector2(1.22f, 0.48f), new Vector2(1.26f, 1f), new Vector2(1.26f, 1.52f), new Vector2(-1.26f, 1.52f), new Vector2(-1.26f, 1f) }, -L / 2f, L / 2f, q, o);
            Profil(mb, VI, new[] { new Vector2(-1.22f, 1.5f), new Vector2(1.22f, 1.5f), new Vector2(1.18f, 2.36f), new Vector2(-1.18f, 2.36f) }, -L / 2f + 0.06f, L / 2f - 0.06f, q, o);
            Profil(mb, RI, new[] { new Vector2(-1.24f, 2.32f), new Vector2(1.24f, 2.32f), new Vector2(1.12f, 2.72f), new Vector2(0.6f, 2.88f), new Vector2(-0.6f, 2.88f), new Vector2(-1.12f, 2.72f) }, -L / 2f, L / 2f, q, o);
            Bloc(d, 0, o + new Vector3(0f, 1.7f, 0f), new Vector3(L, 2.42f, 2.5f), Quaternion.identity);
            foreach (float f in new[] { -1f, 1f })
            {
                B(mb, RI, 0f, o.y + 0.56f, o.z + f * 1.25f, L, 0.16f, 0.06f); B(mb, AC, 0f, o.y + 1.3f, o.z + f * 1.27f, L, 0.05f, 0.04f);
                for (int i = 0; i <= 8; i++) { float x = -L / 2f + 0.1f + i * (L - 0.2f) / 8f; Barre(mb, JA, new Vector3(x, o.y + 1.5f, o.z + f * 1.245f), new Vector3(x, o.y + 2.36f, o.z + f * 1.2f), 0.09f); }
                for (int i = 0; i < 8; i++) if ((i * 5 + (f > 0f ? 1 : 0)) % 3 == 0) for (int k = 0; k < 3; k++) Bloc(mb, BO, new Vector3(-L / 2f + 0.7f + i * (L - 0.2f) / 8f, o.y + 1.63f + 0.25f * k, o.z + f * 1.27f), new Vector3(1.14f, 0.2f, 0.03f), Quaternion.Euler(0f, 0f, (i + k * 3) % 5 - 2f));
                foreach (float x in new[] { -2.9f, 2.7f }) { Tube(mb, NO, new Vector3(x, o.y + 0.5f, o.z + f * 1.255f), new Vector3(x, o.y + 0.5f, o.z + f * 1.275f), 0.56f, 0.56f, 18, 1f, true); Roue(mb, new Vector3(x, o.y + (x < 0f ? 0.36f : 0.44f), o.z + f * 1.12f), 0.44f, 0.3f); }
                foreach (float z in new[] { -0.85f, 0.85f }) Tube(mb, f > 0f ? BL : RO, o + new Vector3(f * L / 2f, 0.95f, z), o + new Vector3(f * (L / 2f + 0.05f), 0.95f, z), 0.13f, 0.12f, 12, 1f, true);
                B(mb, AC, f * (L / 2f + 0.07f), o.y + 0.6f, o.z, 0.12f, 0.22f, 2.4f);
            }
            // porte repliée côté auvent, marches de parpaing
            B(mb, NO, 3.7f, o.y + 1.35f, o.z + 1.275f, 0.85f, 1.8f, 0.03f); foreach (float x in new[] { 3.22f, 4.18f }) Bloc(mb, JA, new Vector3(x, o.y + 1.35f, o.z + 1.45f), new Vector3(0.04f, 1.8f, 0.4f), Quaternion.identity); B(mb, BE, 3.7f, o.y + 0.12f, o.z + 1.6f, 0.9f, 0.4f, 0.4f); B(d, 0, 3.7f, o.y + 0.12f, o.z + 1.6f, 0.9f, 0.4f, 0.4f);
            // terrasse de planches et garde-corps de bois, échelle inclinée praticable derrière
            for (int k = 0; k < 18; k++) BP(mb, BO, -4.1f + k * 0.29f, o.y + 2.98f, o.z, 0.27f, 0.05f, 2.4f); foreach (float z in new[] { -0.9f, 0.9f }) BP(mb, BO, -1.6f, o.y + 2.91f, o.z + z, 5.2f, 0.1f, 0.1f); B(d, 0, -1.6f, o.y + 2.95f, o.z, 5.2f, 0.12f, 2.4f);
            foreach (float z in new[] { -1.15f, 1.15f }) { for (int k = 0; k <= 4; k++) BP(mb, BO, -4.1f + k * 1.25f, o.y + 3.45f, o.z + z, 0.07f, 0.95f, 0.07f); foreach (float y in new[] { 3.45f, 3.88f }) BP(mb, BO, -1.6f, o.y + y, o.z + z, 5.1f, 0.09f, 0.04f); }
            foreach (float z in new[] { -0.25f, 0.25f }) Poutre(mb, BO, new Vector3(-6.2f, o.y - 0.1f, o.z + z), new Vector3(-4.2f, o.y + 3.3f, o.z + z), 0.07f); for (int k = 1; k < 11; k++) Poutre(mb, BO, new Vector3(-6.2f + 0.185f * k, o.y - 0.1f + 0.314f * k, o.z - 0.27f), new Vector3(-6.2f + 0.185f * k, o.y - 0.1f + 0.314f * k, o.z + 0.27f), 0.045f);
            for (int k = 0; k < 11; k++) B(d, 0, -6.2f + 0.19f * (k + 0.5f), o.y - 0.1f + 0.28f * (k + 1) - 0.15f, o.z, 0.2f, 0.3f, 0.7f);
            Tube(mb, RI, o + new Vector3(2f, 2.8f, 0.4f), o + new Vector3(2f, 3.75f, 0.4f), 0.075f, 0.075f, 10); Tube(mb, RI, o + new Vector3(2f, 3.8f, 0.4f), o + new Vector3(2f, 3.95f, 0.4f), 0.17f, 0.02f, 10);
            // auvent et ses poteaux, guirlande
            const float zf = 2.7f; float[] px = { -4.4f, -1.4f, 2.4f }; foreach (float x in px) { Tube(mb, BO, new Vector3(x, c.Sol(x, zf) - 0.4f, zf), new Vector3(x, dy + 2.15f, zf), 0.06f, 0.05f, 8); Bloc(d, 0, new Vector3(x, dy + 1f, zf), new Vector3(0.12f, 2.2f, 0.12f), Quaternion.identity); }
            Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(-4.5f, 2.5f, u), dy + Mathf.Lerp(2.62f, 2.16f, v) - 0.2f * 4f * v * (1f - v) - 0.12f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * v, Mathf.Lerp(o.z + 1.2f, zf + 0.1f, v)), 14, 8);
            Guirlande(mb, new Vector3(-4.4f, dy + 2.1f, zf), new Vector3(2.4f, dy + 2.1f, zf), 0.22f); Bloc(mb, PA, new Vector3(-1.2f, c.Sol(-1.2f, 0.8f) + 0.02f, 0.8f), new Vector3(4.2f, 0.04f, 2.4f), Quaternion.Euler(0f, 3f, 0f));
            Fini("Car aménagé", mb, d, s.g, c.o, c.R);
            foreach (var (id, x, z, r) in new[] { ("wooden_picnic_table", -2.6f, 1f, 90f), ("sofa_02", 0.9f, -0.2f, 0f), ("barrel_stove", 1.2f, 1.7f, 0f), ("wooden_barrels_01__a", 5.2f, 0.4f, 0f), ("old_tyre", 5.4f, -1.6f, 0f), ("portable_generator", 5.5f, 2.1f, 80f), ("wooden_crate_02", 4.4f, 1.9f, 12f) }) Ici(s, c, id, x, z, r);
            Eclairer(c.V(-1f, dy + 2f, 1.4f), 500f, 11f, s.g);
        }

        /// Enclos à bêtes : perches sur poteaux, barrière entrouverte, abri de tôle, auge, foin.
        void Enclos(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); const float X = 5.2f, Z = 4.2f; float G(float x, float z) => c.Sol(x, z);
            Vector3[] k = { new Vector3(1.3f, 0f, Z), new Vector3(X, 0f, Z), new Vector3(X, 0f, -Z), new Vector3(-X, 0f, -Z), new Vector3(-X, 0f, Z), new Vector3(-1.1f, 0f, Z) };
            for (int e = 0; e + 1 < k.Length; e++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((k[e + 1] - k[e]).magnitude / 2.1f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = Vector3.Lerp(k[e], k[e + 1], i / (float)n), b = Vector3.Lerp(k[e], k[e + 1], (i + 1f) / n); a.y = G(a.x, a.z); b.y = G(b.x, b.z);
                    foreach (Vector3 v in i == n - 1 ? new[] { a, b } : new[] { a }) Tube(mb, BO, v + Vector3.down * 0.45f, v + Vector3.up * (1.35f + 0.08f * Mathf.Sin(v.x * 9f + v.z * 5f)), 0.085f, 0.07f, 7, 1f, true);
                    for (int j = 0; j < 3; j++) { float j0 = 0.06f * Mathf.Sin(e * 3f + i * 5f + j * 2f); Vector3 u = (b - a).normalized * 0.16f; Tube(mb, BO, a - u + Vector3.up * (0.38f + 0.4f * j + j0), b + u + Vector3.up * (0.38f + 0.4f * j - j0), 0.05f, 0.042f, 6); }
                    Bloc(d, 0, (a + b) / 2f + Vector3.up * 0.6f, new Vector3(0.12f, 1.3f, (b - a).magnitude), Quaternion.LookRotation(b - a));
                }
            }
            // barrière ouverte vers l'extérieur
            Quaternion q = Quaternion.Euler(0f, -62f, 0f); Vector3 g0 = new Vector3(-1.1f, G(-1.1f, Z), Z);
            for (int j = 0; j < 4; j++) Poutre(mb, BO, g0 + Vector3.up * (0.3f + 0.27f * j), g0 + q * Vector3.right * 2.2f + Vector3.up * (0.3f + 0.27f * j), 0.06f); Poutre(mb, BO, g0 + Vector3.up * 0.3f, g0 + q * Vector3.right * 2.2f + Vector3.up * 1.1f, 0.06f); Poutre(mb, BO, g0 + q * Vector3.right * 2.15f + Vector3.up * 0.2f, g0 + q * Vector3.right * 2.15f + Vector3.up * 1.2f, 0.08f);
            // abri adossé au fond
            foreach (float x in new[] { -4.8f, -1.6f }) foreach (float z in new[] { -3.8f, -1.5f }) { BP(mb, BO, x, G(x, z) + (z < -2f ? 0.75f : 0.95f), z, 0.12f, z < -2f ? 2.1f : 2.5f, 0.12f); }
            Bloc(mb, TG, new Vector3(-3.2f, G(-3.2f, -2.6f) + 2.05f, -2.6f), new Vector3(3.9f, 0.04f, 3.1f), Quaternion.Euler(-9.5f, 0f, 0f)); for (int i = 0; i < 6; i++) BP(mb, BO, -3.2f, G(-3.2f, -3.86f) + 0.2f + i * 0.27f, -3.88f, 3.4f, 0.25f, 0.03f);
            Bloc(mb, PA, new Vector3(-3.2f, G(-3.2f, -2.6f) + 0.03f, -2.6f), new Vector3(3.1f, 0.12f, 2.3f), Quaternion.Euler(0f, 3f, 0f));
            // auge, balles de foin, sol piétiné
            foreach (float z in new[] { -0.32f, 0.32f }) Bloc(mb, TG, new Vector3(3.3f, G(3.3f, -2.6f) + 0.3f, -2.6f + z), new Vector3(2f, 0.55f, 0.04f), Quaternion.Euler(z > 0f ? 10f : -10f, 0f, 0f)); foreach (float x in new[] { 2.3f, 4.3f }) B(mb, TG, x, G(3.3f, -2.6f) + 0.3f, -2.6f, 0.04f, 0.55f, 0.66f); B(mb, VI, 3.3f, G(3.3f, -2.6f) + 0.42f, -2.6f, 1.95f, 0.02f, 0.66f); B(d, 0, 3.3f, G(3.3f, -2.6f) + 0.28f, -2.6f, 2.05f, 0.56f, 0.72f);
            foreach (var (x, y, z, r) in new[] { (4.1f, 0f, 2.6f, 8f), (4f, 0f, 1.4f, -6f), (4.05f, 0.5f, 2f, 84f) }) { Bloc(mb, PA, new Vector3(x, G(4f, 2f) + 0.25f + y, z), new Vector3(0.95f, 0.5f, 0.55f), Quaternion.Euler(0f, r, 0f), 1f); Bloc(d, 0, new Vector3(x, G(4f, 2f) + 0.25f + y, z), new Vector3(0.95f, 0.5f, 0.55f), Quaternion.Euler(0f, r, 0f)); }
            for (int i = 0; i < 9; i++) { float x = -3.6f + Al(s.h) * 7f, z = -1f + Al(s.h) * 4.4f; Tube(mb, TE, new Vector3(x, G(x, z) - 0.1f, z), new Vector3(x, G(x, z) + 0.025f, z), 0.9f + 0.6f * Al(s.h), 0.3f, 11, 2f, true); }
            Fini("Enclos", mb, d, s.g, c.o, c.R); Ici(s, c, "wooden_bucket_01", 1.9f, -2.2f, 0f); Ici(s, c, "wooden_barrels_01__a", -4.4f, -0.6f, 0f);
        }

        /// Coin marché : deux rangées d'étals de part et d'autre d'une allée couverte de vélums, guirlandes, marchandises au sol.
        void Marche(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); int n = 0;
            for (int i = 0; i < 3; i++) foreach (float z in new[] { -3f, 3f }) { if (i == 1 && z < 0f) continue; Etal(c.Pose(-4.1f + 4.1f * i, z), c.lacet + (z > 0f ? 180f : 0f), new[] { RO, VE, JA, RO, VE }[n++], s.g); }
            foreach (float x in new[] { -5.9f, 0f, 5.9f }) foreach (float z in new[] { -1.7f, 1.7f }) { Vector3 v = new Vector3(x, c.Sol(x, z), z); Tube(mb, BO, v + Vector3.down * 0.4f, v + Vector3.up * 3f, 0.06f, 0.05f, 8); Bloc(d, 0, v + Vector3.up * 1.4f, new Vector3(0.13f, 3f, 0.13f), Quaternion.identity); }
            foreach (float s0 in new[] { -1f, 1f }) { float a = s0 < 0f ? -5.9f : 0.15f, b = s0 < 0f ? -0.15f : 5.9f, e = s0; Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(a, b, u), 2.95f - 0.5f * Mathf.Sin(u * Mathf.PI) * (0.55f + 0.45f * Mathf.Sin(v * Mathf.PI)) + 0.06f * e, Mathf.Lerp(-1.7f, 1.7f, v)), 10, 6); }
            foreach (float z in new[] { -1.7f, 1.7f }) { Guirlande(mb, new Vector3(-5.9f, 2.85f, z), new Vector3(0f, 2.85f, z), 0.28f); Guirlande(mb, new Vector3(0f, 2.85f, z), new Vector3(5.9f, 2.85f, z), 0.28f); }
            foreach (var (x, z, l, p, m) in new[] { (-1.6f, -3.1f, 2f, 1.4f, TL), (0.8f, -3.2f, 1.8f, 1.5f, SA) }) Bloc(mb, m, new Vector3(x, c.Sol(x, z) + 0.02f, z), new Vector3(l, 0.04f, p), Quaternion.Euler(0f, x * 4f, 0f));
            // dévidoirs de câble servant de tables
            foreach (float x in new[] { -5.3f, 5.3f }) { float y = c.Sol(x, 0f); Tube(mb, BO, new Vector3(x, y, 0f), new Vector3(x, y + 0.08f, 0f), 0.55f, 0.55f, 18, 2f, true); Tube(mb, BO, new Vector3(x, y, 0f), new Vector3(x, y + 0.7f, 0f), 0.25f, 0.25f, 12); Tube(mb, BO, new Vector3(x, y + 0.66f, 0f), new Vector3(x, y + 0.74f, 0f), 0.55f, 0.55f, 18, 2f, true); B(d, 0, x, y + 0.37f, 0f, 0.8f, 0.74f, 0.8f); }
            Fini("Marché", mb, d, s.g, c.o, c.R);
            foreach (var (id, x, z, r) in new[] { ("metal_jerrycan", -2.1f, -3.1f, 20f), ("bench_vice_01", -1.4f, -3f, 40f), ("old_tyre", 0.6f, -3.2f, 0f), ("tool_cart", 2f, -3.3f, 0f), ("plastic_crate_02", -1.9f, 4.1f, 9f), ("wooden_crate_01", 2.1f, 4f, 21f), ("wicker_basket_01", 1.3f, -3f, 0f) }) Ici(s, c, id, x, z, r);
            Eclairer(c.V(0f, 2.5f, 0f), 700f, 13f, s.g);
        }

        /// Petit dépôt d'eau, de bidons et de ferraille récupérée, sous une bâche.
        void Reserve(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f);
            foreach (var (x, z, h) in new[] { (-2.2f, -1.3f, 1.9f), (2.2f, -1.3f, 1.8f), (-2.2f, 1.3f, 2.3f), (2.2f, 1.3f, 2.2f) }) { Tube(mb, BO, new Vector3(x, c.Sol(x, z) - 0.4f, z), new Vector3(x, y + h, z), 0.055f, 0.045f, 7); Bloc(d, 0, new Vector3(x, y + 1f, z), new Vector3(0.11f, 2f, 0.11f), Quaternion.identity); }
            Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(-2.35f, 2.35f, u), y + Mathf.Lerp(1.87f, 2.27f, v) - 0.05f * u - 0.28f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(-1.45f, 1.45f, v)), 10, 7);
            for (int i = 0; i < 5; i++) Bloc(mb, new[] { TG, RI, TO, TG, RI }[i], new Vector3(1.2f + 0.09f * i, y + 0.75f, -1.05f + 0.05f * i), new Vector3(1.3f, 1.5f, 0.03f), Quaternion.Euler(-9f, 4f * i, 0f));
            Fini("Réserve", mb, d, s.g, c.o, c.R);
            string[] a = n == 0 ? new[] { "Barrel_02", "Barrel_01", "plastic_bottle_gallon" } : n == 1 ? new[] { "wooden_barrels_01__a", "bh_collecteur_eau", "wooden_bucket_01" } : new[] { "industrial_pastic_container", "Barrel_01", "metal_jerrycan" };
            Ici(s, c, a[0], -1.4f, -0.5f, 0f); Ici(s, c, a[1], -0.4f, -0.4f, 30f); Ici(s, c, a[2], -1f, 0.7f, 70f); Ici(s, c, "wooden_crate_02", 1.1f, 0.5f, 12f);
        }

        // ============================================================ CLÔTURE, SOUCOUPES
        /// Grillage scanné posé panneau par panneau, seulement là où la place est libre ; barbelé en rouleau au sommet. `trous` : passages à laisser.
        int Grille(Site s, List<Vector3> pts, List<(Vector2 c, float r)> trous, bool barbele)
        {
            if (!PropLibrary.Has("modular_chainlink_fence__pan")) return 0;
            var ok = new List<(Vector3 a, Vector3 b, float lacet)>(); const float pas = 1.93f;
            for (int e = 0; e + 1 < pts.Count; e++)
            {
                Vector3 a = pts[e], b = pts[e + 1]; a.y = b.y = 0f; int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / pas)); Vector3 d = (b - a).normalized * pas; float lacet = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = a + d * i, q = p + d, m = (p + q) / 2f; p.y = HeightAt(p.x, p.z); q.y = HeightAt(q.x, q.z); m.y = Mathf.Min(p.y, q.y); var m2 = new Vector2(m.x, m.z);
                    if (m.y < 0.9f || Mathf.Abs(p.y - q.y) > 0.8f || RoadDistAt(p.x, p.z) < 4.8f || RoadDistAt(q.x, q.z) < 4.8f || RoadDistAt(m.x, m.z) < 4.8f) continue;
                    bool libre = true;
                    foreach (var (c, r) in trous) if ((c - m2).magnitude < r) libre = false;
                    foreach (var (c, r) in s.libres) if ((c - m2).magnitude < r * 0.7f + 0.9f) libre = false;
                    foreach (var o in s.pris) if (Croise(m2, lacet, 2f, 0.5f, o.c, o.lacet, o.l, o.d)) libre = false;
                    if (libre && Vide(m, new Vector3(1.95f, 2.3f, 0.24f), lacet)) ok.Add((p, q, lacet));
                }
            }
            var mb = Dessin(); Vector3 o0 = s.p.position; var poteaux = new HashSet<Vector2Int>();
            foreach (var (a, b, lacet) in ok)
            {
                foreach (Vector3 v in new[] { a, b }) if (poteaux.Add(new Vector2Int(Mathf.RoundToInt(v.x * 4f), Mathf.RoundToInt(v.z * 4f)))) PropLibrary.SpawnNative("modular_chainlink_fence__poteau", v - Vector3.up * 0.12f, lacet, s.g, true, Hide);
                Vector3 m = (a + b) / 2f; m.y = Mathf.Min(a.y, b.y) - 0.06f; PropLibrary.SpawnNative("modular_chainlink_fence__pan", m, lacet, s.g, true, Hide);
                if (!barbele) continue;
                Vector3 q0 = default, w = (b - a).normalized, n = Vector3.Cross(w, Vector3.up);
                for (int k = 0; k <= 18; k++) { float t = k * 2f * Mathf.PI / 6f; Vector3 v = Vector3.Lerp(a, b, k / 18f) - o0 + Vector3.up * (2.62f + Mathf.Sin(t) * 0.2f) + n * (Mathf.Cos(t) * 0.2f); if (k > 0) Fil(mb, AC, q0, v, 0.014f); q0 = v; }
                Fil(mb, AC, a - o0 + Vector3.up * 2.44f, b - o0 + Vector3.up * 2.44f, 0.014f);
            }
            if (barbele) Fin("Barbelés", mb, s.g, o0, Quaternion.identity, false);
            return ok.Count;
        }

        /// Parabole pleine tournée vers `dir`, avec jonc, bras et source ; `c` est le centre du dos.
        static void Soucoupe(MeshBuilder mb, Vector3 c, Vector3 dir, float r)
        {
            dir = dir.normalized; Quaternion q = Quaternion.LookRotation(dir); const int N = 20, A = 4; float F = r * 0.85f;
            Vector3 P(int i, int k, float dos) { float ray = r * k / A, t = i * 2f * Mathf.PI / N; return c + q * new Vector3(Mathf.Cos(t) * ray, Mathf.Sin(t) * ray, ray * ray / (4f * F) + dos); }
            for (int i = 0; i < N; i++)
                for (int k = 0; k < A; k++)
                {
                    Vector3 a = P(i, k, 0.05f), b = P(i + 1, k, 0.05f), d = P(i + 1, k + 1, 0.05f), e = P(i, k + 1, 0.05f), n = Vector3.Cross(d - a, e - b).normalized; if (Vector3.Dot(n, dir) < 0f) n = -n; Vector3 z = dir * 0.05f;
                    mb.Quad(BL, a, b, d, e, n); mb.Quad(TG, a - z, b - z, d - z, e - z, -n);
                    if (k == A - 1) Barre(mb, AC, e, d, r * 0.045f);
                }
            Vector3 f = c + dir * F; for (int i = 0; i < 3; i++) Barre(mb, AC, P(i * 7, A, 0.05f), f, 0.03f + r * 0.012f); Tube(mb, NO, f - dir * 0.12f * r, f + dir * 0.08f * r, 0.07f * r + 0.03f, 0.05f * r + 0.02f, 10, 1f, true);
            Tube(mb, AC, c - dir * 0.28f * r, c + dir * 0.06f, 0.16f * r, 0.2f * r, 10, 1f, true);
        }

        /// Groupe électrogène de chantier sous son abri de tôle, réservoir et câbles.
        void Groupe(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f);
            B(mb, BE, 0f, y - 0.12f, 0f, 5f, 0.4f, 3.2f, 3f); B(d, 0, 0f, y - 0.12f, 0f, 5f, 0.4f, 3.2f); y += 0.08f;
            B(mb, NO, -0.5f, y + 0.12f, 0f, 2.9f, 0.18f, 1.1f); B(mb, VE, -0.5f, y + 0.88f, 0f, 2.7f, 1.35f, 1.05f, 2.4f); B(mb, TG, -0.5f, y + 1.58f, 0f, 2.8f, 0.07f, 1.14f); B(d, 0, -0.5f, y + 0.8f, 0f, 2.9f, 1.6f, 1.14f);
            foreach (float z in new[] { -0.54f, 0.54f }) { for (int k = 0; k < 7; k++) B(mb, NO, -1.4f, y + 0.55f + 0.11f * k, z, 0.72f, 0.045f, 0.03f); B(mb, AC, -0.35f, y + 0.9f, z, 0.03f, 1.1f, 0.03f); B(mb, AC, 0.18f, y + 0.95f, z, 0.05f, 0.16f, 0.05f); }
            B(mb, AC, 0.88f, y + 1.05f, 0f, 0.05f, 0.6f, 0.7f); B(mb, VI, 0.91f, y + 1.15f, 0f, 0.02f, 0.22f, 0.45f); for (int k = 0; k < 3; k++) B(mb, k == 0 ? RO : JA, 0.915f, y + 0.9f, -0.15f + 0.15f * k, 0.03f, 0.05f, 0.05f);
            Tube(mb, RI, new Vector3(-1.2f, y + 1.55f, 0.2f), new Vector3(-1.2f, y + 3.25f, 0.2f), 0.07f, 0.07f, 10); Tube(mb, RI, new Vector3(-1.2f, y + 1.75f, 0.2f), new Vector3(-1.2f, y + 2.35f, 0.2f), 0.14f, 0.14f, 12, 1f, true);
            Tube(mb, RI, new Vector3(1.75f, y + 1f, -0.8f), new Vector3(1.75f, y + 1f, 0.8f), 0.38f, 0.38f, 18, 2f, true); foreach (float z in new[] { -0.55f, 0.55f }) { B(mb, AC, 1.75f, y + 0.32f, z, 0.6f, 0.6f, 0.07f); } B(d, 0, 1.75f, y + 0.7f, 0f, 0.76f, 1.4f, 1.6f);
            Cable(mb, NO, new Vector3(1.75f, y + 0.65f, 0f), new Vector3(0.85f, y + 0.4f, 0f), 0.12f, 0.03f, 6);
            foreach (float x in new[] { -2.35f, 2.35f }) foreach (float z in new[] { -1.45f, 1.45f }) { B(mb, AC, x, y + (z < 0f ? 1.2f : 1.35f), z, 0.09f, z < 0f ? 2.4f : 2.7f, 0.09f); B(d, 0, x, y + 1.3f, z, 0.1f, 2.6f, 0.1f); }
            Bloc(mb, TO, new Vector3(0.15f, y + 2.58f, 0f), new Vector3(5.1f, 0.05f, 3.6f), Quaternion.Euler(-5.9f, 0f, 0f)); foreach (float z in new[] { -1.45f, 0f, 1.45f }) Barre(mb, AC, new Vector3(-2.4f, y + 2.52f + z * 0.1f, z), new Vector3(2.4f, y + 2.52f + z * 0.1f, z), 0.07f);
            Fini("Groupe électrogène", mb, d, s.g, c.o, c.R); Ici(s, c, "metal_jerrycan", 1f, 1.1f, 30f, y); Ici(s, c, "Barrel_02", -2f, 1.05f, 0f, y);
            Eclairer(c.V(0f, y + 2.35f, 0.9f), 500f, 9f, s.g);
        }

        // ============================================================ CAMP DE QUARANTAINE
        void Quarantaine2(Site s)
        {
            float R = s.p.radius; Vector2 o = new Vector2(s.p.position.x, s.p.position.z);
            foreach (var (x, z, r) in new[] { (0f, 0f, 6.8f), (3.2f, 7.6f, 1.6f), (-0.6f, 9.4f, 1.6f), (1.5f, 8.2f, 2.4f), (0f, -16f, 3.5f), (0f, -7.5f, 2.6f) }) s.libres.Add((o + new Vector2(x, z), r));
            foreach (int n in new[] { 4, 3, 2 }) if (Loger(s, n * 6.3f, 9.2f, 3.4f, R * 0.62f, 2f, out Cadre t, loin: 34f, pente: 0.6f)) { Alignement(s, t, n); break; }
            if (Loger(s, 9.4f, 7f, 3f, -R * 0.55f, -R * 0.2f, out Cadre tr, loin: 34f)) Brancards(s, tr);
            if (Loger(s, 6.4f, 10.4f, 3.2f, -3f, -R * 0.55f, out Cadre sas, loin: 34f)) Sas(s, sas);
            if (Loger(s, 3.8f, 8.6f, 3f, -R * 0.4f, R * 0.5f, out Cadre cam, loin: 34f)) { PropLibrary.SpawnNative("sf_camion_ural", cam.o, cam.lacet, s.g, true, Hide); }
            if (Loger(s, 5.4f, 3.8f, 3f, R * 0.3f, R * 0.6f, out Cadre gr, loin: 34f)) Groupe(s, gr);
            for (int i = 0; i < 2; i++) if (Loger(s, 4.2f, 3f, 1.6f, (i == 0 ? 0.62f : -0.2f) * R, (i == 0 ? -0.55f : 0.72f) * R, out Cadre dp)) Depot(s, dp, i);
            Physics.SyncTransforms();
            // enceinte : carré de grillage, ouvert sur les routes et sur deux passages gardés
            float k = R * 0.84f; Vector3 c = s.p.position; var trous = new List<(Vector2, float)> { (o + new Vector2(0f, -k), 3.6f), (o + new Vector2(0f, k), 3.6f) };
            Grille(s, new List<Vector3> { c + new Vector3(-k, 0f, k), c + new Vector3(k, 0f, k), c + new Vector3(k, 0f, -k), c + new Vector3(-k, 0f, -k), c + new Vector3(-k, 0f, k) }, trous, true);
            Physics.SyncTransforms();
            foreach (var (x, z, l) in new[] { (-0.6f, -0.62f, 40f), (0.64f, 0.6f, 225f), (0.6f, -0.66f, 320f), (-0.66f, 0.62f, 130f) }) if (Loger(s, 1f, 1f, 6f, x * R, z * R, out Cadre m, l, 8f)) MatProjecteur(m.o, l, 6.4f, s.g, AC);
            foreach (float z in new[] { -k, k })
                foreach (float x in new[] { -5.4f, 5.4f })
                    if (Loger(s, 2.6f, 0.9f, 1.2f, x, z + 1.6f * Mathf.Sign(z), out Cadre b, x > 0f ? 12f : -14f, 3f)) PropLibrary.Spawn("concrete_road_barrier", b.o, b.lacet, 2.4f, s.g, true, false, Hide);
        }

        /// Rangée de tentes militaires numérotées, caillebotis devant les portes, sacs de sable, guirlande de chantier.
        void Alignement(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); const float k = 0.8f; float L = n * 6.3f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 6.3f, y = c.Sol(x, -0.9f);
                AEchelle("sf_tente_militaire", c.V(x, Mathf.Min(y, c.Sol(x, 2f)) - 0.03f, -0.6f), c.lacet + 180f, k, s.g);
                foreach (float e in new[] { -1f, 1f }) { Bloc(d, 0, new Vector3(x + e * 2.2f, y + 1f, -1f), new Vector3(0.25f, 2.2f, 6.3f), Quaternion.Euler(0f, 0f, e * 14f)); Bloc(d, 0, new Vector3(x + e * 1.75f, y + 1f, 2.1f), new Vector3(1.9f, 2.2f, 0.2f), Quaternion.identity); }
                Bloc(d, 0, new Vector3(x, y + 1f, -4.1f), new Vector3(5f, 2.4f, 0.2f), Quaternion.identity); foreach (float e in new[] { -1f, 1f }) Bloc(d, 0, new Vector3(x + e * 1.2f, y + 2.5f, -1f), new Vector3(2.7f, 0.2f, 6.3f), Quaternion.Euler(0f, 0f, e * -24f));
                // lits de camp à l'intérieur, numéro sur piquet
                foreach (float e in new[] { -1f, 1f }) for (int j = 0; j < 2; j++) LitDeCamp(mb, d, new Vector3(x + e * 1.45f, y, -2.9f + 2.3f * j), 0f, j == 1 && e > 0f);
                float px = x + 1.75f, pz = 3.5f, py = c.Sol(px, pz); Tube(mb, AC, new Vector3(px, py - 0.3f, pz), new Vector3(px, py + 1.2f, pz), 0.025f, 0.025f, 6); B(mb, BL, px, py + 1.25f, pz + 0.02f, 0.42f, 0.42f, 0.02f); Chiffre(mb, NO, i + 1, new Vector3(px, py + 1.25f, pz + 0.035f), 0.28f, Quaternion.Euler(0f, 180f, 0f));
                for (int j = 0; j < 5; j++) { float z = 2.35f + j * 0.3f; if (z < 3.7f) BP(mb, BO, x, c.Sol(x, z) + 0.04f, z, 1.3f, 0.04f, 0.24f); }
            }
            for (float x = -L / 2f + 0.3f; x < L / 2f - 0.2f; x += 0.32f) if (c.Sol(x, 4.1f) < 0.8f) BP(mb, BO, x, c.Sol(x, 4.1f) + 0.045f, 4.1f, 0.26f, 0.045f, 0.95f); foreach (float z in new[] { 3.75f, 4.45f }) for (float x = -L / 2f; x < L / 2f - 1.9f; x += 2f) Poutre(mb, BO, new Vector3(x, c.Sol(x, z), z), new Vector3(x + 2f, c.Sol(x + 2f, z), z), 0.07f);
            Vector3 q = default; for (int i = 0; i <= n; i++) { float x = (i - n / 2f) * 6.3f * 0.97f, y = c.Sol(x, 3.3f); Vector3 t = new Vector3(x, y + 3.1f, 3.3f); Tube(mb, BO, new Vector3(x, y - 0.4f, 3.3f), t, 0.06f, 0.05f, 7); B(d, 0, x, y + 1.4f, 3.3f, 0.12f, 3f, 0.12f); if (i > 0) Guirlande(mb, q, t, 0.35f); q = t; }
            Fini("Tentes de quarantaine", mb, d, s.g, c.o, c.R);
            for (int i = 1; i < n; i++) { float x = (i - n / 2f) * 6.3f; Ici(s, c, "bh_sacs_sable", x, 2.4f, 0f); if (i % 2 == 1) Ici(s, c, "metal_trash_can", x - 0.3f, 1.2f, 0f); }
            Eclairer(c.V(0f, 2.9f, 3.5f), 900f, 14f, s.g);
        }

        static void LitDeCamp(MeshBuilder mb, MeshBuilder d, Vector3 p, float lacet, bool vide)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f); Vector3 V(float x, float y, float z) => p + q * new Vector3(x, y, z);
            foreach (float x in new[] { -0.36f, 0.36f }) Barre(mb, AC, V(x, 0.42f, -0.95f), V(x, 0.42f, 0.95f), 0.035f);
            foreach (float z in new[] { -0.8f, 0f, 0.8f }) { Barre(mb, AC, V(-0.36f, 0.42f, z), V(0.3f, 0f, z), 0.028f); Barre(mb, AC, V(0.36f, 0.42f, z), V(-0.3f, 0f, z), 0.028f); }
            Bloc(mb, VE, V(0f, 0.43f, 0f), new Vector3(0.72f, 0.025f, 1.9f), q);
            if (!vide) { Bloc(mb, TL, V(0.03f, 0.48f, -0.2f), new Vector3(0.7f, 0.08f, 1.3f), q * Quaternion.Euler(0f, 3f, 0f)); Bloc(mb, BL, V(0f, 0.5f, 0.72f), new Vector3(0.5f, 0.1f, 0.3f), q * Quaternion.Euler(0f, -6f, 0f)); }
            Bloc(d, 0, V(0f, 0.24f, 0f), new Vector3(0.76f, 0.5f, 1.95f), q);
        }

        /// Abri de tri : toile sur portique, brancards à roulettes, potences à perfusion, paravents, tables.
        void Brancards(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); const float X = 4.1f, Z = 2.7f; float y = c.Sol(0f, 0f);
            foreach (float x in new[] { -X, 0f, X })
            {
                foreach (float z in new[] { -Z, Z }) { float b = c.Sol(x, z); Tube(mb, AC, new Vector3(x, b - 0.3f, z), new Vector3(x, y + 2.15f, z), 0.04f, 0.04f, 8); B(mb, AC, x, b + 0.02f, z, 0.24f, 0.05f, 0.24f); B(d, 0, x, y + 1f, z, 0.1f, 2.4f, 0.1f); Barre(mb, AC, new Vector3(x, y + 2.15f, z), new Vector3(x, y + 2.95f, 0f), 0.05f); }
                Barre(mb, AC, new Vector3(x, y + 2.15f, -Z), new Vector3(x, y + 2.15f, Z), 0.04f);
            }
            foreach (var (yy, z) in new[] { (2.15f, -Z), (2.95f, 0f), (2.15f, Z) }) Barre(mb, AC, new Vector3(-X, y + yy, z), new Vector3(X, y + yy, z), 0.045f);
            foreach (float e in new[] { -1f, 1f }) Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(-X - 0.25f, X + 0.25f, u), y + Mathf.Lerp(3f, 2.12f, v) - 0.07f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * Mathf.Sin(v * Mathf.PI), e * Mathf.Lerp(0f, Z + 0.2f, v)), 12, 4);
            Toile(mb, TL, (u, v) => new Vector3(Mathf.Lerp(-X, X, u), y + Mathf.Lerp(2.12f, 0.05f, v), -Z - 0.03f - 0.06f * Mathf.Sin(u * 22f) * v), 24, 3); B(d, 0, 0f, y + 1.1f, -Z, X * 2f, 2.2f, 0.08f);
            foreach (float e in new[] { -1f, 1f }) { float ee = e; Bloc(mb, BL, new Vector3(1.9f * e, y + 1.75f + 0.8f, e < 0f ? 1f : 1f), new Vector3(0.9f, 0.9f, 0.012f), Quaternion.Euler(-73f, 0f, 0f)); }
            Bloc(mb, RO, new Vector3(0f, y + 1.9f, Z + 0.17f), new Vector3(0.62f, 0.2f, 0.02f), Quaternion.identity); Bloc(mb, RO, new Vector3(0f, y + 1.9f, Z + 0.17f), new Vector3(0.2f, 0.62f, 0.025f), Quaternion.identity); Bloc(mb, BL, new Vector3(0f, y + 1.9f, Z + 0.15f), new Vector3(0.95f, 0.95f, 0.02f), Quaternion.identity);
            for (int i = 0; i < 5; i++) if (i != 2) { float x = -3.2f + 1.6f * i; Brancard(mb, d, new Vector3(x, c.Sol(x, -1.2f), -1.2f), 4f * Mathf.Sin(i * 3f), i); }
            // paravents de toile blanche entre deux brancards
            foreach (float x in new[] { -2.4f, 2.4f }) for (int k = 0; k < 3; k++) { Quaternion q = Quaternion.Euler(0f, 90f + (k % 2 == 0 ? 16f : -16f), 0f); Vector3 v = new Vector3(x + 0.05f * k, y + 0.95f, -2f + 0.62f * k); Bloc(mb, BL, v, new Vector3(0.6f, 1.35f, 0.02f), q); foreach (float e in new[] { -0.3f, 0.3f }) Bloc(mb, AC, v + q * new Vector3(e, -0.05f, 0f), new Vector3(0.03f, 1.75f, 0.03f), q); }
            // table de soins, bacs jaunes à déchets
            B(mb, AC, 2.4f, y + 0.8f, 1.5f, 1.6f, 0.04f, 0.65f); foreach (float x in new[] { 1.65f, 3.15f }) foreach (float z in new[] { 1.23f, 1.77f }) B(mb, AC, x, y + 0.4f, z, 0.035f, 0.8f, 0.035f); B(d, 0, 2.4f, y + 0.4f, 1.5f, 1.6f, 0.84f, 0.65f);
            foreach (var (x, z) in new[] { (-3.6f, 1.7f), (-3f, 1.95f) }) { float b = c.Sol(x, z); Tube(mb, JA, new Vector3(x, b, z), new Vector3(x, b + 0.62f, z), 0.2f, 0.24f, 14); Tube(mb, NO, new Vector3(x, b + 0.62f, z), new Vector3(x, b + 0.68f, z), 0.255f, 0.24f, 14, 1f, true); B(d, 0, x, b + 0.33f, z, 0.44f, 0.68f, 0.44f); }
            Fini("Abri de tri", mb, d, s.g, c.o, c.R);
            Ici(s, c, "medical_box", 2.1f, 1.5f, 10f, y + 0.83f, false); Ici(s, c, "wheelchair_01", 0.2f, 1.2f, 25f); Ici(s, c, "trashbag", -3.9f, 2.3f, 0f, float.NaN, false); Ici(s, c, "plastic_crate_01", 3.6f, 2.1f, 14f); Ici(s, c, "medical_box", 2.7f, 1.55f, -24f, y + 0.83f, false);
            Eclairer(c.V(0f, y + 2.6f, 0.4f), 600f, 9f, s.g);
        }

        static void Brancard(MeshBuilder mb, MeshBuilder d, Vector3 p, float lacet, int n)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f); Vector3 V(float x, float y, float z) => p + q * new Vector3(x, y, z);
            foreach (float x in new[] { -0.29f, 0.29f }) { Barre(mb, AC, V(x, 0.72f, -1f), V(x, 0.72f, 1f), 0.035f); Barre(mb, AC, V(x, 0.14f, -0.7f), V(x, 0.7f, 0.5f), 0.03f); Barre(mb, AC, V(x, 0.14f, 0.7f), V(x, 0.7f, -0.5f), 0.03f); foreach (float z in new[] { -0.7f, 0.7f }) Roue(mb, V(x, 0.08f, z), 0.08f, 0.04f, false); }
            foreach (float z in new[] { -0.7f, 0f, 0.7f }) Barre(mb, AC, V(-0.29f, 0.7f, z), V(0.29f, 0.7f, z), 0.03f);
            Bloc(mb, n % 2 == 0 ? VE : BL, V(0f, 0.79f, 0f), new Vector3(0.56f, 0.1f, 1.9f), q); Bloc(mb, BL, V(0f, 0.88f, 0.72f), new Vector3(0.42f, 0.09f, 0.28f), q * Quaternion.Euler(0f, 7f, 0f));
            if (n != 1) Toile(mb, n == 3 ? BL : TL, (u, v) => V(Mathf.Lerp(-0.4f, 0.4f, u), 0.86f + 0.05f * Mathf.Sin(v * 6f) - (u < 0.15f || u > 0.85f ? 0.3f : 0f), Mathf.Lerp(-0.95f, 0.4f, v)), 7, 5);
            else B(mb, RO, p.x, p.y + 0.845f, p.z - 0.2f, 0.3f, 0.006f, 0.45f);
            Tube(mb, AC, V(0.42f, 0f, 0.6f), V(0.42f, 1.85f, 0.6f), 0.014f, 0.014f, 6); Barre(mb, AC, V(0.28f, 1.85f, 0.6f), V(0.56f, 1.85f, 0.6f), 0.02f); Bloc(mb, BL, V(0.3f, 1.7f, 0.6f), new Vector3(0.12f, 0.2f, 0.04f), q); Cable(mb, BL, V(0.3f, 1.6f, 0.6f), V(0.1f, 0.9f, 0.3f), 0.1f, 0.01f, 5); for (int k = 0; k < 4; k++) { Quaternion r = Quaternion.Euler(0f, k * 90f, 0f); Barre(mb, AC, V(0.42f, 0.06f, 0.6f), V(0.42f, 0.02f, 0.6f) + r * Vector3.forward * 0.2f, 0.02f); }
            Bloc(d, 0, V(0f, 0.45f, 0f), new Vector3(0.62f, 0.9f, 2f), q);
        }

        /// Sas de décontamination : tunnel de toile qu'on traverse, bacs à fond grillagé, rampes de douche, cuve et pompe, panneaux et barrières.
        void Sas(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); float y = Mathf.Max(c.Sol(0f, -3.6f), c.Sol(0f, 3.6f), c.Sol(0f, 0f)); const float W = 1.65f, L = 7.6f, x0 = -1.1f;
            Vector3 A(float t, float z, float ep = 0f) { float a = t * Mathf.PI; return new Vector3(x0 - Mathf.Cos(a) * (W + ep), y + Mathf.Pow(Mathf.Sin(a), 0.6f) * (2.55f + ep), z); }
            for (int k = 0; k <= 5; k++) { float z = (k / 5f - 0.5f) * L; for (int i = 0; i < 12; i++) Barre(mb, AC, A(i / 12f, z, -0.03f), A((i + 1) / 12f, z, -0.03f), 0.045f); }
            for (int k = 0; k < 3; k++) { float z0 = (k / 3f - 0.5f) * L, z1 = ((k + 1) / 3f - 0.5f) * L; int m = k == 1 ? BL : TL; Toile(mb, m, (u, v) => A(u, Mathf.Lerp(z0, z1, v), 0.02f), 16, 3); }
            for (int i = 0; i < 6; i++) foreach (float e in new[] { -1f, 1f }) Bloc(d, 0, new Vector3(x0 + e * (W - 0.02f), y + 0.9f, (i / 5f - 0.5f) * (L - 1.3f)), new Vector3(0.12f, 2f, 1.5f), Quaternion.Euler(0f, 0f, e * 3f)); B(d, 0, x0, y + 2.6f, 0f, 2.4f, 0.1f, L);
            // trois bacs, caillebotis, eau sale ; franchissables d'un pas
            foreach (float z in new[] { -2.5f, 0f, 2.5f })
            {
                B(mb, AC, x0, y + 0.03f, z, 2.4f, 0.05f, 2f); B(d, 0, x0, y + 0.04f, z, 2.4f, 0.12f, 2f); foreach (float e in new[] { -1f, 1f }) { B(mb, AC, x0 + e * 1.2f, y + 0.09f, z, 0.05f, 0.16f, 2f); B(mb, AC, x0, y + 0.09f, z + e, 2.4f, 0.12f, 0.05f); }
                B(mb, z == 0f ? VI : TE, x0, y + 0.075f, z, 2.36f, 0.02f, 1.94f); for (int k = 0; k < 9; k++) B(mb, AC, x0, y + 0.12f, z - 0.88f + k * 0.22f, 2.3f, 0.03f, 0.05f);
            }
            // rampes de douche au centre
            foreach (float z in new[] { -0.6f, 0.6f }) { for (int i = 1; i < 11; i++) Barre(mb, JA, A(i / 12f, z, -0.16f), A((i + 1) / 12f, z, -0.16f), 0.035f); foreach (int i in new[] { 2, 4, 6, 8, 10 }) { Vector3 v = A(i / 12f, z, -0.16f); Vector3 n = (new Vector3(x0, y + 1.2f, z) - v).normalized; Tube(mb, NO, v, v + n * 0.12f, 0.02f, 0.05f, 8, 1f, true); } }
            // lanières aux deux bouts, laissées ouvertes au milieu
            foreach (float z in new[] { -L / 2f, L / 2f }) for (int k = 0; k < 9; k++) { float x = x0 - 1.32f + 0.33f * k; if (Mathf.Abs(x - x0) < 0.4f) continue; float h = Mathf.Min(2.3f, 2.5f * Mathf.Pow(Mathf.Max(0.05f, 1f - Mathf.Pow((x - x0) / W, 2f)), 0.3f)); Bloc(mb, k % 2 == 0 ? BL : TL, new Vector3(x, y + 0.12f + h / 2f, z), new Vector3(0.3f, h, 0.01f), Quaternion.Euler(4f * Mathf.Sin(k * 5f), 0f, 0f)); }
            // chicane de barrières rayées et panneaux de zone
            foreach (float e in new[] { -1f, 1f }) { float x = x0 + e * 2.1f, z = 4.6f, b = c.Sol(x, z); for (int k = 0; k < 6; k++) B(mb, k % 2 == 0 ? RO : BL, x - 0.6f + 0.24f * k, b + 0.95f, z, 0.24f, 0.18f, 0.04f); foreach (float q in new[] { -0.6f, 0.6f }) { B(mb, AC, x + q, b + 0.5f, z, 0.05f, 1.1f, 0.05f); B(mb, AC, x + q, b + 0.03f, z, 0.06f, 0.05f, 0.6f); } B(d, 0, x, b + 0.55f, z, 1.44f, 1.1f, 0.1f); }
            // cuve souple, pompe, tuyaux
            float yb = c.Sol(2f, -1.6f); Tube(mb, BE, new Vector3(1.95f, yb - 0.2f, -2f), new Vector3(1.95f, yb + 0.06f, -2f), 1.2f, 1.2f, 20, 2f, true); Tube(mb, JA, new Vector3(1.95f, yb + 0.05f, -2f), new Vector3(1.95f, yb + 1.35f, -2f), 1.05f, 1.05f, 24); Tube(mb, NO, new Vector3(1.95f, yb + 1.35f, -2f), new Vector3(1.95f, yb + 1.5f, -2f), 1.08f, 0.3f, 24, 2f, true); foreach (float h in new[] { 0.35f, 0.75f, 1.15f }) Tube(mb, AC, new Vector3(1.95f, yb + h, -2f), new Vector3(1.95f, yb + h + 0.05f, -2f), 1.07f, 1.07f, 24); Bloc(d, 0, new Vector3(1.95f, yb + 0.7f, -2f), new Vector3(1.8f, 1.5f, 1.8f), Quaternion.identity); Bloc(d, 0, new Vector3(1.95f, yb + 0.7f, -2f), new Vector3(1.6f, 1.5f, 1.6f), Quaternion.Euler(0f, 45f, 0f));
            yb = c.Sol(1.9f, 0.4f); B(mb, RO, 1.9f, yb + 0.35f, 0.4f, 0.8f, 0.5f, 0.5f); Tube(mb, AC, new Vector3(1.4f, yb + 0.35f, 0.4f), new Vector3(1.05f, yb + 0.35f, 0.4f), 0.16f, 0.12f, 10, 1f, true); B(mb, NO, 1.9f, yb + 0.06f, 0.4f, 1f, 0.08f, 0.6f); B(d, 0, 1.8f, yb + 0.32f, 0.4f, 1f, 0.64f, 0.6f);
            Cable(mb, NO, new Vector3(1.1f, yb + 0.35f, 0.4f), new Vector3(0.62f, y + 0.6f, 0.6f), 0.2f, 0.07f, 8); Cable(mb, NO, new Vector3(1.9f, yb + 0.4f, 0.1f), new Vector3(1.95f, yb + 0.4f, -0.95f), 0.12f, 0.07f, 6);
            Fini("Sas de décontamination", mb, d, s.g, c.o, c.R);
            Enseigne("zone", c.V(x0, y + 2.95f, L / 2f + 0.05f), c.lacet, 2.6f, s.g); foreach (var (id, x, z, r) in new[] { ("barrel_03", 1.7f, 2.2f, 0f), ("barrel_03", 2.4f, 2.4f, 40f), ("plastic_container", 1.8f, 3.4f, 10f), ("trashbag", 2.5f, 3.3f, 0f) }) Ici(s, c, id, x, z, r, float.NaN, id != "trashbag");
            Eclairer(c.V(x0, y + 2.2f, 0f), 700f, 10f, s.g);
        }

        /// Palettes de vivres et de matériel sous filet, caisses militaires.
        void Depot(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur();
            foreach (var (x, z, h) in new[] { (-1.2f, -0.5f, 3), (0.35f, -0.6f, 2) })
            {
                float y = c.Sol(x, z); for (int k = 0; k < 5; k++) BP(mb, BO, x - 0.5f + 0.25f * k, y + 0.13f, z, 0.18f, 0.03f, 1.1f); foreach (float e in new[] { -0.5f, 0f, 0.5f }) BP(mb, BO, x, y + 0.05f, z + e, 1.2f, 0.12f, 0.1f);
                for (int e = 0; e < h; e++) for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) if (!(e == h - 1 && i == 1 && j == n)) Bloc(mb, (i + j + e + n) % 3 == 0 ? VE : (i + e) % 2 == 0 ? BO : TL, new Vector3(x - 0.29f + 0.58f * i, y + 0.32f + 0.36f * e, z - 0.27f + 0.54f * j), new Vector3(0.54f, 0.34f, 0.5f), Quaternion.Euler(0f, 3f * Mathf.Sin(i * 7f + j * 3f + e * 5f), 0f));
                B(d, 0, x, y + 0.08f + 0.18f * h, z, 1.2f, 0.16f + 0.36f * h, 1.1f);
            }
            Fini("Dépôt de matériel", mb, d, s.g, c.o, c.R); Ici(s, c, "wooden_military_crate", 1.4f, 0.7f, 12f); Ici(s, c, n == 0 ? "hand_truck" : "old_military_compressor", 1.5f, -0.6f, 20f); Ici(s, c, "metal_jerrycan", -0.4f, 0.8f, 50f);
        }

        // ============================================================ STATION RADIO
        void Radio2(Site s)
        {
            float R = s.p.radius; Transform m = Nommes(s.g, "Pylône").Find(t => true); Vector3 pied = s.p.position; bool mat = m != null;
            if (mat)
            {
                pied = m.position; pied.y = HeightAt(pied.x, pied.z); Effacer(m); foreach (Transform t in Nommes(s.g, "Traverse")) Eteindre(t); Physics.SyncTransforms();
                float b = 0.5f; foreach (float e in new[] { 1.7f, 1.35f, 1f, 0.75f }) if (Convient(s, pied.x, pied.z, e * 2f + 0.8f, e * 2f + 0.8f, 6f, 0f, 1f, 4.4f, 99f, out _)) { b = e; break; }
                MatHaubane(s, pied, b); Physics.SyncTransforms();
                // enclos de sécurité au pied, avec un passage
                float k = 1.93f * 2.5f; var o = new Vector2(pied.x, pied.z); Vector3 v = s.p.position - pied; float a = Mathf.Round(Mathf.Atan2(v.x, v.z) / (Mathf.PI / 2f)) * Mathf.PI / 2f;
                Grille(s, new List<Vector3> { pied + new Vector3(-k, 0f, k), pied + new Vector3(k, 0f, k), pied + new Vector3(k, 0f, -k), pied + new Vector3(-k, 0f, -k), pied + new Vector3(-k, 0f, k) }, new List<(Vector2, float)> { (o + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * k, 1.6f) }, false);
                s.pris.Add((o, 0f, k * 2f + 0.6f, k * 2f + 0.6f)); Physics.SyncTransforms();
            }
            Vector3 u = (pied - s.p.position); u.y = 0f; u = u.magnitude < 1f ? Vector3.forward : u.normalized; Vector3 w = Vector3.Cross(u, Vector3.up);
            if (Loger(s, 5.6f, 3.9f, 3.3f, w.x * 9f, w.z * 9f, out Cadre g, loin: 28f)) { Groupe(s, g); if (mat) Ligne2(s, g.V(2.3f, 2.9f, -1.45f), pied + Vector3.up * 6.6f); }
            for (int i = 0; i < 3; i++) { float r = i == 0 ? 2.2f : 1.5f, q = r * 2.3f; Vector3 v = i == 0 ? -w * 9f : (i == 1 ? -w * 11f + u * 6f : w * 10f - u * 7f); if (Loger(s, q, q, r * 2.4f, v.x, v.z, out Cadre c, loin: 26f)) SoucoupeAuSol(s, c, r, 130f + 40f * i); }
            if (Loger(s, 4.6f, 3f, 2f, -u.x * 8f, -u.z * 8f, out Cadre dv, loin: 26f)) { var mb = Dessin(); var d = Dur(); foreach (var (x, r) in new[] { (-1.3f, 0.75f), (0.4f, 0.6f) }) { float y = c0(dv, x); foreach (float z in new[] { -0.4f, 0.4f }) { Tube(mb, BO, new Vector3(x, y + r, z - 0.04f), new Vector3(x, y + r, z + 0.04f), r, r, 20, 2f, true); } Tube(mb, NO, new Vector3(x, y + r, -0.4f), new Vector3(x, y + r, 0.4f), r * 0.7f, r * 0.7f, 18); B(d, 0, x, y + r, 0f, r * 1.7f, r * 2f, 0.9f); } Fini("Tourets de câble", mb, d, s.g, dv.o, dv.R); Ici(s, dv, "utility_box_02", 1.7f, -0.5f, 0f); Ici(s, dv, "wooden_ladder", 1.7f, 0.8f, 0f); }
            foreach (Transform t in Nommes(s.g, "Local technique")) if (mat) { Bounds b = default; if (t.TryGetComponent(out MeshRenderer r)) b = r.bounds; if (b.size.y > 0.5f && b.size.y < 8f) Ligne2(s, new Vector3(t.position.x, b.max.y + 1.2f, t.position.z), pied + Vector3.up * 7.6f, true); }
            if (Loger(s, 1f, 1f, 6f, 4f, -9f, out Cadre l, loin: 20f)) MatProjecteur(l.o, l.lacet, 6f, s.g);
            float c0(Cadre c, float x) => c.Sol(x, 0f);
        }

        /// Câble aérien entre deux points du monde ; `potence` ajoute le petit mât de toit au départ.
        void Ligne2(Site s, Vector3 a, Vector3 b, bool potence = false)
        {
            var mb = Dessin(); Vector3 d = b - a; if (potence) { Tube(mb, AC, Vector3.down * 1.4f, Vector3.up * 0.15f, 0.045f, 0.045f, 8); B(mb, AC, 0f, 0.02f, 0f, 0.5f, 0.06f, 0.06f); }
            foreach (float e in new[] { -0.12f, 0.12f }) Cable(mb, NO, new Vector3(e, 0f, 0f), d + new Vector3(e, 0f, 0f), Mathf.Min(0.7f, d.magnitude * 0.03f), 0.03f, 10); Fin("Câbles", mb, s.g, a, Quaternion.identity, false);
        }

        /// Pylône de 42 m : treillis effilé rouge et blanc, échelle à crinoline, paliers, paraboles, panneaux et trois nappes de haubans.
        void MatHaubane(Site s, Vector3 p, float b)
        {
            var mb = Dessin(); var d = Dur(); const float H = 42f; float D(float y) => Mathf.Lerp(b, 0.36f, Mathf.Clamp01(y / 27f)); Vector3 K(int k, float y) { float e = D(y); k &= 3; return new Vector3(k == 0 || k == 3 ? -e : e, y, k < 2 ? -e : e); }
            foreach (int k in new[] { 0, 1, 2, 3 }) { Vector3 v = K(k, 0f); float g = HeightAt(p.x + v.x, p.z + v.z) - p.y; B(mb, BE, v.x, g, v.z, 0.75f, 0.9f, 0.75f); B(d, 0, v.x, g, v.z, 0.75f, 0.9f, 0.75f); Barre(d, 0, v, K(k, 6f), 0.16f); Barre(d, 0, K(k, 6f), K(k, 27f), 0.16f); }
            int n = 0; for (float y = 0f; y < H - 0.1f; n++)
            {
                float h = Mathf.Min(y < 27f ? Mathf.Max(1.4f, D(y) * 1.7f) : 1.2f, H - y); if (H - y - h < 0.5f) h = H - y; int c = (int)(y / 6f) % 2 == 0 ? RO : BL;
                for (int k = 0; k < 4; k++) { Vector3 a = K(k, y), e = K(k + 1, y), a2 = K(k, y + h), e2 = K(k + 1, y + h); Barre(mb, c, a, a2, y < 27f ? 0.13f : 0.09f); Barre(mb, c, a, e2, 0.055f); if (y < 27f) Barre(mb, c, e, a2, 0.055f); Barre(mb, c, a2, e2, 0.06f); }
                y += h;
            }
            // échelle et arceaux
            for (float y = 0.4f; y < 38f; y += 0.33f) { float z = -D(y) - 0.12f; Barre(mb, AC, new Vector3(-0.2f, y, z), new Vector3(0.2f, y, z), 0.028f); }
            foreach (float x in new[] { -0.2f, 0.2f }) { Barre(mb, AC, new Vector3(x, 0.2f, -D(0f) - 0.12f), new Vector3(x, 27f, -D(27f) - 0.12f), 0.045f); Barre(mb, AC, new Vector3(x, 27f, -D(27f) - 0.12f), new Vector3(x, 38f, -D(38f) - 0.12f), 0.045f); }
            for (float y = 3f; y < 37f; y += 1.7f) for (int i = 0; i < 6; i++) { Vector3 V(int j) { float a = Mathf.PI * j / 6f; return new Vector3(-Mathf.Cos(a) * 0.36f, y, -D(y) - 0.12f - Mathf.Sin(a) * 0.6f); } Barre(mb, AC, V(i), V(i + 1), 0.025f); }
            // paliers grillagés avec garde-corps
            foreach (float y in new[] { 15.4f, 29.2f }) { float e = D(y) + 0.75f; for (int i = 0; i < 4; i++) { Quaternion q = Quaternion.Euler(0f, i * 90f, 0f); Bloc(mb, AC, new Vector3(0f, y, 0f) + q * new Vector3(0f, 0f, e - 0.35f), new Vector3(e * 2f, 0.05f, 0.7f), q); if (i != 2) Lisses(mb, null, JA, new Vector3(0f, y, 0f) + q * new Vector3(-e, 0f, e), new Vector3(0f, y, 0f) + q * new Vector3(e, 0f, e), 1.2f, 1f); } }
            // paraboles et antennes
            float a0 = Hach(p.x, p.z) * 360f; foreach (var (y, a, r) in new[] { (17.2f, 20f, 1.15f), (20.5f, 150f, 0.85f), (24f, 260f, 0.95f), (31.4f, 80f, 0.7f), (33f, 200f, 0.6f) }) { Vector3 v = Quaternion.Euler(0f, a0 + a, 0f) * Vector3.forward; Vector3 c = Vector3.up * y + v * (D(y) * 1.2f + 0.3f); Barre(mb, AC, Vector3.up * y, c, 0.1f); Soucoupe(mb, c, v, r); }
            for (int i = 0; i < 6; i++) { Quaternion q = Quaternion.Euler(0f, a0 + i * 60f, 0f); float y = i % 2 == 0 ? 37.6f : 35.6f; Bloc(mb, BL, new Vector3(0f, y, 0f) + q * Vector3.forward * 0.95f, new Vector3(0.28f, 1.7f, 0.12f), q); foreach (float e in new[] { -0.6f, 0.6f }) Barre(mb, AC, new Vector3(0f, y + e, 0f), new Vector3(0f, y + e, 0f) + q * Vector3.forward * 0.95f, 0.045f); }
            foreach (var (x, h) in new[] { (-0.3f, 4.5f), (0.3f, 3.2f) }) Tube(mb, x < 0f ? BL : AC, new Vector3(x, H, -x), new Vector3(x, H + h, -x), 0.035f, 0.015f, 6);
            Fil(mb, NO, new Vector3(0.25f, 1.6f, -D(0f)), new Vector3(0.25f, 36f, -D(36f)), 0.09f); B(mb, TG, 0f, 1.25f, D(1f), 0.8f, 1f, 0.3f);
            // haubans : l'orientation qui trouve trois ancrages libres hors de la route
            float mieux = -1f, ang = 0f; for (int t = 0; t < 12; t++) { float note = 0f; for (int k = 0; k < 3; k++) if (Ancre(s, p, t * 10f + k * 120f, out _)) note++; if (note > mieux) { mieux = note; ang = t * 10f; } }
            for (int k = 0; k < 3; k++)
            {
                if (!Ancre(s, p, ang + k * 120f, out Vector3 w)) continue; Vector3 v = w - p; B(mb, BE, v.x, v.y + 0.1f, v.z, 0.9f, 0.9f, 0.9f); B(d, 0, v.x, v.y + 0.1f, v.z, 0.9f, 0.9f, 0.9f); s.pris.Add((new Vector2(w.x, w.z), 0f, 1f, 1f)); Vector3 f = -new Vector3(v.x, 0f, v.z).normalized; Vector3 bas = v + Vector3.up * 0.5f + f * 0.2f; Barre(mb, RI, v + Vector3.up * 0.4f, v + f * 0.35f + Vector3.up * 0.9f, 0.09f);
                foreach (float y in new[] { 13.5f, 26.5f, 39f }) { Vector3 t = Vector3.up * y - f * D(y); Fil(mb, AC, bas, t, 0.028f); Vector3 e = (t - bas).normalized; for (int i = 1; i < 3; i++) Tube(mb, NO, bas + e * (3.4f * i), bas + e * (3.4f * i + 0.3f), 0.06f, 0.06f, 7, 1f, true); Barre(mb, AC, bas, bas + e * 0.6f, 0.05f); }
            }
            Fini("Pylône à haubans", mb, d, s.g, p, Quaternion.identity); Eclairer(p + new Vector3(0f, 3f, b + 0.6f), 600f, 10f, s.g);
        }

        bool Ancre(Site s, Vector3 p, float a, out Vector3 v)
        {
            foreach (float r in new[] { 13f, 11.5f, 14.5f, 10f, 16f }) { v = p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r; if (Mathf.Abs(HeightAt(v.x, v.z) - p.y) < 6f && Convient(s, v.x, v.z, 1.2f, 1.2f, 1.4f, 0f, 0.8f, 5f, 99f, out v)) return true; }
            v = default; return false;
        }

        void SoucoupeAuSol(Site s, Cadre c, float r, float cap)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f); Vector3 dir = Quaternion.Euler(-34f, cap - c.lacet, 0f) * Vector3.forward, t = new Vector3(0f, y + r * 0.95f, 0f);
            B(mb, BE, 0f, y - 0.1f, 0f, r * 1.3f, 0.5f, r * 1.3f); B(d, 0, 0f, y - 0.1f, 0f, r * 1.3f, 0.5f, r * 1.3f); Tube(mb, AC, new Vector3(0f, y + 0.1f, 0f), t, 0.14f * r, 0.1f * r, 12); for (int k = 0; k < 3; k++) Barre(mb, AC, Quaternion.Euler(0f, k * 120f, 0f) * new Vector3(0f, 0f, r * 0.55f) + Vector3.up * (y + 0.15f), t - Vector3.up * r * 0.25f, 0.06f);
            Vector3 b = t + dir * 0.3f * r; Soucoupe(mb, b, dir, r); Quaternion q = Quaternion.LookRotation(dir); Bloc(d, 0, b + dir * r * 0.15f, new Vector3(r * 1.5f, r * 1.5f, r * 0.35f), q); B(d, 0, 0f, y + r * 0.5f, 0f, 0.25f * r, r, 0.25f * r); B(mb, TG, r * 0.5f, y + 0.55f, -r * 0.4f, 0.4f, 0.7f, 0.25f); Cable(mb, NO, new Vector3(r * 0.5f, y + 0.6f, -r * 0.4f), b - dir * 0.2f * r, 0.12f, 0.03f, 6);
            Fini("Antenne au sol", mb, d, s.g, c.o, c.R);
        }

        // ============================================================ PLATEFORMES EN MER
        void Plateforme2(Site s)
        {
            Transform g = s.g; Vector3 o = new Vector3(s.p.position.x, 0f, s.p.position.z); var mb = Dessin(); var d = Dur(); const float Y = 10f, Y2 = 16.5f; bool petite = s.p.id == "petite_plateforme";
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            foreach (string n in new[] { "Garde-corps", "Escalier" }) foreach (Transform t in Nommes(g, n)) Effacer(t);
            foreach (string n in new[] { "Torchère", "Grue (fût)", "Grue (flèche)", "Rambarde", "Poteau" }) foreach (Transform t in Nommes(g, n)) Eteindre(t);

            // ---- jambes et contreventement, au-dessus de la chaussée qui passe dessous
            Vector2[] j = { new Vector2(-12f, -12f), new Vector2(12f, -12f), new Vector2(12f, 12f), new Vector2(-12f, 12f) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = j[i], b = j[(i + 1) % 4]; Vector2 e = (b - a).normalized; Vector3 A(float t, float y) { Vector2 v = Vector2.Lerp(a + e * 1.2f, b - e * 1.2f, t); return V(v.x, y, v.y); }
                Tube(mb, JA, V(a.x, 8.6f, a.y), V(a.x, 9.4f, a.y), 1.36f, 1.7f, 22); Tube(mb, RI, V(a.x, -1.5f, a.y), V(a.x, 1.3f, a.y), 1.33f, 1.33f, 22); Tube(mb, JA, V(a.x, 4.3f, a.y), V(a.x, 4.9f, a.y), 1.36f, 1.36f, 22);
                Tube(mb, JA, A(0f, 4.7f), A(1f, 4.7f), 0.26f, 0.26f, 10); Tube(mb, JA, A(0f, 9f), A(1f, 9f), 0.22f, 0.22f, 10);
                for (int k = 0; k < 6; k++) Tube(mb, k % 2 == 0 ? JA : RI, A(k / 6f, k % 2 == 0 ? 4.7f : 9f), A((k + 1) / 6f, k % 2 == 0 ? 9f : 4.7f), 0.17f, 0.17f, 8);
            }
            for (int k = -3; k <= 3; k++) { B(mb, RI, k * 4.8f, 9.15f, 0f, 0.3f, 0.5f, 31.4f); B(mb, RI, 0f, 9.2f, k * 4.8f, 31.4f, 0.4f, 0.26f); }
            foreach (float e in new[] { -15.95f, 15.95f }) { B(mb, JA, e, 9.72f, 0f, 0.14f, 0.5f, 32f); B(mb, JA, 0f, 9.72f, e, 32f, 0.5f, 0.14f); }
            foreach (float x in new[] { -4f, 14f }) foreach (float z in new[] { -4f, 14f }) { B(mb, JA, x, 13f, z, 0.24f, 6f, 0.62f); foreach (float e in new[] { -0.28f, 0.28f }) B(mb, JA, x + e, 13f, z, 0.08f, 6f, 0.62f); B(mb, AC, x, 10.04f, z, 1f, 0.08f, 1f); foreach (float e in new[] { -1f, 1f }) { if (x + e * 1.8f < 15f && x + e * 1.8f > -5f) Barre(mb, JA, V(x, 14.3f, z), V(x + e * 1.8f, 15.9f, z), 0.16f); if (z + e * 1.8f < 15f && z + e * 1.8f > -5f) Barre(mb, JA, V(x, 14.3f, z), V(x, 15.9f, z + e * 1.8f), 0.16f); } }
            for (int k = 0; k < 5; k++) { B(mb, RI, -4f + 4.5f * k, 15.75f, 5f, 0.22f, 0.36f, 19.4f); B(mb, RI, 5f, 15.8f, -4f + 4.5f * k, 19.4f, 0.28f, 0.2f); }

            // ---- garde-corps du pont inférieur, ouverts là où arrive la passerelle
            Vector3 rive = Shores.TryGetValue(s.p.id, out Vector3 r0) ? r0 : o + Vector3.forward * 100f; Vector2 vers = new Vector2(rive.x - o.x, rive.z - o.z).normalized; const float E = 15.85f;
            int cote = Mathf.Abs(vers.x) > Mathf.Abs(vers.y) ? (vers.x > 0f ? 1 : 3) : (vers.y > 0f ? 0 : 2); float arr = 16f / Mathf.Max(Mathf.Abs(vers.x), Mathf.Abs(vers.y)); Vector2 bord = vers * arr;
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 90f, 0f); Vector3 P(float t) => q * V(t, 0f, E) + Vector3.up * Y; var trous = new List<Vector2>();
                if (i == cote) { float t = (Quaternion.Inverse(q) * V(bord.x, 0f, bord.y)).x, l = 1.35f / Mathf.Max(0.5f, Mathf.Max(Mathf.Abs(vers.x), Mathf.Abs(vers.y))) + 0.35f; trous.Add(new Vector2(t - l, t + l)); }
                float x = -E; foreach (Vector2 t in trous) { if (t.x > x + 0.3f) Lisses(mb, d, JA, P(x), P(Mathf.Min(E, t.x))); x = t.y; }
                if (x < E - 0.3f) Lisses(mb, d, JA, P(x), P(E));
            }
            // rampe d'arrivée : la passerelle monte de la rive et passe sous le bord du pont
            {
                float yr = Mathf.Max(HeightAt(rive.x, rive.z), 0.5f) + 0.2f, L = new Vector2(rive.x - o.x, rive.z - o.z).magnitude, pente = (Y - 0.3f - yr) / Mathf.Max(1f, L - 16f); Vector3 dir = V(vers.x, 0f, vers.y); float Hp(float t) => Y - 0.3f - pente * (t - 16f) + 0.15f;
                float ext = arr + 3.2f; Vector3 a = dir * ext + Vector3.up * (Hp(ext) + 0.02f), b = dir * (arr - 0.25f) + Vector3.up * (Y + 0.02f); Quaternion q = Quaternion.LookRotation(b - a); Vector3 c = (a + b) / 2f - q * Vector3.up * 0.04f; Bloc(mb, AC, c, V(2.2f, 0.08f, (b - a).magnitude), q); Bloc(d, 0, c, V(2.2f, 0.08f, (b - a).magnitude), q); for (int k = 0; k < 9; k++) Bloc(mb, k % 2 == 0 ? JA : NO, Vector3.Lerp(a, b, (k + 0.5f) / 9f) + q * Vector3.up * 0.01f, V(2.2f, 0.02f, 0.12f), q);
            }
            foreach (Transform t in Nommes(g, "Rambarde"))
            {
                float l = Vector3.Scale(t.GetComponent<MeshFilter>().sharedMesh.bounds.size, t.localScale).z / 2f; var ra = Dessin(); Lisses(ra, null, JA, Vector3.back * l, Vector3.forward * l, 2f, 1f); Fin("Rambarde de passerelle", ra, g, t.position - t.rotation * Vector3.up * 0.5f, t.rotation, false);
            }

            // ---- pont supérieur : garde-corps ouvert devant l'escalier, escalier droit de 43°
            Lisses(mb, d, JA, V(-4.9f, Y2, -4.9f), V(14.9f, Y2, -4.9f)); Lisses(mb, d, JA, V(14.9f, Y2, -4.9f), V(14.9f, Y2, 14.9f)); Lisses(mb, d, JA, V(14.9f, Y2, 14.9f), V(-4.9f, Y2, 14.9f)); Lisses(mb, d, JA, V(-4.9f, Y2, 14.9f), V(-4.9f, Y2, 9.2f)); Lisses(mb, d, JA, V(-4.9f, Y2, 6.8f), V(-4.9f, Y2, -4.9f));
            foreach (float e in new[] { -5f, 15f }) { B(mb, JA, e, 16.2f, 5f, 0.12f, 0.62f, 20f); B(mb, JA, 5f, 16.2f, e, 20f, 0.62f, 0.12f); }
            {
                Vector3 a = V(-12f, Y, 8f), b = V(-5f, Y2, 8f), e = b - a; const int N = 34; for (int k = 0; k < N; k++) B(mb, AC, a.x + e.x * (k + 0.5f) / N, a.y + e.y * (k + 1f) / N - 0.03f, 8f, 0.27f, 0.05f, 2f);
                foreach (float z in new[] { -1.05f, 1.05f }) { Vector3 w = V(0f, -0.12f, z); Bloc(mb, JA, (a + b) / 2f + w, V(0.07f, 0.3f, e.magnitude), Quaternion.LookRotation(e)); foreach (float h in new[] { 0.6f, 1.1f }) Barre(mb, JA, a + w + Vector3.up * h, b + w + Vector3.up * h, 0.05f); for (int k = 0; k <= 6; k++) Barre(mb, JA, Vector3.Lerp(a, b, k / 6f) + w, Vector3.Lerp(a, b, k / 6f) + w + Vector3.up * 1.1f, 0.05f); Bloc(d, 0, (a + b) / 2f + w + Vector3.up * 0.65f, V(0.06f, 0.9f, e.magnitude), Quaternion.LookRotation(e)); }
                Quaternion q = Quaternion.LookRotation(e); Bloc(d, 0, (a + b) / 2f - q * Vector3.up * 0.1f, V(2.1f, 0.2f, e.magnitude), q); foreach (float z in new[] { 7f, 9f }) Barre(mb, JA, V(-8.4f, Y, z), V(-8.4f, 13.2f, z), 0.12f);
            }

            // ---- pont inférieur : séparateurs, module, cuves verticales, râtelier de tuyaux
            void Ballon(float x, float y, float z, float r, float l, int m)
            {
                Tube(mb, m, V(x - l / 2f, y, z), V(x + l / 2f, y, z), r, r, 24); foreach (float e in new[] { -1f, 1f }) { Tube(mb, m, V(x + e * l / 2f, y, z), V(x + e * (l / 2f + r * 0.35f), y, z), r, r * 0.75f, 24); Tube(mb, m, V(x + e * (l / 2f + r * 0.35f), y, z), V(x + e * (l / 2f + r * 0.55f), y, z), r * 0.75f, 0.05f, 24); B(mb, AC, x + e * l * 0.3f, (Y + y) / 2f - r * 0.3f, z, 0.25f, y - Y - r * 0.5f, r * 1.5f); Tube(mb, AC, V(x + e * l * 0.3f - 0.06f, y, z), V(x + e * l * 0.3f + 0.06f, y, z), r + 0.03f, r + 0.03f, 24); }
                Tube(mb, AC, V(x, y + r * 0.9f, z), V(x, y + r + 0.35f, z), 0.32f, 0.32f, 14, 2f, true); B(d, 0, x, (Y + y + r) / 2f, z, l + r, y + r - Y, r * 1.8f);
            }
            Ballon(8.6f, Y + 1.75f, 4.3f, 1f, 6.4f, BL); Ballon(8.6f, Y + 1.75f, 7.4f, 1f, 6.4f, petite ? TG : BL);
            foreach (float z in new[] { 4.3f, 7.4f }) { Tube(mb, RO, V(6.2f, Y + 2.7f, z), V(6.2f, Y + 4.4f, z), 0.13f, 0.13f, 10); Tube(mb, RO, V(11f, Y + 2.7f, z), V(11f, Y + 3.7f, z), 0.1f, 0.1f, 10); Tube(mb, AC, V(6.2f, Y + 3.3f, z - 0.05f), V(6.2f, Y + 3.3f, z + 0.35f), 0.2f, 0.2f, 14, 1f, true); }
            Tube(mb, RO, V(6.2f, Y + 4.4f, 3.4f), V(6.2f, Y + 4.4f, 8.4f), 0.13f, 0.13f, 10, 2f, true); Tube(mb, JA, V(11f, Y + 3.7f, 7.4f), V(11f, Y + 3.7f, -1f), 0.1f, 0.1f, 10); Tube(mb, JA, V(11f, Y + 3.7f, -1f), V(11f, Y + 0.6f, -1f), 0.1f, 0.1f, 10, 2f, true);
            // module d'habitation ou atelier en conteneurs, porte, fenêtres, climatiseur
            { int c = petite ? VE : BL; B(mb, c, 8.6f, Y + 1.5f, 12.2f, 9f, 2.9f, 2.8f, 2.4f); B(mb, AC, 8.6f, Y + 3f, 12.2f, 9.2f, 0.12f, 3f); B(d, 0, 8.6f, Y + 1.5f, 12.2f, 9f, 3.1f, 2.8f); for (int k = 0; k < 4; k++) { B(mb, RI, 4.1f + 3f * k, Y + 1.5f, 10.79f, 0.14f, 2.9f, 0.08f); if (k == 1) { B(mb, RO, 8.6f, Y + 1.1f, 10.78f, 0.95f, 2.05f, 0.05f); B(mb, AC, 8.95f, Y + 1.1f, 10.74f, 0.05f, 0.2f, 0.06f); } else if (k < 3) { B(mb, AC, 5.6f + 3f * k, Y + 1.75f, 10.79f, 1.3f, 0.9f, 0.05f); B(mb, VI, 5.6f + 3f * k, Y + 1.75f, 10.76f, 1.16f, 0.76f, 0.04f); } } B(mb, TG, 12.2f, Y + 2.1f, 10.6f, 0.8f, 0.6f, 0.4f); }
            // cuves verticales au nord-ouest
            foreach (var (x, z, r, h, m) in new[] { (-13.2f, 13.2f, 1.7f, 4.4f, TG), (-9.2f, 13.4f, 1.5f, 3.6f, petite ? RI : BL) })
            { Tube(mb, m, V(x, Y, z), V(x, Y + h, z), r, r, 26); Tube(mb, m, V(x, Y + h, z), V(x, Y + h + 0.4f, z), r, 0.15f, 26); foreach (float y in new[] { 0.1f, 1.4f, 2.7f }) Tube(mb, AC, V(x, Y + y, z), V(x, Y + y + 0.08f, z), r + 0.04f, r + 0.04f, 26); for (float y = 0.3f; y < h; y += 0.3f) B(mb, AC, x, Y + y, z - r - 0.1f, 0.4f, 0.03f, 0.03f); foreach (float e in new[] { -0.2f, 0.2f }) B(mb, AC, x + e, Y + h / 2f, z - r - 0.1f, 0.04f, h, 0.04f); Bloc(d, 0, V(x, Y + h / 2f, z), V(r * 1.75f, h, r * 1.75f), Quaternion.identity); Bloc(d, 0, V(x, Y + h / 2f, z), V(r * 1.75f, h, r * 1.75f), Quaternion.Euler(0f, 45f, 0f)); }
            Tube(mb, BL, V(-11.5f, Y + 0.6f, 13.2f), V(-10.7f, Y + 0.6f, 13.3f), 0.12f, 0.12f, 10); Tube(mb, NO, V(-11.1f, Y + 0.6f, 13.24f), V(-11.1f, Y + 1.05f, 13.24f), 0.03f, 0.03f, 6); Tube(mb, RO, V(-11.1f, Y + 1.05f, 13.24f), V(-11.1f, Y + 1.09f, 13.24f), 0.2f, 0.2f, 14, 1f, true);
            // râtelier le long du bord est jusqu'à la torchère
            for (int k = 0; k < 6; k++) { float z = -11f + 3.2f * k; B(mb, AC, 14.9f, Y + 0.35f, z, 0.9f, 0.08f, 0.12f); foreach (float e in new[] { -0.4f, 0.4f }) B(mb, AC, 14.9f + e, Y + 0.18f, z, 0.08f, 0.36f, 0.12f); } for (int k = 0; k < 4; k++) Tube(mb, new[] { RO, BL, JA, RI }[k], V(14.6f + 0.21f * k, Y + 0.48f, -11.6f), V(14.6f + 0.21f * k, Y + 0.48f, 5.6f), 0.08f, 0.08f, 9, 2f, true); B(d, 0, 14.95f, Y + 0.28f, -3f, 0.9f, 0.56f, 17.4f);
            // bouées et canot de survie sous bossoirs, à l'ouest
            foreach (float z in new[] { -8.2f, 2.4f }) for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f, b = (i + 1) * Mathf.PI / 6f; Barre(mb, i % 3 == 0 ? BL : RO, V(-15.72f, Y + 0.62f + Mathf.Sin(a) * 0.34f, z + Mathf.Cos(a) * 0.34f), V(-15.72f, Y + 0.62f + Mathf.Sin(b) * 0.34f, z + Mathf.Cos(b) * 0.34f), 0.1f); }
            if (cote != 3)
            {
                Corps(mb, RO, new[] { (V(-18f, Y + 0.6f, -6.2f), 0.1f, 0.1f), (V(-18f, Y + 0.65f, -5.7f), 0.9f, 0.7f), (V(-18f, Y + 0.7f, -4.6f), 1.2f, 1.05f), (V(-18f, Y + 0.7f, -1.6f), 1.2f, 1.05f), (V(-18f, Y + 0.65f, -0.5f), 0.9f, 0.7f), (V(-18f, Y + 0.6f, 0f), 0.1f, 0.1f) }, 18); B(mb, BL, -18f, Y + 1.85f, -2.2f, 1f, 0.6f, 1.2f); B(mb, VI, -18f, Y + 1.92f, -2.2f, 1.03f, 0.26f, 1.23f); Tube(mb, BL, V(-18f, Y + 0.7f, -3.2f), V(-18f, Y + 0.7f, -3f), 1.22f, 1.22f, 18);
                foreach (float z in new[] { -5f, -1.2f }) { Barre(mb, JA, V(-15.4f, Y, z), V(-15.6f, Y + 3.2f, z), 0.2f); Barre(mb, JA, V(-15.6f, Y + 3.2f, z), V(-18f, Y + 3.5f, z), 0.18f); Barre(mb, JA, V(-15.4f, Y + 1.8f, z), V(-17f, Y + 3.35f, z), 0.1f); Fil(mb, AC, V(-18f, Y + 3.45f, z), V(-18f, Y + 1.5f, z), 0.04f); }
            }

            // ---- torchère en treillis, allumée ; grue à flèche treillis
            Treillis(mb, JA, V(13f, Y - 0.6f, -13f), V(13f, Y + 20f, -13f), 1f, 0.11f); Tube(mb, RI, V(13f, Y, -13f), V(13f, Y + 21.2f, -13f), 0.16f, 0.16f, 10); Tube(mb, NO, V(13f, Y + 20.6f, -13f), V(13f, Y + 21.4f, -13f), 0.2f, 0.34f, 12); for (float y = 0.4f; y < 20f; y += 0.36f) B(mb, AC, 13f, Y + y, -12.42f, 0.4f, 0.03f, 0.03f); Tube(mb, RO, V(13f, Y + 0.48f, -13f), V(14.8f, Y + 0.48f, -11.6f), 0.08f, 0.08f, 8);
            Treillis(mb, JA, V(-12f, Y, -12f), V(-12f, Y + 10.4f, -12f), 1.3f, 0.14f); Tube(mb, AC, V(-12f, Y + 10.4f, -12f), V(-12f, Y + 10.9f, -12f), 1.05f, 1.05f, 20, 2f, true); B(mb, JA, -10.9f, Y + 12f, -13.1f, 1.7f, 2f, 1.6f); B(mb, VI, -10.03f, Y + 12.3f, -13.1f, 0.05f, 1.1f, 1.4f); B(mb, VI, -10.8f, Y + 12.3f, -13.92f, 1.3f, 1f, 0.05f); B(mb, RI, -13.9f, Y + 11.8f, -12f, 2.2f, 1.6f, 1.8f);
            {
                Vector3 p = V(-11.6f, Y + 11.4f, -11.7f), b = V(3.6f, Y + 17.6f, -10.6f), tete = V(-12.6f, Y + 15.4f, -11.9f); Treillis(mb, JA, p, b, 0.8f, 0.09f); foreach (float e in new[] { -0.5f, 0.5f }) { Barre(mb, JA, V(-11.4f, Y + 10.9f, -12f + e), tete, 0.14f); Barre(mb, JA, V(-13.6f, Y + 11f, -12f + e), tete, 0.1f); Fil(mb, AC, tete, Vector3.Lerp(p, b, 0.95f) + Vector3.forward * e * 0.5f, 0.04f); Fil(mb, AC, tete, Vector3.Lerp(p, b, 0.55f) + Vector3.forward * e * 0.5f, 0.035f); }
                Vector3 h = b + Vector3.down * 6.4f; foreach (float e in new[] { -0.08f, 0.08f }) Fil(mb, NO, b + V(e, -0.3f, 0f), h + V(e, 0f, 0f), 0.03f); B(mb, JA, h.x, h.y - 0.25f, h.z, 0.34f, 0.55f, 0.24f); for (int i = 0; i < 5; i++) { float a = -0.4f + i * 0.9f, c = -0.4f + (i + 1) * 0.9f; Barre(mb, AC, h + V(Mathf.Sin(a) * 0.2f, -0.75f - Mathf.Cos(a) * -0.2f, 0f), h + V(Mathf.Sin(c) * 0.2f, -0.75f - Mathf.Cos(c) * -0.2f, 0f), 0.07f); } Tube(mb, RO, b, b + Vector3.up * 0.5f, 0.08f, 0.08f, 8, 1f, true);
            }

            // ---- pont supérieur : derrick à l'angle nord-ouest, poste de contrôle, marquage d'hélisurface
            if (!petite)
            {
                Vector3 c = V(-1.6f, Y2, 12f); const float H = 21f; Vector3 K(int k, float y) { float e = Mathf.Lerp(2.1f, 0.6f, y / H); k &= 3; return c + V(k == 0 || k == 3 ? -e : e, y, k < 2 ? -e : e); }
                for (int k = 0; k < 4; k++) { Barre(mb, RO, K(k, 0f), K(k, H), 0.2f); Barre(d, 0, K(k, 0f), K(k, 5f), 0.24f); B(mb, AC, K(k, 0f).x, Y2 + 0.06f, K(k, 0f).z, 0.6f, 0.12f, 0.6f); }
                for (int i = 0; i < 7; i++) { float y0 = H * i / 7f, y1 = H * (i + 1) / 7f; for (int k = 0; k < 4; k++) { if (i > 0 || k == 2) { Barre(mb, i % 2 == 0 ? RO : BL, K(k, y0), K(k + 1, y1), 0.09f); Barre(mb, i % 2 == 0 ? RO : BL, K(k + 1, y0), K(k, y1), 0.09f); } Barre(mb, RO, K(k, y1), K(k + 1, y1), 0.12f); } }
                B(mb, AC, c.x, Y2 + H + 0.1f, c.z, 1.7f, 0.2f, 1.7f); Lisses(mb, null, JA, c + V(-0.85f, H + 0.2f, -0.85f), c + V(0.85f, H + 0.2f, -0.85f), 0.8f, 0.9f); Lisses(mb, null, JA, c + V(-0.85f, H + 0.2f, 0.85f), c + V(0.85f, H + 0.2f, 0.85f), 0.8f, 0.9f); Tube(mb, AC, c + V(-0.6f, H - 0.4f, 0f), c + V(0.6f, H - 0.4f, 0f), 0.4f, 0.4f, 14, 1f, true);
                foreach (float e in new[] { -0.25f, 0f, 0.25f }) Fil(mb, NO, c + V(e, H - 0.5f, 0f), c + V(e * 0.6f, 9.2f, 0f), 0.03f); B(mb, JA, c.x, Y2 + 8.6f, c.z, 0.8f, 1.3f, 0.6f); Tube(mb, RI, c + Vector3.up * 0.1f, c + Vector3.up * 8f, 0.09f, 0.09f, 9); Tube(mb, RO, c + Vector3.up * 0f, c + Vector3.up * 0.9f, 0.42f, 0.42f, 16, 2f, true); B(d, 0, c.x, Y2 + 0.45f, c.z, 0.8f, 0.9f, 0.8f); for (int i = 0; i < 7; i++) Tube(mb, RI, c + V(1.2f + 0.1f * (i % 4), 0f, 1.2f + 0.13f * (i / 4)), c + V(0.95f, 9.5f, 0.9f), 0.05f, 0.05f, 6);
            }
            else
            {
                // petite plateforme : mât de communication à la place du derrick
                Vector3 c = V(-1.8f, Y2, 12.6f); Treillis(mb, BL, c, c + Vector3.up * 11f, 0.7f, 0.08f); B(d, 0, c.x, Y2 + 2f, c.z, 0.8f, 4f, 0.8f); Soucoupe(mb, c + V(0.55f, 7f, 0f), V(1f, 0.1f, 0.4f), 0.8f); Soucoupe(mb, c + V(0f, 8.8f, -0.5f), V(-0.2f, 0.05f, -1f), 0.6f); Barre(mb, AC, c + Vector3.up * 11f, c + Vector3.up * 14f, 0.05f);
            }
            {
                float x = 11f, z = -2.2f; B(mb, BL, x, Y2 + 0.5f, z, 6.4f, 1f, 4f); B(mb, VI, x, Y2 + 1.5f, z, 6.25f, 1f, 3.85f); B(mb, BL, x, Y2 + 2.25f, z, 6.4f, 0.5f, 4f); B(mb, AC, x, Y2 + 2.56f, z, 6.8f, 0.12f, 4.4f); for (int k = 0; k <= 5; k++) foreach (float e in new[] { -1.97f, 1.97f }) B(mb, BL, x - 3.12f + 1.248f * k, Y2 + 1.5f, z + e, 0.12f, 1.02f, 0.08f); B(d, 0, x, Y2 + 1.3f, z, 6.4f, 2.6f, 4f); B(mb, RO, x - 1.9f, Y2 + 1.05f, z + 2.02f, 0.9f, 2.05f, 0.05f);
                for (int k = 0; k < 3; k++) Tube(mb, AC, V(x - 2f + k * 1.1f, Y2 + 2.6f, z - 1f), V(x - 2f + k * 1.1f, Y2 + 4.6f + k * 0.7f, z - 1f), 0.035f, 0.02f, 6); Soucoupe(mb, V(x + 2.1f, Y2 + 3.4f, z), V(0.5f, 0.6f, -0.6f), 0.7f); Barre(mb, AC, V(x + 2.1f, Y2 + 2.6f, z), V(x + 2.1f, Y2 + 3.4f, z), 0.1f);
            }
            for (int k = 0; k < 28; k++) { float a = k * 360f / 28f; Quaternion q = Quaternion.Euler(0f, a, 0f); Bloc(mb, JA, V(7.2f, Y2 + 0.012f, 6.4f) + q * V(0f, 0f, 4.4f), V(0.8f, 0.012f, 0.26f), q); } foreach (float x in new[] { -0.9f, 0.9f }) B(mb, BL, 7.2f + x, Y2 + 0.012f, 6.4f, 0.42f, 0.012f, 3.2f); B(mb, BL, 7.2f, Y2 + 0.012f, 6.4f, 1.5f, 0.012f, 0.42f);
            Fini("Superstructure", mb, d, g, o, Quaternion.identity);
            foreach (var (id, x, y, z, r) in new[] { ("Barrel_01", -6.4f, Y, 13.6f, 0f), ("Barrel_02", -5.7f, Y, 14f, 60f), ("propane_tank", -13.8f, Y, 9.9f, 0f), ("industrial_pastic_container", 13.4f, Y, -8.9f, 0f), ("plastic_crate_02", -14f, Y, -8f, 12f), ("hand_truck", -10.6f, Y, 11f, 200f), ("Barrel_01", 13.9f, Y2, 13.8f, 0f), ("metal_trash_can", 6.8f, Y2, -0.2f, 0f) }) if (PropLibrary.Has(id)) { Vector3 v = Encombrement(id), w = o + V(x, y, z); bool libre = true; foreach (var (c, l) in s.libres) if ((c - new Vector2(w.x, w.z)).magnitude < l * 0.6f + 0.3f) libre = false; if (libre && Vide(w, V(v.x, v.z, v.y), r)) PropLibrary.SpawnNative(id, w + Vector3.up * 0.01f, r + Avant(id), g, true, Hide); }
            ParticleSystem f = Gore.Fire(g, Vector3.zero) as ParticleSystem; if (f != null) { f.transform.position = o + V(13f, Y + 21.7f, -13f); f.transform.localScale = Vector3.one * 3.6f; }
            Eclairer(o + V(13f, Y + 22.4f, -13f), 6500f, 34f, g); foreach (var (x, y, z) in new[] { (-6f, Y + 3.9f, -1.2f), (8.6f, Y + 3.3f, 10.3f), (-13.6f, Y + 4.6f, 10.6f), (3f, Y2 + 2.5f, 0.2f) }) Eclairer(o + V(x, y, z), 900f, 14f, g);
        }

        // ============================================================ STATION D'ÉPURATION
        void Epuration2(Site s)
        {
            List<Transform> bassins = Nommes(s.g, "Bassin"); Material eau = null; foreach (Transform t in Nommes(s.g, "Eau")) { if (t.TryGetComponent(out MeshRenderer r)) eau = r.sharedMaterial; Eteindre(t); }
            foreach (Transform t in bassins) { Effacer(t); s.pris.Add((new Vector2(t.position.x, t.position.z), 0f, 14.2f, 14.2f)); } Physics.SyncTransforms();
            for (int i = 0; i < bassins.Count; i++) Clarificateur(s, bassins[i].position, eau, i);
            // conduites entre bassins voisins, là où la route et les murs les laissent passer
            for (int i = 0; i < bassins.Count; i++) for (int k = i + 1; k < bassins.Count; k++) Conduite(s, bassins[i].position, bassins[k].position, i + k);
            float R = s.p.radius;
            if (Loger(s, 15f, 8.4f, 3.6f, R * 0.5f, R * 0.2f, out Cadre a, loin: 50f)) BassinAeration(s, a, eau);
            for (int i = 0; i < 2; i++) if (Loger(s, 7f, 4.2f, 2.6f, (i == 0 ? -0.35f : 0.2f) * R, (i == 0 ? -0.3f : -0.55f) * R, out Cadre c, loin: 40f)) Pompes(s, c);
            for (int i = 0; i < 4; i++) { float t = i * 90f + 45f; if (Loger(s, 1f, 1f, 6f, Mathf.Sin(t * Mathf.Deg2Rad) * R * 0.5f, Mathf.Cos(t * Mathf.Deg2Rad) * R * 0.5f, out Cadre m, loin: 14f)) MatProjecteur(m.o, m.lacet, 6f, s.g, VE); }
            if (Loger(s, 4.2f, 3f, 1.6f, R * 0.3f, R * 0.6f, out Cadre dp, loin: 40f)) Depot(s, dp, 1);
        }

        void Disque(Site s, Vector3 c, float r, Material m, string nom) { var mb = new MeshBuilder(1); for (int k = 0; k < 24; k++) { Vector3 P(float a) => new Vector3(Mathf.Cos(a * Mathf.PI / 12f) * r, 0f, Mathf.Sin(a * Mathf.PI / 12f) * r); mb.Quad(0, Vector3.zero, P(k), P(k + 0.5f), P(k + 1), Vector3.up); } Forme(nom, mb, s.g, c, Quaternion.identity, new[] { m != null ? m : palette[VI] }); }

        /// Clarificateur : cuve annulaire de béton, eau sale en contrebas, lame déversante, fût central, pont racleur praticable et escalier.
        void Clarificateur(Site s, Vector3 b, Material eau, int n)
        {
            Vector3 p = new Vector3(b.x, HeightAt(b.x, b.z), b.z); const float R = 7f, Ri = 6.62f, H = 1.6f, He = 1.02f; const int N = 40; var mb = Dessin(); var d = Dur();
            Vector3 C(float a, float r, float y) => new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, y, Mathf.Cos(a * Mathf.Deg2Rad) * r);
            for (int k = 0; k < N; k++)
            {
                float a = k * 360f / N, e = (k + 1) * 360f / N; Vector3 na = C(a, 1f, 0f), ne = C(e, 1f, 0f); float u0 = a * Mathf.Deg2Rad * R / 3f, u1 = e * Mathf.Deg2Rad * R / 3f;
                Lisse(mb, BE, C(a, R, -0.9f), C(e, R, -0.9f), C(e, R, H), C(a, R, H), na, ne, ne, na, new Vector2(u0, -0.3f), new Vector2(u1, -0.3f), new Vector2(u1, H / 3f), new Vector2(u0, H / 3f));
                Lisse(mb, BE, C(a, Ri, 0f), C(e, Ri, 0f), C(e, Ri, H), C(a, Ri, H), -na, -ne, -ne, -na, new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, H / 3f), new Vector2(u0, H / 3f));
                Lisse(mb, TE, C(a, Ri - 0.012f, He - 0.1f), C(e, Ri - 0.012f, He - 0.1f), C(e, Ri - 0.012f, He + 0.2f), C(a, Ri - 0.012f, He + 0.13f), -na, -ne, -ne, -na, new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 0.2f), new Vector2(u0, 0.2f));
                mb.Quad(BE, C(a, Ri - 0.06f, H + 0.05f), C(e, Ri - 0.06f, H + 0.05f), C(e, R + 0.06f, H + 0.05f), C(a, R + 0.06f, H + 0.05f), Vector3.up, new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 0.16f), new Vector2(u0, 0.16f)); foreach (var (r, f) in new[] { (R + 0.06f, 1f), (Ri - 0.06f, -1f) }) Lisse(mb, BE, C(a, r, H - 0.1f), C(e, r, H - 0.1f), C(e, r, H + 0.05f), C(a, r, H + 0.05f), na * f, ne * f, ne * f, na * f, new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 0.05f), new Vector2(u0, 0.05f));
                // goulotte et lame déversante crantée
                Barre(mb, TG, C(a, 6.05f, He + 0.07f), C(e, 6.05f, He + 0.07f), 0.035f); Bloc(mb, TG, (C(a, 6.05f, He + 0.02f) + C(e, 6.05f, He + 0.02f)) / 2f, new Vector3(0.6f, 0.14f, 0.02f), Quaternion.Euler(0f, (a + e) / 2f, 0f)); if (k % 5 == 0) Barre(mb, RI, C(a, 6.05f, He + 0.02f), C(a, Ri, He + 0.02f), 0.05f);
                Bloc(d, 0, (C(a, 6.81f, 0.4f) + C(e, 6.81f, 0.4f)) / 2f, new Vector3(1.12f, 2.5f, 0.42f), Quaternion.Euler(0f, (a + e) / 2f, 0f));
            }
            // fond juste sous l'eau : on patauge et on ressort d'un saut
            for (int k = 0; k < 12; k++) d.Quad(0, new Vector3(0f, He - 0.14f, 0f), C(k * 30f, 6.7f, He - 0.14f), C(k * 30f + 15f, 6.7f, He - 0.14f), C(k * 30f + 30f, 6.7f, He - 0.14f), Vector3.up);
            Disque(s, p + Vector3.up * He, 6.6f, eau, "Eau sale");
            for (int k = 0; k < 9; k++) { float a = Hach(k, n + 1f) * 360f, r = 2f + 3.4f * Hach(n + 2f, k), t = 0.35f + 0.8f * Hach(k + 3f, n); Vector3 c = C(a, r, He + 0.006f); for (int i = 0; i < 7; i++) { Vector3 P(float j) { float q = j * Mathf.PI * 2f / 7f, rr = t * (0.65f + 0.35f * Mathf.Sin((j % 7) * 5f + k)); return c + new Vector3(Mathf.Cos(q) * rr * 1.5f, 0f, Mathf.Sin(q) * rr); } mb.Quad(k % 3 == 0 ? SA : TE, c, P(i), (P(i) + P(i + 1)) / 2f, P(i + 1), Vector3.up); } }
            // escalier : le côté où la place est libre jusqu'au sol
            float az = 0f; bool monte = false; for (int k = 0; k < 24 && !monte; k++) { az = (Hach(n, 5f) * 360f + k * 15f) % 360f; Vector3 v = p + C(az, R + 1.55f, 0f); monte = LibrePetit(s, v, 1.5f, 2.6f, az, p); }
            Vector3 dir = C(az, 1f, 0f); Quaternion Q = Quaternion.Euler(0f, az, 0f); Vector3 W(float x, float y, float z) => Q * new Vector3(x, y, z); const float yp = H + 0.42f;
            // pont : deux longerons, caillebotis, garde-corps, du fût central à la margelle
            Tube(mb, BE, new Vector3(0f, 0f, 0f), new Vector3(0f, He + 0.35f, 0f), 0.95f, 0.95f, 20, 2f, true); Tube(mb, RI, new Vector3(0f, He + 0.3f, 0f), new Vector3(0f, yp + 0.05f, 0f), 0.42f, 0.42f, 16, 2f, true); Tube(mb, TG, new Vector3(0f, He - 0.2f, 0f), new Vector3(0f, He + 0.42f, 0f), 1.5f, 1.5f, 24); Bloc(d, 0, new Vector3(0f, yp / 2f, 0f), new Vector3(1.5f, yp - 0.05f, 1.5f), Q);
            foreach (float x in new[] { -0.55f, 0.55f }) { Bloc(mb, VE, W(x, yp - 0.13f, 3.2f), new Vector3(0.09f, 0.26f, 7.8f), Q); Lisses(mb, d, JA, W(x, yp, -0.65f), W(x, yp, 7.05f), 1.3f); } Lisses(mb, d, JA, W(-0.55f, yp, -0.68f), W(0.55f, yp, -0.68f)); if (!monte) Lisses(mb, d, JA, W(-0.55f, yp, 7.05f), W(0.55f, yp, 7.05f));
            Bloc(mb, AC, W(0f, yp - 0.02f, 3.2f), new Vector3(1.05f, 0.05f, 7.8f), Q); Bloc(d, 0, W(0f, yp - 0.06f, 3.2f), new Vector3(1.1f, 0.12f, 7.8f), Q); for (int k = 0; k < 20; k++) Bloc(mb, NO, W(0f, yp + 0.008f, -0.5f + k * 0.39f), new Vector3(0.98f, 0.006f, 0.04f), Q);
            Bloc(mb, VE, W(0f, yp + 0.4f, -0.25f), new Vector3(0.55f, 0.6f, 0.5f), Q); Tube(mb, TG, W(0f, yp + 0.7f, -0.25f), W(0f, yp + 1.05f, -0.25f), 0.16f, 0.16f, 14, 1f, true); Bloc(d, 0, W(0f, yp + 0.5f, -0.25f), new Vector3(0.6f, 1f, 0.55f), Q); foreach (float x in new[] { -0.75f, 0.75f }) { Tube(mb, NO, W(x - 0.08f, H + 0.24f, 6.8f), W(x + 0.08f, H + 0.24f, 6.8f), 0.19f, 0.19f, 14, 1f, true); Bloc(mb, VE, W(x * 0.85f, H + 0.3f, 6.8f), new Vector3(0.12f, 0.3f, 0.5f), Q); }
            // racleurs : bras plongeants et lame de surface
            for (int k = 1; k < 5; k++) { Barre(mb, RI, W(0.55f, yp - 0.2f, 1.1f * k + 0.8f), W(1.1f, He - 0.1f, 1.1f * k + 0.8f), 0.07f); } Bloc(mb, RI, W(1.1f, He + 0.02f, 3.6f), new Vector3(0.05f, 0.26f, 4.8f), Q); foreach (float z in new[] { -2f, -4f }) { Barre(mb, RI, W(0f, yp - 0.2f, -0.6f), W(0f, He + 0.1f, z), 0.07f); } Bloc(mb, RI, W(0f, He + 0.02f, -3.3f), new Vector3(0.05f, 0.24f, 4.2f), Q);
            if (monte)
            {
                Vector3 pied = p + W(0f, 0f, R + 2.6f); float y0 = HeightAt(pied.x, pied.z) - p.y; const float z1 = R + 0.1f, z0 = R + 2.75f; int m = Mathf.CeilToInt((yp - y0) / 0.19f);
                for (int k = 0; k < m; k++) Bloc(mb, AC, W(0f, y0 + (yp - y0) * (k + 1f) / m - 0.03f, Mathf.Lerp(z0, z1, (k + 0.5f) / m)), new Vector3(1f, 0.05f, 0.3f), Q);
                foreach (float x in new[] { -0.53f, 0.53f }) { Barre(mb, VE, W(x, y0 - 0.1f, z0), W(x, yp - 0.12f, z1), 0.12f); foreach (float h in new[] { 0.55f, 1.05f }) Barre(mb, JA, W(x, y0 + h, z0), W(x, yp + h, z1), 0.05f); for (int k = 0; k < 3; k++) { Vector3 v = Vector3.Lerp(W(x, y0, z0), W(x, yp, z1), k / 2f); Barre(mb, JA, v, v + Vector3.up * 1.05f, 0.05f); } Vector3 e0 = W(x, y0 + 0.5f, z0), e1 = W(x, yp + 0.5f, z1); Bloc(d, 0, (e0 + e1) / 2f, new Vector3(0.06f, 0.9f, (e1 - e0).magnitude), Quaternion.LookRotation(e1 - e0)); }
                Vector3 a0 = W(0f, y0 - 0.1f, z0 + 0.1f), a1 = W(0f, yp - 0.1f, z1); Bloc(d, 0, (a0 + a1) / 2f, new Vector3(1.05f, 0.2f, (a1 - a0).magnitude), Quaternion.LookRotation(a1 - a0)); s.pris.Add((new Vector2(p.x + dir.x * (R + 1.4f), p.z + dir.z * (R + 1.4f)), az, 1.6f, 3f));
            }
            Fini("Clarificateur", mb, d, s.g, p, Quaternion.identity); Eclairer(p + W(0f, yp + 1.9f, 0f), 700f, 12f, s.g);
        }

        /// Petite emprise accolée à un ouvrage déjà réservé (escalier de bassin) : tout le reste compte.
        bool LibrePetit(Site s, Vector3 v, float l, float p, float lacet, Vector3 sauf)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f); var c = new Vector2(v.x, v.z);
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) { Vector3 w = v + q * new Vector3(i * l / 2f, 0f, k * p / 2f); if (RoadDistAt(w.x, w.z) < 4.6f || HeightAt(w.x, w.z) < 0.9f || Mathf.Abs(HeightAt(w.x, w.z) - HeightAt(sauf.x, sauf.z)) > 0.7f) return false; }
            foreach (var (o, r) in s.libres) if ((o - c).magnitude < r + 0.9f) return false; foreach (var o in s.pris) if ((o.c - new Vector2(sauf.x, sauf.z)).sqrMagnitude > 0.1f && Croise(c, lacet, l, p, o.c, o.lacet, o.l, o.d)) return false;
            return Vide(new Vector3(v.x, HeightAt(v.x, v.z), v.z), new Vector3(l, 2.4f, p), lacet);
        }

        /// Deux conduites sur berceaux entre deux bassins, avec brides et vanne.
        void Conduite(Site s, Vector3 a, Vector3 b, int n)
        {
            a.y = b.y = 0f; Vector3 e = b - a; float L = e.magnitude; if (L > 30f || L < 16.5f) return; e /= L; float l = L - 14.6f, lacet = Quaternion.LookRotation(e).eulerAngles.y; Vector3 m = (a + b) / 2f; m.y = HeightAt(m.x, m.z); if (l < 1.5f) return;
            for (float t = 7.4f; t < L - 7.4f; t += 1f) { Vector3 v = a + e * t; if (RoadDistAt(v.x, v.z) < 4.8f || Mathf.Abs(HeightAt(v.x, v.z) - m.y) > 0.45f) return; }
            foreach (var (o, r) in s.libres) { Vector3 v = Quaternion.Inverse(Quaternion.Euler(0f, lacet, 0f)) * new Vector3(o.x - m.x, 0f, o.y - m.z); if (Mathf.Abs(v.x) < r * 0.8f + 0.5f && Mathf.Abs(v.z) < l / 2f + r * 0.8f) return; }
            foreach (var o in s.pris) if (o.l < 14f && Croise(new Vector2(m.x, m.z), lacet, 1.1f, l, o.c, o.lacet, o.l, o.d)) return; if (!Vide(m, new Vector3(1.1f, 1.2f, l - 0.4f), lacet)) return;
            var c = new Cadre(this, m, lacet); var mb = Dessin(); var d = Dur(); float f = l / 2f + 0.55f;
            foreach (var (x, r, k) in new[] { (-0.26f, 0.2f, VE), (0.26f, 0.14f, n % 2 == 0 ? RI : TG) }) { Tube(mb, k, new Vector3(x, 0.55f, -f), new Vector3(x, 0.55f, f), r, r, 14); for (float z = -l / 2f + 0.1f; z <= l / 2f; z += 1.9f) Tube(mb, k, new Vector3(x, 0.55f, z), new Vector3(x, 0.55f, z + 0.08f), r + 0.07f, r + 0.07f, 14, 1f, true); foreach (float z in new[] { -f, f }) Tube(mb, NO, new Vector3(x, 0.55f, z * 0.97f), new Vector3(x, 0.55f, z), r + 0.1f, r + 0.1f, 14, 1f, true); }
            for (float z = -l / 2f + 0.6f; z < l / 2f; z += 2.4f) B(mb, BE, 0f, c.Sol(0f, z) + 0.08f, z, 1f, 0.6f, 0.25f); Tube(mb, AC, new Vector3(-0.26f, 0.7f, 0f), new Vector3(-0.26f, 1.05f, 0f), 0.03f, 0.03f, 7); Tube(mb, RO, new Vector3(-0.26f, 1.05f, 0f), new Vector3(-0.26f, 1.09f, 0f), 0.24f, 0.24f, 16, 1f, true); B(d, 0, 0f, 0.4f, 0f, 1f, 0.8f, l);
            Fini("Conduites", mb, d, s.g, m, c.R); s.pris.Add((new Vector2(m.x, m.z), lacet, 1.2f, l));
        }

        /// Bassin d'aération rectangulaire à deux chenaux, passerelle centrale, aérateurs, escalier.
        void BassinAeration(Site s, Cadre c, Material eau)
        {
            var mb = Dessin(); var d = Dur(); const float L = 12.4f, P = 7.6f, H = 1.7f, He = 1.15f, e = 0.3f, ox = 1.2f; float y = c.Sol(ox, 0f); Vector3 V(float x, float h, float z) => new Vector3(ox + x, y + h, z);
            void M(float x, float z, float l, float p) { B(mb, BE, ox + x, y + H / 2f - 0.4f, z, l, H + 0.8f, p, 3f); B(mb, BE, ox + x, y + H + 0.03f, z, l + 0.1f, 0.08f, p + 0.1f, 3f); B(d, 0, ox + x, y + H / 2f - 0.4f, z, l, H + 0.94f, p); }
            M(0f, -P / 2f, L, e); M(0f, P / 2f, L, e); M(-L / 2f, 0f, e, P); M(L / 2f, 0f, e, P); M(0f, 0f, L, 1f);
            foreach (float z in new[] { -2.08f, 2.08f }) { var q = new MeshBuilder(1); q.Quad(0, new Vector3(-L / 2f + 0.1f, 0f, -1.62f), new Vector3(L / 2f - 0.1f, 0f, -1.62f), new Vector3(L / 2f - 0.1f, 0f, 1.62f), new Vector3(-L / 2f + 0.1f, 0f, 1.62f), Vector3.up, Vector2.zero, new Vector2(4f, 0f), new Vector2(4f, 1f), new Vector2(0f, 1f)); Forme("Eau sale", q, s.g, c.V(ox, y + He, z), c.R, new[] { eau != null ? eau : palette[VI] }); B(d, 0, ox, y + He - 0.2f, z, L, 0.12f, 3.2f); foreach (float f in new[] { -1.6f, 1.6f }) B(mb, TE, ox, y + He + 0.03f, z + f, L - 0.3f, 0.2f, 0.02f); foreach (float x in new[] { -3.4f, 0.4f, 4f }) { Tube(mb, SA, V(x, He, z), V(x, He + 0.02f, z), 1.15f, 0.5f, 18, 2f, true); Tube(mb, BL, V(x, He, z), V(x, He + 0.5f, z), 0.42f, 0.34f, 16); Tube(mb, VE, V(x, He + 0.5f, z), V(x, He + 1.1f, z), 0.24f, 0.24f, 14, 1f, true); Barre(mb, AC, V(x, He + 0.45f, z - 1.65f), V(x, He + 0.45f, z + 1.65f), 0.09f); } }
            foreach (float z in new[] { -0.46f, 0.46f }) Lisses(mb, d, JA, V(-L / 2f + 0.4f, H + 0.06f, z), V(L / 2f, H + 0.06f, z)); Lisses(mb, d, JA, V(L / 2f, H + 0.06f, -0.46f), V(L / 2f, H + 0.06f, 0.46f));
            // escalier au bout de la passerelle
            { const int N = 9; float x0 = -L / 2f - 2.2f, x1 = -L / 2f - 0.1f; for (int k = 0; k < N; k++) B(mb, AC, ox + Mathf.Lerp(x0, x1, (k + 0.5f) / N), y + H * (k + 1f) / N, 0f, 0.28f, 0.05f, 0.95f); foreach (float z in new[] { -0.5f, 0.5f }) { Barre(mb, VE, V(x0, 0f, z), V(x1, H - 0.05f, z), 0.11f); foreach (float h in new[] { 0.55f, 1.05f }) Barre(mb, JA, V(x0, h, z), V(x1 + 0.4f, H + h, z), 0.05f); foreach (float t in new[] { 0f, 0.5f, 1f }) Barre(mb, JA, V(Mathf.Lerp(x0, x1, t), H * t, z), V(Mathf.Lerp(x0, x1, t), H * t + 1.05f, z), 0.05f); } Vector3 a = V(x0 - 0.1f, -0.08f, 0f), b = V(x1, H - 0.02f, 0f); Bloc(d, 0, (a + b) / 2f, new Vector3(1f, 0.18f, (b - a).magnitude), Quaternion.LookRotation(b - a)); }
            // vannes murales et conduite d'air
            foreach (float x in new[] { -4.5f, 4.5f }) { Tube(mb, VE, V(x, 0.45f, -P / 2f - 0.55f), V(x, 0.45f, -P / 2f), 0.22f, 0.22f, 14, 1f, true); Tube(mb, RO, V(x, 1.2f, -P / 2f - 0.3f), V(x, 1.24f, -P / 2f - 0.3f), 0.22f, 0.22f, 16, 1f, true); Tube(mb, AC, V(x, 0.5f, -P / 2f - 0.3f), V(x, 1.2f, -P / 2f - 0.3f), 0.03f, 0.03f, 7); } Tube(mb, TG, V(-L / 2f + 0.3f, H + 0.2f, 0.62f), V(L / 2f - 0.3f, H + 0.2f, 0.62f), 0.1f, 0.1f, 10, 2f, true); foreach (float x in new[] { -3.4f, 0.4f, 4f }) Tube(mb, TG, V(x, H + 0.2f, 0.62f), V(x, He, 1.3f), 0.06f, 0.06f, 8);
            Fini("Bassin d'aération", mb, d, s.g, c.o, c.R); Eclairer(c.V(ox, y + 3.4f, 0f), 900f, 14f, s.g);
        }

        /// Groupe de pompage : deux motopompes sur dalle, collecteurs, vannes, armoire, auvent.
        void Pompes(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f) + 0.12f; B(mb, BE, 0f, y - 0.4f, 0f, 6.8f, 0.8f, 4f, 3f); B(d, 0, 0f, y - 0.4f, 0f, 6.8f, 0.8f, 4f);
            foreach (float x in new[] { -1.7f, 0.9f })
            {
                B(mb, NO, x, y + 0.1f, 0f, 1f, 0.2f, 2.2f); Tube(mb, VE, new Vector3(x, y + 0.55f, -0.95f), new Vector3(x, y + 0.55f, 0.1f), 0.32f, 0.32f, 18, 1f, true); for (int k = 0; k < 6; k++) Tube(mb, VE, new Vector3(x, y + 0.55f, -0.85f + 0.15f * k), new Vector3(x, y + 0.55f, -0.82f + 0.15f * k), 0.36f, 0.36f, 18, 1f, true); Tube(mb, AC, new Vector3(x, y + 0.55f, 0.1f), new Vector3(x, y + 0.55f, 0.4f), 0.07f, 0.07f, 8); Tube(mb, RI, new Vector3(x, y + 0.55f, 0.4f), new Vector3(x, y + 0.55f, 0.75f), 0.42f, 0.42f, 18, 1f, true);
                Tube(mb, VE, new Vector3(x, y + 0.55f, 0.75f), new Vector3(x, y + 0.55f, 1.55f), 0.16f, 0.16f, 12); Tube(mb, VE, new Vector3(x + 0.3f, y + 0.6f, 0.58f), new Vector3(x + 0.3f, y + 1.85f, 0.58f), 0.13f, 0.13f, 12); Tube(mb, AC, new Vector3(x + 0.3f, y + 1.2f, 0.58f), new Vector3(x + 0.3f, y + 1.2f, 0.95f), 0.03f, 0.03f, 6); Tube(mb, RO, new Vector3(x + 0.3f, y + 1.2f, 0.95f), new Vector3(x + 0.3f, y + 1.2f, 0.99f), 0.2f, 0.2f, 14, 1f, true); B(d, 0, x, y + 0.5f, 0.1f, 1f, 1f, 2.4f);
            }
            Tube(mb, VE, new Vector3(-3.3f, y + 0.55f, 1.55f), new Vector3(3.3f, y + 0.55f, 1.55f), 0.22f, 0.22f, 16, 2f, true); Tube(mb, VE, new Vector3(-3.3f, y + 1.85f, 0.58f), new Vector3(3.3f, y + 1.85f, 0.58f), 0.17f, 0.17f, 14, 2f, true); foreach (float x in new[] { -3f, 2.9f }) { B(mb, BE, x, y + 0.15f, 1.55f, 0.3f, 0.5f, 0.6f); B(mb, AC, x, y + 0.85f, 0.58f, 0.1f, 1.7f, 0.1f); } B(d, 0, 0f, y + 0.4f, 1.55f, 6.6f, 0.8f, 0.5f);
            B(mb, TG, 2.7f, y + 0.85f, -1.2f, 0.9f, 1.6f, 0.45f); B(mb, NO, 2.7f, y + 0.85f, -0.965f, 0.02f, 1.4f, 0.02f); foreach (float e in new[] { -0.2f, 0f, 0.2f }) B(mb, e < 0f ? RO : JA, 2.7f + e, y + 1.4f, -0.965f, 0.06f, 0.06f, 0.03f); B(d, 0, 2.7f, y + 0.85f, -1.2f, 0.9f, 1.7f, 0.45f);
            foreach (float x in new[] { -3.2f, 3.25f }) foreach (float z in new[] { -1.8f, 1.85f }) { B(mb, AC, x, y + (z < 0f ? 1.2f : 1.4f), z, 0.1f, z < 0f ? 2.4f : 2.8f, 0.1f); B(d, 0, x, y + 1.3f, z, 0.1f, 2.6f, 0.1f); } Bloc(mb, TV, new Vector3(0f, y + 2.63f, 0f), new Vector3(7f, 0.05f, 4.5f), Quaternion.Euler(-6.2f, 0f, 0f)); foreach (float z in new[] { -1.8f, 1.85f }) Barre(mb, AC, new Vector3(-3.3f, y + 2.57f + z * 0.108f, z), new Vector3(3.3f, y + 2.57f + z * 0.108f, z), 0.09f);
            Fini("Groupe de pompage", mb, d, s.g, c.o, c.R); Eclairer(c.V(0f, y + 2.35f, 0f), 500f, 9f, s.g);
        }

        // ============================================================ GARE DE TRIAGE
        void Triage2(Site s)
        {
            Transform rail = Nommes(s.g, "Rail").Find(t => true); if (rail == null) return;
            Vector3 o = s.p.position; o.y = HeightAt(o.x, o.z); var c = new Cadre(this, o, rail.eulerAngles.y); float[] voies = { -16f, -9f, -2f, 5f, 12f };
            foreach (Transform t in Nommes(s.g, "Rail")) Eteindre(t); int nw = 0; foreach (Transform t in Nommes(s.g, "Wagon")) Wagon(s, t, nw++); Physics.SyncTransforms();
            Voies(s, c, voies);
            // quais entre les voies, coupés par la route ; une marquise sur le plus long
            Quais(s, c, 8.5f, true); Quais(s, c, -5.5f, false); Physics.SyncTransforms();
            Catenaire(s, c, voies); Physics.SyncTransforms();
            int k = 0; foreach (var (x, z) in new[] { (-12.5f, 31f), (1.5f, -33f), (-12.5f, -26f), (1.5f, 36f), (8.5f, 40f) })
            {
                Vector3 v = c.V(x, 0f, z); if (!Convient(s, v.x, v.z, 0.9f, 0.9f, 5f, c.lacet, 0.4f, 4.9f, 99f, out Vector3 q)) continue; Signal(s, q, c.lacet + (z > 0f ? 180f : 0f), k++); s.pris.Add((new Vector2(v.x, v.z), c.lacet, 1f, 1f));
            }
            Vector3 m = c.V(-2f, 0f, 0f); s.pris.Add((new Vector2(m.x, m.z), c.lacet, 33f, 98f)); Physics.SyncTransforms();
            // abords : dépôts, traverses et rails empilés, éclairage de la cour
            for (int i = 0; i < 2; i++) { Vector3 v = c.R * new Vector3(24f, 0f, i == 0 ? -18f : 14f); if (Loger(s, 4.2f, 3f, 1.6f, v.x, v.z, out Cadre dp, loin: 30f)) Depot(s, dp, i); }
            { Vector3 v = c.R * new Vector3(22f, 0f, -30f); if (Loger(s, 7.4f, 3.6f, 1.6f, v.x, v.z, out Cadre t, c.lacet + 90f, loin: 34f)) Traverses(s, t); }
            { Vector3 v = c.R * new Vector3(-23f, 0f, 12f); if (Loger(s, 5.6f, 3.9f, 3.3f, v.x, v.z, out Cadre t, loin: 34f)) Groupe(s, t); }
            foreach (var (x, z) in new[] { (19f, -34f), (18.5f, 34f), (-21f, -20f), (-21f, 26f) }) { Vector3 v = c.R * new Vector3(x, 0f, z); if (Loger(s, 1f, 1f, 9f, v.x, v.z, out Cadre l, c.lacet + (x > 0f ? 270f : 90f), 10f)) MatProjecteur(l.o, l.lacet, 9f, s.g, AC, 3600f); }
        }

        /// Plateforme de ballast, traverses et rails ; à la traversée de la route, la voie est noyée dans un platelage.
        void Voies(Site s, Cadre c, float[] voies)
        {
            var gr = new MeshBuilder(1); var mb = Dessin(); const float px = 2.35f, pz = 3.2f, x0 = -20f, z0 = -49.6f; const int nx = 15, nz = 31;
            Vector3 P(float x, float z, float h) => new Vector3(x, c.Sol(x, z) + h, z); bool Libre(float x, float z, float r) => c.Route(x, z) > r && c.Sol(x, z) + c.o.y > 0.9f;
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
                {
                    float x = x0 + i * px, z = z0 + k * pz; if (!Libre(x, z, 3.9f) || !Libre(x + px, z, 3.9f) || !Libre(x, z + pz, 3.9f) || !Libre(x + px, z + pz, 3.9f)) continue;
                    gr.Quad(0, P(x, z, 0.03f), P(x + px, z, 0.03f), P(x + px, z + pz, 0.03f), P(x, z + pz, 0.03f), Vector3.up, new Vector2(x, z) / 2f, new Vector2(x + px, z) / 2f, new Vector2(x + px, z + pz) / 2f, new Vector2(x, z + pz) / 2f);
                }
            foreach (float v in voies)
            {
                for (int k = 0; k < 48; k++)
                {
                    float z = -48f + 2f * k, w = z + 2f; bool ici = Libre(v, z, 4f) && Libre(v, w, 4f);
                    if (ici)
                    {
                        float[] ex = { -1.75f, -1.3f, 1.3f, 1.75f }, ey = { 0f, 0.1f, 0.1f, 0f }; for (int i = 0; i < 3; i++) { Vector3 n = new Vector3(i == 0 ? -0.25f : i == 2 ? 0.25f : 0f, 1f, 0f).normalized; gr.Quad(0, P(v + ex[i], z, ey[i]), P(v + ex[i + 1], z, ey[i + 1]), P(v + ex[i + 1], w, ey[i + 1]), P(v + ex[i], w, ey[i]), n, new Vector2(v + ex[i], z) / 2f, new Vector2(v + ex[i + 1], z) / 2f, new Vector2(v + ex[i + 1], w) / 2f, new Vector2(v + ex[i], w) / 2f); }
                        for (int i = 0; i < 3; i++) { float t = z + 0.33f + i * 0.667f; float j = Hach(v, t); if (j < 0.03f) continue; Bloc(mb, BO, P(v, t, 0.075f), new Vector3(2.35f, 0.12f, 0.23f), Quaternion.Euler(0f, (j - 0.5f) * 3f, 0f)); foreach (float e in new[] { -0.72f, 0.72f }) B(mb, RI, v + e, c.Sol(v, t) + 0.142f, t, 0.24f, 0.02f, 0.16f); }
                    }
                    else { foreach (var (e, l) in new[] { (0f, 1.2f), (-1.15f, 0.72f), (1.15f, 0.72f) }) Bloc(mb, BO, (P(v + e, z, 0.05f) + P(v + e, w, 0.05f)) / 2f, new Vector3(l, 0.1f, 1.97f), Quaternion.identity); }
                    foreach (float e in new[] { -0.72f, 0.72f }) { Vector3 a = P(v + e, z, 0f), b = P(v + e, w, 0f); Quaternion q = Quaternion.LookRotation(b - a); float l = (b - a).magnitude + 0.004f; Bloc(mb, RI, (a + b) / 2f + Vector3.up * 0.16f, new Vector3(0.14f, 0.025f, l), q); Bloc(mb, RI, (a + b) / 2f + Vector3.up * 0.2f, new Vector3(0.03f, 0.08f, l), q); Bloc(mb, AC, (a + b) / 2f + Vector3.up * 0.245f, new Vector3(0.07f, 0.035f, l), q); }
                }
                // butoirs aux deux bouts
                foreach (float f in new[] { -1f, 1f })
                {
                    float z = f * 46.9f; Vector3 w = c.V(v, c.Sol(v, z), z); if (c.Route(v, z) < 5f || !Vide(w, new Vector3(2.4f, 1.4f, 1.6f), c.lacet)) continue; var bu = Dessin(); foreach (float e in new[] { -0.72f, 0.72f }) { Barre(bu, RI, new Vector3(e, 0.2f, -1.1f), new Vector3(e, 1.15f, 0f), 0.13f); Barre(bu, RI, new Vector3(e, 0.2f, 0.7f), new Vector3(e, 1.15f, 0f), 0.13f); Barre(bu, RI, new Vector3(e, 0.2f, 0f), new Vector3(e, 1.3f, 0f), 0.13f); Tube(bu, AC, new Vector3(e, 1.05f, -0.12f), new Vector3(e, 1.05f, -0.42f), 0.07f, 0.07f, 9); Tube(bu, AC, new Vector3(e, 1.05f, -0.42f), new Vector3(e, 1.05f, -0.48f), 0.2f, 0.2f, 14, 1f, true); }
                    B(bu, BO, 0f, 1.05f, 0.02f, 2.5f, 0.32f, 0.26f); for (int k = 0; k < 6; k++) Bloc(bu, k % 2 == 0 ? RO : BL, new Vector3(-1.04f + 0.415f * k, 1.05f, -0.12f), new Vector3(0.415f, 0.3f, 0.012f), Quaternion.identity); B(bu, SA, 0f, 0.15f, 1.1f, 2.6f, 0.5f, 1.3f); Fin("Butoir", bu, s.g, w, Quaternion.Euler(0f, c.lacet + (f > 0f ? 0f : 180f), 0f));
                }
            }
            Forme("Ballast", gr, s.g, c.o, c.R, new[] { mGravier }); Fin("Voies", mb, s.g, c.o, c.R, false);
        }

        void Quais(Site s, Cadre c, float x, bool marquise)
        {
            const float W = 3.4f, H = 0.62f, pas = 2f; var libres = new List<float>();
            for (float z = -36f; z <= 36f; z += pas)
            {
                bool ok = true; foreach (float e in new[] { -W / 2f, 0f, W / 2f }) foreach (float f in new[] { 0f, pas }) if (c.Route(x + e, z + f) < 5f) ok = false; Vector3 v = c.Pose(x, z + pas / 2f); if (!ok || !Vide(v, new Vector3(W, 3.4f, pas), c.lacet)) continue;
                foreach (var (q, r) in s.libres) { Vector3 w = Quaternion.Inverse(c.R) * new Vector3(q.x - v.x, 0f, q.y - v.z); if (Mathf.Abs(w.x) < W / 2f + r && Mathf.Abs(w.z) < pas / 2f + r) ok = false; }
                if (ok) libres.Add(z);
            }
            // tronçons continus
            var tr = new List<(float a, float b)>(); foreach (float z in libres) if (tr.Count > 0 && Mathf.Abs(tr[tr.Count - 1].b - z) < 0.01f) tr[tr.Count - 1] = (tr[tr.Count - 1].a, z + pas); else tr.Add((z, z + pas));
            tr.Sort((p, q) => (q.b - q.a).CompareTo(p.b - p.a)); int n = 0;
            foreach (var (a, b) in tr)
            {
                if (b - a < 8f || n >= 2) break; var mb = Dessin(); var d = Dur(); float z0 = a + 2.4f, z1 = b - 2.4f, zm = (a + b) / 2f, y = Mathf.Max(c.Sol(x, a), c.Sol(x, zm), c.Sol(x, b)), L = z1 - z0; Vector3 V(float e, float h, float z) => new Vector3(x + e, y + h, z);
                B(mb, BE, x, y + H / 2f - 0.35f, zm, W - 0.12f, H + 0.68f, L, 3f); B(mb, AS, x, y + H - 0.015f, zm, W - 0.9f, 0.04f, L, 3f); B(d, 0, x, y + H / 2f - 0.35f, zm, W, H + 0.7f, L);
                foreach (float e in new[] { -1f, 1f }) { int k = Mathf.RoundToInt(L / 1.5f); for (int i = 0; i < k; i++) B(mb, BE, x + e * (W / 2f - 0.24f), y + H - 0.04f, z0 + L * (i + 0.5f) / k, 0.5f, 0.12f, L / k - 0.02f); B(mb, JA, x + e * (W / 2f - 0.62f), y + H + 0.008f, zm, 0.1f, 0.012f, L - 0.2f);
                    // rampes d'accès aux bouts
                    float zt = e < 0f ? z0 : z1, zb = e < 0f ? a : b; float yb = c.Sol(x, zb) - y - 0.06f; Vector3 p = V(0f, yb, zb), q = V(0f, H, zt), t = q - p; Quaternion r = Quaternion.LookRotation(t); Bloc(mb, BE, (p + q) / 2f - r * Vector3.up * 0.14f, new Vector3(W - 0.2f, 0.28f, t.magnitude), r, 3f); Bloc(d, 0, (p + q) / 2f - r * Vector3.up * 0.14f, new Vector3(W - 0.2f, 0.28f, t.magnitude), r); }
                if (marquise && n == 0)
                {
                    int k = Mathf.Max(1, Mathf.RoundToInt((L - 2f) / 4.4f)); float za = z0 + 1f, zb = z1 - 1f;
                    for (int i = 0; i <= k; i++)
                    {
                        float z = Mathf.Lerp(za, zb, i / (float)k); Tube(mb, VE, V(0f, H, z), V(0f, H + 0.5f, z), 0.17f, 0.12f, 12); Tube(mb, VE, V(0f, H + 0.5f, z), V(0f, H + 3.1f, z), 0.09f, 0.08f, 12); B(d, 0, x, y + H + 1.6f, z, 0.24f, 3.2f, 0.24f);
                        foreach (float e in new[] { -1f, 1f }) { Barre(mb, VE, V(0f, H + 3f, z), V(e * 1.95f, H + 3.45f, z), 0.1f); Vector3 q0 = V(0f, H + 2.1f, z); for (int j = 1; j <= 5; j++) { float t = j / 5f * Mathf.PI / 2f; Vector3 q1 = V(e * 1.25f * (1f - Mathf.Cos(t)), H + 2.1f + 1.15f * Mathf.Sin(t), z); Barre(mb, VE, q0, q1, 0.05f); q0 = q1; } }
                    }
                    foreach (float e in new[] { -1f, 1f }) { for (int i = 0; i < Mathf.RoundToInt(L / 2f); i++) { float n2 = Mathf.RoundToInt(L / 2f), z = z0 + L * (i + 0.5f) / n2; if (Hach(i, e * 3f) < 0.09f) continue; Bloc(mb, Hach(i, e) < 0.25f ? RI : TG, V(e * 1.02f, H + 3.3f, z), new Vector3(2.05f, 0.035f, L / n2 + 0.05f), Quaternion.Euler(0f, 0f, e * 13f)); } Barre(mb, VE, V(e * 1.95f, H + 3.42f, z0), V(e * 1.95f, H + 3.42f, z1), 0.1f); for (int i = 0; i < Mathf.RoundToInt(L / 0.4f); i++) Bloc(mb, BL, V(e * 2f, H + 3.32f, z0 + 0.2f + 0.4f * i), new Vector3(0.02f, 0.2f, 0.3f), Quaternion.identity); }
                    // pendule double face, noms, lampes, bancs
                    Vector3 h = V(0f, H + 2.55f, za + 1.4f); Tube(mb, NO, h + Vector3.back * 0.09f, h + Vector3.forward * 0.09f, 0.34f, 0.34f, 20, 1f, true); foreach (float e in new[] { -1f, 1f }) { Tube(mb, BL, h + Vector3.forward * e * 0.09f, h + Vector3.forward * e * 0.1f, 0.3f, 0.3f, 20, 1f, true); Bloc(mb, NO, h + new Vector3(0.06f, 0.05f, e * 0.107f), new Vector3(0.2f, 0.025f, 0.01f), Quaternion.Euler(0f, 0f, 35f)); Bloc(mb, NO, h + new Vector3(0f, -0.1f, e * 0.107f), new Vector3(0.018f, 0.24f, 0.01f), Quaternion.identity); } Barre(mb, NO, h + Vector3.up * 0.34f, h + Vector3.up * 0.6f, 0.05f);
                    Fini("Quai", mb, d, s.g, c.o, c.R);
                    float ze = Mathf.Lerp(za, zb, k > 1 ? 0.5f / k + Mathf.Floor(k / 2f) / k : 0.5f); foreach (float e in new[] { -1f, 1f }) Enseigne("triage", c.V(x + e * 0.06f, y + H + 2.45f, ze), c.lacet + e * 90f, 2.7f, s.g);
                    for (int i = 0; i < k; i++) { float z = Mathf.Lerp(za, zb, (i + 0.5f) / k); if (i % 2 == 0) { Ici(s, c, "painted_wooden_bench", x + 0.35f, z + 0.6f, 90f, y + H + 0.01f); Ici(s, c, "painted_wooden_bench", x - 0.35f, z - 0.8f, 270f, y + H + 0.01f); } else Ici(s, c, Un(s.h, "hand_truck", "metal_trash_can", "wooden_crate_02"), x + 0.5f, z, 40f, y + H + 0.01f); }
                    for (int i = 0; i < Mathf.Min(2, k); i++) Eclairer(c.V(x, y + H + 2.7f, Mathf.Lerp(za, zb, k < 2 ? 0.5f : 0.25f + 0.5f * i)), 800f, 13f, s.g);
                }
                else
                {
                    for (float z = z0 + 1.5f; z < z1 - 1f; z += 7.5f) { Tube(mb, AC, V(0f, H, z), V(0f, H + 3.6f, z), 0.07f, 0.05f, 10); foreach (float e in new[] { -1f, 1f }) { Barre(mb, AC, V(0f, H + 3.5f, z), V(e * 0.8f, H + 3.7f, z), 0.05f); Tube(mb, NO, V(e * 0.8f, H + 3.72f, z), V(e * 0.8f, H + 3.55f, z), 0.06f, 0.24f, 14); } B(d, 0, x, y + H + 1.8f, z, 0.16f, 3.6f, 0.16f); }
                    Fini("Quai", mb, d, s.g, c.o, c.R); Ici(s, c, "wooden_crate_01", x + 0.6f, zm + 2f, 15f, y + H + 0.01f); Ici(s, c, "hand_truck", x - 0.5f, zm - 2.2f, 70f, y + H + 0.01f); Eclairer(c.V(x, y + H + 3.4f, z0 + 1.5f), 700f, 12f, s.g);
                }
                n++;
            }
        }

        /// Portiques de caténaire au-dessus des cinq voies ; les fils courent d'un portique debout au suivant, quelques-uns pendent.
        void Catenaire(Site s, Cadre c, float[] voies)
        {
            var debout = new List<(float z, float y)>(); var mb = Dessin(); var d = Dur(); const float xa = -19.3f, xb = 15.3f, H = 7.2f;
            foreach (float z0 in new[] { -44f, -22f, 0f, 22f, 44f })
                foreach (float dz in new[] { 0f, 2.5f, -2.5f, 5f, -5f })
                {
                    float z = z0 + dz; Vector3 a = c.V(xa, 0f, z), b = c.V(xb, 0f, z); if (!Convient(s, a.x, a.z, 0.8f, 0.8f, 7.5f, c.lacet, 0.4f, 4.9f, 99f, out _) || !Convient(s, b.x, b.z, 0.8f, 0.8f, 7.5f, c.lacet, 0.4f, 4.9f, 99f, out _)) continue;
                    if (!Vide(c.V((xa + xb) / 2f, H - 0.7f, z), new Vector3(34f, 1.2f, 0.8f), c.lacet)) continue;
                    float ya = c.Sol(xa, z), yb = c.Sol(xb, z), y = Mathf.Max(ya, yb); debout.Add((z, y));
                    foreach (var (x, g) in new[] { (xa, ya), (xb, yb) }) { B(mb, BE, x, g + 0.1f, z, 0.8f, 0.9f, 0.8f); Treillis(mb, VE, new Vector3(x, g + 0.4f, z), new Vector3(x, y + H + 0.5f, z), 0.42f, 0.07f); B(d, 0, x, y + H / 2f, z, 0.5f, H + 1f, 0.5f); s.pris.Add((new Vector2(c.V(x, 0f, z).x, c.V(x, 0f, z).z), c.lacet, 1f, 1f)); }
                    Treillis(mb, VE, new Vector3(xa, y + H + 0.3f, z), new Vector3(xb, y + H + 0.3f, z), 0.5f, 0.07f);
                    foreach (float v in voies) { Barre(mb, AC, new Vector3(v, y + H + 0.05f, z), new Vector3(v, y + H - 0.35f, z), 0.06f); Tube(mb, RI, new Vector3(v, y + H - 0.35f, z), new Vector3(v, y + H - 0.62f, z), 0.07f, 0.07f, 9, 1f, true); Barre(mb, AC, new Vector3(v - 0.9f, y + H - 0.1f, z), new Vector3(v, y + H - 1.45f, z), 0.045f); }
                    break;
                }
            debout.Sort((a, b) => a.z.CompareTo(b.z));
            for (int i = 0; i + 1 < debout.Count; i++)
                for (int k = 0; k < voies.Length; k++)
                {
                    Vector3 a = new Vector3(voies[k], debout[i].y + H - 0.62f, debout[i].z), b = new Vector3(voies[k], debout[i + 1].y + H - 0.62f, debout[i + 1].z); float L = b.z - a.z; bool casse = Hach(i * 7f + k, 2f) < 0.16f;
                    if (casse) { Vector3 f = a + new Vector3(0.6f, 0.05f - H + 0.75f, 3.2f); Vector3 p = a; for (int j = 1; j <= 7; j++) { float t = j / 7f; Vector3 q = Vector3.Lerp(a, f, t) + new Vector3(0f, -1.1f * Mathf.Sin(t * Mathf.PI), 0f); q.y = Mathf.Max(q.y, c.Sol(q.x, q.z) + 0.04f); Fil(mb, NO, p, q, 0.025f); p = q; } continue; }
                    Cable(mb, NO, a, b, 0.55f, 0.025f, 10); Vector3 a1 = a + Vector3.down * 0.83f, b1 = b + Vector3.down * 0.83f; Fil(mb, NO, a1, b1, 0.025f); int n = Mathf.Max(2, Mathf.RoundToInt(L / 4f)); for (int j = 1; j < n; j++) { float t = j / (float)n; Vector3 q = Vector3.Lerp(a, b, t) + Vector3.down * 0.55f * 4f * t * (1f - t), w = Vector3.Lerp(a1, b1, t); if (q.y > w.y + 0.03f) Fil(mb, NO, q, w, 0.012f); }
                }
            Fini("Caténaire", mb, d, s.g, c.o, c.R);
        }

        void Signal(Site s, Vector3 p, float lacet, int n)
        {
            var mb = Dessin(); B(mb, BE, 0f, 0.05f, 0f, 0.7f, 0.6f, 0.7f); Tube(mb, BL, Vector3.zero, Vector3.up * 4.2f, 0.075f, 0.065f, 10); B(mb, NO, 0f, 3.6f, -0.12f, 0.52f, 1.3f, 0.06f); B(mb, BL, 0f, 3.6f, -0.1f, 0.58f, 1.36f, 0.04f);
            for (int k = 0; k < 3; k++) { Vector3 v = new Vector3(0f, 4f - 0.4f * k, -0.15f); Tube(mb, NO, v, v + Vector3.back * 0.2f, 0.13f, 0.13f, 14); Tube(mb, new[] { RO, JA, VE }[k], v + Vector3.back * 0.01f, v + Vector3.back * 0.03f, 0.1f, 0.1f, 14, 1f, true); }
            foreach (float x in new[] { -0.17f, 0.17f }) Barre(mb, AC, new Vector3(x, 0.2f, 0.2f), new Vector3(x, 3f, 0.2f), 0.03f); for (int k = 0; k < 9; k++) B(mb, AC, 0f, 0.45f + 0.3f * k, 0.2f, 0.34f, 0.025f, 0.025f); B(mb, BL, 0f, 1.7f, -0.09f, 0.32f, 0.22f, 0.02f); Chiffre(mb, NO, 1 + n * 2, new Vector3(0f, 1.7f, -0.11f), 0.15f, Quaternion.identity); B(mb, TG, 0.65f, 0.5f, 0.1f, 0.5f, 0.9f, 0.35f); Fin("Signal", mb, s.g, p, Quaternion.Euler(0f, lacet, 0f));
        }

        /// Wagon dessiné dans l'emprise de l'ancienne boîte : couvert, tombereau, citerne ou plat à rondins.
        void Wagon(Site s, Transform t, int n)
        {
            Effacer(t); var mb = Dessin(); var d = Dur(); int genre = n % 4, teinte = new[] { RI, VE, TO, RI, TG }[(n * 3 + n / 4) % 5]; const float sol = -2.1f, L = 11.2f;
            foreach (float z in new[] { -3.9f, 3.9f }) { foreach (float w in new[] { -0.9f, 0.9f }) { Tube(mb, RI, new Vector3(-0.72f, sol + 0.72f, z + w), new Vector3(0.72f, sol + 0.72f, z + w), 0.07f, 0.07f, 8); foreach (float x in new[] { -0.72f, 0.72f }) { Tube(mb, RI, new Vector3(x - 0.06f, sol + 0.72f, z + w), new Vector3(x + 0.06f, sol + 0.72f, z + w), 0.46f, 0.46f, 20, 1f, true); B(mb, NO, x * 1.32f, sol + 0.74f, z + w, 0.16f, 0.3f, 0.36f); } } foreach (float x in new[] { -0.95f, 0.95f }) { B(mb, NO, x, sol + 0.78f, z, 0.1f, 0.2f, 2.3f); Tube(mb, AC, new Vector3(x, sol + 0.75f, z), new Vector3(x, sol + 1.05f, z), 0.11f, 0.11f, 9); } B(mb, NO, 0f, sol + 1f, z, 2f, 0.14f, 0.4f); }
            B(mb, NO, 0f, sol + 1.13f, 0f, 0.5f, 0.24f, L); foreach (float x in new[] { -1.25f, 1.25f }) B(mb, NO, x, sol + 1.14f, 0f, 0.12f, 0.24f, L); foreach (float z in new[] { -1f, 1f }) { B(mb, NO, 0f, sol + 1.12f, z * L / 2f, 2.6f, 0.34f, 0.14f); foreach (float x in new[] { -0.88f, 0.88f }) { Tube(mb, AC, new Vector3(x, sol + 1.12f, z * L / 2f), new Vector3(x, sol + 1.12f, z * (L / 2f + 0.42f)), 0.09f, 0.09f, 10); Tube(mb, AC, new Vector3(x, sol + 1.12f, z * (L / 2f + 0.42f)), new Vector3(x, sol + 1.12f, z * (L / 2f + 0.47f)), 0.23f, 0.23f, 16, 1f, true); } Barre(mb, RI, new Vector3(0f, sol + 1.05f, z * L / 2f), new Vector3(0f, sol + 0.72f, z * (L / 2f + 0.3f)), 0.07f); }
            B(mb, TG, 0.4f, sol + 0.72f, 0.4f, 0.5f, 0.4f, 1f); B(d, 0, 0f, sol + 0.75f, 0f, 2.3f, 1f, L);
            float y0 = sol + 1.27f;
            if (genre == 0)
            {
                B(mb, teinte, 0f, y0 + 1.12f, 0f, 2.76f, 2.24f, L - 0.1f, 2.4f); B(d, 0, 0f, y0 + 1.25f, 0f, 2.86f, 2.6f, L);
                Profil(mb, TG, new[] { new Vector2(-1.46f, 2.2f), new Vector2(1.46f, 2.2f), new Vector2(1.2f, 2.42f), new Vector2(0.62f, 2.58f), new Vector2(-0.62f, 2.58f), new Vector2(-1.2f, 2.42f) }, -L / 2f - 0.05f, L / 2f + 0.05f, Quaternion.identity, Vector3.up * y0);
                foreach (float x in new[] { -1.4f, 1.4f }) { for (int k = 0; k <= 10; k++) if (k != 5) B(mb, teinte, x, y0 + 1.12f, -L / 2f + 0.1f + k * (L - 0.2f) / 10f, 0.07f, 2.2f, 0.09f); B(mb, RI, x * 1.02f, y0 + 1.08f, 0.35f, 0.08f, 2.1f, 2.3f); foreach (float z in new[] { -0.6f, 1.3f }) Barre(mb, RI, new Vector3(x * 1.05f, y0 + 0.1f, 0.35f + (z - 0.35f)), new Vector3(x * 1.05f, y0 + 2.05f, 0.35f - (z - 0.35f)), 0.06f); foreach (float y in new[] { 0.02f, 2.2f }) B(mb, NO, x * 1.03f, y0 + y, 0.9f, 0.09f, 0.08f, 5f); foreach (float z in new[] { -3.6f, 3.9f }) B(mb, NO, x * 1.005f, y0 + 1.8f, z, 0.03f, 0.35f, 0.7f); B(mb, BL, x * 1.012f, y0 + 1.3f, -3.4f, 0.02f, 0.26f, 1.1f); }
            }
            else if (genre == 1)
            {
                foreach (float x in new[] { -1.36f, 1.36f }) { B(mb, teinte, x, y0 + 0.75f, 0f, 0.07f, 1.5f, L - 0.1f, 2.4f); B(d, 0, x, y0 + 0.75f, 0f, 0.1f, 1.5f, L); B(mb, teinte, x, y0 + 1.5f, 0f, 0.16f, 0.12f, L); for (int k = 0; k <= 8; k++) B(mb, teinte, x * 1.05f, y0 + 0.75f, -L / 2f + 0.1f + k * (L - 0.2f) / 8f, 0.1f, 1.46f, 0.12f); } foreach (float z in new[] { -L / 2f + 0.05f, L / 2f - 0.05f }) { B(mb, teinte, 0f, y0 + 0.75f, z, 2.7f, 1.5f, 0.07f, 2.4f); B(d, 0, 0f, y0 + 0.75f, z, 2.7f, 1.5f, 0.1f); B(mb, teinte, 0f, y0 + 1.5f, z, 2.8f, 0.12f, 0.16f); }
                // charge en deux monticules
                float Ht(float x, float z) => 0.55f + 0.75f * Mathf.Max(0f, 1f - Mathf.Abs(x) * 0.62f) * (0.55f + 0.45f * Mathf.Cos(z * 1.3f + n)) + 0.06f * Mathf.Sin(x * 13f + z * 9f); int m = n % 8 == 1 ? NO : SA;
                for (int i = 0; i < 6; i++) for (int k = 0; k < 20; k++) { float xa = -1.33f + i * 2.66f / 6f, xb = xa + 2.66f / 6f, za = -L / 2f + 0.1f + k * (L - 0.2f) / 20f, zb = za + (L - 0.2f) / 20f; Vector3 a = new Vector3(xa, y0 + Ht(xa, za), za), b = new Vector3(xb, y0 + Ht(xb, za), za), e = new Vector3(xb, y0 + Ht(xb, zb), zb), f = new Vector3(xa, y0 + Ht(xa, zb), zb), q = Vector3.Cross(f - a, b - a).normalized; if (q.y < 0f) q = -q; mb.Quad(m, a, b, e, f, q, new Vector2(xa, za) / 2f, new Vector2(xb, za) / 2f, new Vector2(xb, zb) / 2f, new Vector2(xa, zb) / 2f); }
                B(d, 0, 0f, y0 + 0.35f, 0f, 2.7f, 0.9f, L);
            }
            else if (genre == 2)
            {
                Vector3 V(float z) => new Vector3(0f, y0 + 1.22f, z); const float r = 1.18f; int m = teinte == TO ? BL : teinte; Corps(mb, m, new[] { (V(-5.35f), 0.05f, 0.05f), (V(-5.25f), r * 0.6f, r * 0.6f), (V(-5f), r * 0.93f, r * 0.93f), (V(-4.75f), r, r), (V(4.75f), r, r), (V(5f), r * 0.93f, r * 0.93f), (V(5.25f), r * 0.6f, r * 0.6f), (V(5.35f), 0.05f, 0.05f) }, 24);
                foreach (float z in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) { Tube(mb, AC, V(z - 0.05f), V(z + 0.05f), r + 0.025f, r + 0.025f, 24); B(mb, NO, 0f, y0 + 0.15f, z, 2f, 0.4f, 0.24f); } Tube(mb, AC, V(0f) + Vector3.up * 1.1f, V(0f) + Vector3.up * 1.5f, 0.32f, 0.32f, 16, 2f, true); B(mb, AC, 0f, y0 + 2.42f, 0f, 0.7f, 0.04f, 3.4f); foreach (float x in new[] { -0.36f, 0.36f }) Barre(mb, JA, new Vector3(x, y0 + 2.6f, -1.7f), new Vector3(x, y0 + 2.6f, 1.7f), 0.035f);
                foreach (float x in new[] { -1.26f, 1.26f }) { foreach (float z in new[] { 0.7f, 1.1f }) Barre(mb, AC, new Vector3(x, y0 - 0.2f, z), new Vector3(x * 0.4f, y0 + 2.42f, z), 0.04f); for (int k = 0; k < 8; k++) { float u = (k + 0.5f) / 8f; B(mb, AC, Mathf.Lerp(x, x * 0.4f, u), Mathf.Lerp(y0 - 0.2f, y0 + 2.42f, u), 0.9f, 0.03f, 0.03f, 0.4f); } B(mb, RO, x * 0.98f, y0 + 1.25f, -2.4f, 0.03f, 0.34f, 1f); } B(d, 0, 0f, y0 + 1.2f, 0f, 1.75f, 2.3f, 10.4f); B(d, 0, 0f, y0 + 1.2f, 0f, 2.3f, 1.4f, 10.4f);
            }
            else
            {
                for (int k = 0; k < 37; k++) BP(mb, BO, 0f, y0 + 0.03f, -L / 2f + 0.15f + k * 0.303f, 2.7f, 0.06f, 0.29f); B(d, 0, 0f, y0, 0f, 2.7f, 0.12f, L); foreach (float x in new[] { -1.3f, 1.3f }) for (int k = 0; k < 6; k++) B(mb, RI, x, y0 + 0.9f, -4.8f + 1.92f * k, 0.09f, 1.75f, 0.11f);
                for (int e = 0; e < 3; e++) for (int i = 0; i < 5 - e; i++) foreach (float z in new[] { -2.6f, 2.7f }) { float x = (i - (4 - e) / 2f) * 0.5f, j = 0.12f * Mathf.Sin(i * 5f + e * 3f + z); Tube(mb, BO, new Vector3(x, y0 + 0.31f + 0.44f * e, z - 2.4f + j), new Vector3(x + 0.02f, y0 + 0.31f + 0.44f * e, z + 2.4f + j), 0.245f, 0.22f, 10, 2f, true); } B(d, 0, 0f, y0 + 0.8f, 0f, 2.5f, 1.5f, L - 1f);
            }
            Fini("Wagon de marchandises", mb, d, s.g, t.position, t.rotation);
        }

        void Traverses(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f); for (int e = 0; e < 5; e++) for (int i = 0; i < 7; i++) { if (e == 4 && i > 3) continue; bool q = e % 2 == 0; float t = (i - 3f) * 0.36f, j = 3f * Mathf.Sin(i * 7f + e * 11f); Bloc(mb, BO, new Vector3(-2.1f + (q ? 0f : t), y + 0.09f + 0.155f * e, q ? t : 0f), new Vector3(q ? 2.5f : 0.25f, 0.15f, q ? 0.25f : 2.5f), Quaternion.Euler(0f, j, 0f)); } B(d, 0, -2.1f, y + 0.4f, 0f, 2.5f, 0.8f, 2.5f);
            for (int e = 0; e < 2; e++) for (int i = 0; i < 6 - e; i++) { float z = -0.7f + 0.24f * i + 0.12f * e; B(mb, RI, 1.6f, y + 0.24f + 0.14f * e, z, 4f, 0.03f, 0.14f); B(mb, RI, 1.6f, y + 0.3f + 0.14f * e, z, 4f, 0.1f, 0.05f); } foreach (float x in new[] { 0.2f, 3f }) B(mb, BO, x, y + 0.1f, 0f, 0.2f, 0.2f, 1.8f); B(d, 0, 1.6f, y + 0.25f, 0f, 4f, 0.5f, 1.6f);
            for (int i = 0; i < 14; i++) { float a = Hach(i, 3f) * 6.28f, r = 0.5f * Hach(3f, i); Bloc(mb, RI, new Vector3(1.4f + Mathf.Cos(a) * r, c.Sol(1.4f, 1.3f) + 0.05f + 0.04f * (i % 3), 1.35f + Mathf.Sin(a) * r * 0.6f), new Vector3(0.3f, 0.03f, 0.16f), Quaternion.Euler(12f * Mathf.Sin(i), i * 47f, 9f * Mathf.Cos(i * 3f))); }
            Fini("Traverses et rails", mb, d, s.g, c.o, c.R);
        }

        // ============================================================ DÉCHARGE
        void Decharge2(Site s)
        {
            float R = s.p.radius; Transform mat = Nommes(s.g, "Grue (mât)").Find(t => true);
            if (mat != null)
            {
                Eteindre(mat); foreach (Transform t in Nommes(s.g, "Grue (flèche)")) Eteindre(t); var mb = Dessin(); Vector3 p = mat.position; p.y = HeightAt(p.x, p.z); B(mb, BE, 0f, 0.05f, 0f, 1.6f, 0.7f, 1.6f); Treillis(mb, JA, Vector3.zero, Vector3.up * 13.3f, 1f, 0.12f); Tube(mb, AC, Vector3.up * 13f, Vector3.up * 13.3f, 0.75f, 0.75f, 18, 2f, true);
                Treillis(mb, JA, new Vector3(-0.4f, 13.5f, 0f), new Vector3(12.5f, 13.5f, 0f), 0.7f, 0.08f); Treillis(mb, JA, new Vector3(-0.4f, 13.5f, 0f), new Vector3(-4f, 13.5f, 0f), 0.7f, 0.08f); B(mb, BE, -3.5f, 12.8f, 0f, 1.1f, 1.1f, 1f); foreach (float x in new[] { 11f, 6f, -3.6f }) Fil(mb, AC, new Vector3(0f, 16.2f, 0f), new Vector3(x, 13.85f, 0f), 0.04f); foreach (float z in new[] { -0.4f, 0.4f }) Barre(mb, JA, new Vector3(0f, 13.6f, z), new Vector3(0f, 16.2f, 0f), 0.1f); B(mb, JA, 0.9f, 12.6f, 0.95f, 1.2f, 1.5f, 1.1f); B(mb, VI, 1.51f, 12.8f, 0.95f, 0.03f, 0.9f, 0.95f);
                // grappin et sa prise
                foreach (float z in new[] { -0.1f, 0.1f }) Fil(mb, NO, new Vector3(9.4f, 13.1f, z), new Vector3(9.4f, 7.7f, z), 0.03f); B(mb, NO, 9.4f, 13.05f, 0f, 0.7f, 0.25f, 0.8f); B(mb, JA, 9.4f, 7.5f, 0f, 0.5f, 0.5f, 0.5f); for (int k = 0; k < 5; k++) { Quaternion q = Quaternion.Euler(0f, k * 72f, 0f); Vector3 o = new Vector3(9.4f, 7.35f, 0f); Barre(mb, RI, o, o + q * new Vector3(0f, -0.45f, 0.8f), 0.12f); Barre(mb, RI, o + q * new Vector3(0f, -0.45f, 0.8f), o + q * new Vector3(0f, -1.35f, 0.45f), 0.1f); } for (int k = 0; k < 9; k++) Bloc(mb, new[] { RI, TG, VE }[k % 3], new Vector3(9.4f + 0.4f * Mathf.Sin(k * 2.4f), 6.35f + 0.1f * (k % 4), 0.4f * Mathf.Cos(k * 2.4f)), new Vector3(0.9f, 0.04f, 0.5f), Quaternion.Euler(k * 37f, k * 71f, k * 23f)); Fin("Grue à grappin", mb, s.g, p, mat.rotation, false);
            }
            if (Loger(s, 9f, 5f, 3.6f, R * 0.3f, R * 0.35f, out Cadre pr, loin: 45f, pente: 0.9f)) Presse(s, pr);
            for (int i = 0; i < 2; i++) if (Loger(s, 6.6f, 3.6f, 3.4f, (i == 0 ? -0.45f : 0.5f) * R, (i == 0 ? 0.2f : -0.4f) * R, out Cadre c, loin: 45f, pente: 0.9f)) Cubes(s, c, i);
            for (int i = 0; i < 3; i++) { float a = i * 2.2f + 1f; if (Loger(s, 4.4f, 4.4f, 2f, Mathf.Sin(a) * R * 0.6f, Mathf.Cos(a) * R * 0.6f, out Cadre c, loin: 45f, pente: 0.9f)) Pneus(s, c, i); }
            for (int i = 0; i < 2; i++) { float a = i * 3f + 2.4f; if (Loger(s, 5.6f, 2.8f, 2.2f, Mathf.Sin(a) * R * 0.5f, Mathf.Cos(a) * R * 0.5f, out Cadre c, loin: 45f, pente: 0.7f)) Benne(s, c, i); }
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.3f; if (Loger(s, 1f, 1f, 7f, Mathf.Sin(a) * R * 0.7f, Mathf.Cos(a) * R * 0.7f, out Cadre c, loin: 20f)) MatProjecteur(c.o, c.lacet, 7f, s.g, RI, 3000f); }
        }

        void Presse(Site s, Cadre c)
        {
            var mb = Dessin(); var d = Dur(); float y = Mathf.Max(c.Sol(-4f, 0f), c.Sol(4f, 0f), 0f) + 0.1f; B(mb, BE, 0f, y - 0.7f, 0f, 8.8f, 1.4f, 4.4f, 3f); B(d, 0, 0f, y - 0.7f, 0f, 8.8f, 1.4f, 4.4f);
            foreach (float z in new[] { -1.4f, 1.4f }) { B(mb, JA, -0.6f, y + 0.9f, z, 6f, 1.8f, 0.24f, 2.4f); B(d, 0, -0.6f, y + 0.9f, z, 6f, 1.8f, 0.3f); for (int k = 0; k < 6; k++) B(mb, RI, -3.4f + 1.12f * k, y + 0.9f, z * 1.12f, 0.16f, 1.8f, 0.14f); B(mb, RI, -0.6f, y + 1.82f, z, 6.1f, 0.12f, 0.34f); } B(mb, RI, -0.6f, y + 0.25f, 0f, 6f, 0.3f, 2.6f); B(d, 0, -0.6f, y + 0.25f, 0f, 6f, 0.3f, 2.6f);
            foreach (float x in new[] { -3.2f, 1.6f }) foreach (float z in new[] { -1.75f, 1.75f }) B(mb, JA, x, y + 1.7f, z, 0.34f, 3.4f, 0.34f); B(mb, JA, -3.2f, y + 3.3f, 0f, 0.4f, 0.4f, 3.8f); B(mb, JA, 1.6f, y + 3.3f, 0f, 0.4f, 0.4f, 3.8f); B(mb, RI, -0.8f, y + 2.45f, 0f, 4.4f, 0.3f, 2.4f); foreach (float x in new[] { -2.6f, 1f }) { Tube(mb, AC, new Vector3(x, y + 2.55f, 0f), new Vector3(x, y + 3.5f, 0f), 0.1f, 0.1f, 10); Tube(mb, JA, new Vector3(x, y + 3.2f, 0f), new Vector3(x, y + 4.1f, 0f), 0.2f, 0.2f, 14, 1f, true); Barre(mb, JA, new Vector3(x < 0f ? -3.2f : 1.6f, y + 3.4f, 0f), new Vector3(x, y + 3.4f, 0f), 0.22f); }
            for (int k = 0; k < 8; k++) Bloc(mb, new[] { RI, TG, VE, BL }[k % 4], new Vector3(-2.8f + 0.62f * k, y + 0.75f + 0.12f * (k % 3), 0.5f * Mathf.Sin(k * 3f)), new Vector3(1.2f, 0.05f, 1f), Quaternion.Euler(k * 31f, k * 63f, k * 17f));
            B(mb, VE, 3.4f, y + 0.8f, -0.8f, 1.5f, 1.5f, 1.8f); B(d, 0, 3.4f, y + 0.8f, -0.8f, 1.5f, 1.6f, 1.8f); Tube(mb, RI, new Vector3(3.6f, y + 1.5f, -1.2f), new Vector3(3.6f, y + 2.6f, -1.2f), 0.06f, 0.06f, 9); B(mb, TG, 2.9f, y + 1f, 1.5f, 0.3f, 1.1f, 0.5f); foreach (float z in new[] { -0.4f, -1f }) Cable(mb, NO, new Vector3(2.7f, y + 0.9f, z), new Vector3(1.6f, y + 2.9f, z * 1.4f), 0.3f, 0.05f, 8); Fini("Presse à ferraille", mb, d, s.g, c.o, c.R); Eclairer(c.V(1.6f, y + 3f, 0f), 600f, 10f, s.g);
        }

        void Cubes(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); int[] t = { RI, RO, TG, VE, RI, BL, TO, JA };
            for (int e = 0; e < 3; e++) for (int i = 0; i < 5 - e; i++) for (int k = 0; k < 2; k++)
                    {
                        float x = (i - (4 - e) / 2f) * 1.24f + 0.08f * Mathf.Sin(i * 5f + e), z = -0.65f + 1.3f * k, y = c.Sol(x, z) + 0.48f + 0.98f * e; int m = (i * 3 + k * 5 + e * 7 + n) % 8; Quaternion q = Quaternion.Euler(0f, 7f * Mathf.Sin(i * 9f + k * 4f + e * 2f), 0f); if (e == 2 && (i + k + n) % 3 == 0) continue;
                        Bloc(mb, t[m], new Vector3(x, y, z), new Vector3(1.08f, 0.9f, 1.12f), q, 1.3f); Bloc(d, 0, new Vector3(x, y, z), new Vector3(1.16f, 0.98f, 1.2f), q);
                        for (int f = 0; f < 9; f++) { float a = Hach(f + m, i + 7f * e) - 0.5f, b = Hach(i + k * 3f, f + e) - 0.5f; Vector3 v = f % 3 == 0 ? new Vector3(a, b, -0.57f) : f % 3 == 1 ? new Vector3(a, b, 0.57f) : new Vector3((f % 2 == 0 ? 0.55f : -0.55f), b, a); v.y *= 0.8f; Bloc(mb, f % 4 == 0 ? NO : f % 4 == 1 ? RI : t[(m + f) % 8], new Vector3(x, y, z) + q * v, new Vector3(0.45f + 0.4f * Mathf.Abs(a), 0.05f + 0.16f * Mathf.Abs(b), 0.1f), q * Quaternion.Euler(b * 30f, f % 3 == 2 ? 90f : 0f, a * 50f)); }
                    }
            Fini("Cubes de tôle pressée", mb, d, s.g, c.o, c.R);
        }

        void Pneus(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); void Pneu(Vector3 p, Quaternion q, float r) { Vector3 e = q * Vector3.up * 0.1f; const int N = 14; for (int i = 0; i < N; i++) { Vector3 V(int j, float ray, float h) { float a = j * 2f * Mathf.PI / N; return p + q * new Vector3(Mathf.Cos(a) * ray, h, Mathf.Sin(a) * ray); } Vector3 na = (V(i, 1f, 0f) - p).normalized, nb = (V(i + 1, 1f, 0f) - p).normalized; Lisse(mb, NO, V(i, r, -0.09f), V(i + 1, r, -0.09f), V(i + 1, r, 0.09f), V(i, r, 0.09f), na, nb, nb, na, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); foreach (float f in new[] { -1f, 1f }) mb.Quad(NO, V(i, r, 0.09f * f), V(i + 1, r, 0.09f * f), V(i + 1, r * 0.58f, 0.06f * f), V(i, r * 0.58f, 0.06f * f), q * Vector3.up * f); Lisse(mb, NO, V(i, r * 0.58f, -0.06f), V(i + 1, r * 0.58f, -0.06f), V(i + 1, r * 0.58f, 0.06f), V(i, r * 0.58f, 0.06f), -na, -nb, -nb, -na, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); } }
            foreach (var (x, z, h) in new[] { (-1.4f, -1.2f, 6), (-0.55f, -1.45f, 8), (0.3f, -1.2f, 5), (-1.1f, -0.35f, 4), (1.2f, -1.4f, 7) }) { float y = c.Sol(x, z); for (int k = 0; k < h; k++) Pneu(new Vector3(x + 0.05f * Mathf.Sin(k * 3f + x), y + 0.1f + 0.185f * k, z + 0.05f * Mathf.Cos(k * 4f)), Quaternion.Euler(0f, k * 20f, 0f), 0.36f + 0.03f * ((h + n) % 3)); B(d, 0, x, y + 0.093f * h, z, 0.66f, 0.186f * h, 0.66f); }
            for (int k = 0; k < 16; k++) { float a = Hach(k, n) * 6.28f, r = 1.15f * Mathf.Sqrt(Hach(n + 4f, k)), x = 0.7f + Mathf.Cos(a) * r, z = 0.75f + Mathf.Sin(a) * r * 0.9f; Pneu(new Vector3(x, c.Sol(x, z) + 0.12f + 0.5f * Mathf.Max(0f, 1f - r) * (k % 3), z), Quaternion.Euler(24f * Mathf.Sin(k * 5f), k * 40f, 20f * Mathf.Cos(k * 3f)), 0.34f + 0.03f * (k % 3)); } B(d, 0, 0.7f, c.Sol(0.7f, 0.75f) + 0.25f, 0.75f, 1.6f, 0.6f, 1.5f);
            Fini("Tas de pneus", mb, d, s.g, c.o, c.R);
        }

        void Benne(Site s, Cadre c, int n)
        {
            var mb = Dessin(); var d = Dur(); float y = c.Sol(0f, 0f); int m = n == 0 ? VE : RI; foreach (float z in new[] { -1.05f, 1.05f }) { Bloc(mb, m, new Vector3(0f, y + 0.95f, z), new Vector3(5f, 1.5f, 0.06f), Quaternion.identity, 2.4f); B(d, 0, 0f, y + 0.95f, z, 5f, 1.5f, 0.12f); for (int k = 0; k < 6; k++) B(mb, m, -2.4f + 0.96f * k, y + 0.95f, z * 1.06f, 0.1f, 1.5f, 0.1f); B(mb, m, 0f, y + 1.7f, z, 5.1f, 0.12f, 0.14f); } foreach (float x in new[] { -2.5f, 2.5f }) { Bloc(mb, m, new Vector3(x, y + 0.95f, 0f), new Vector3(0.06f, 1.55f, 2.1f), Quaternion.Euler(0f, 0f, x > 0f ? -8f : 8f), 2.4f); B(d, 0, x, y + 0.95f, 0f, 0.14f, 1.5f, 2.1f); } B(mb, RI, 0f, y + 0.2f, 0f, 5f, 0.08f, 2.1f); foreach (float z in new[] { -0.6f, 0.6f }) B(mb, NO, 0f, y + 0.08f, z, 5.2f, 0.16f, 0.14f); B(d, 0, 0f, y + 0.55f, 0f, 5f, 0.9f, 2f);
            for (int k = 0; k < 34; k++) { float x = -2.2f + 4.4f * Hach(k, n + 2f), z = -0.85f + 1.7f * Hach(n + 5f, k); Bloc(mb, new[] { BO, NO, TG, BL, RI, SA, TL }[k % 7], new Vector3(x, y + 1.15f + 0.55f * Hach(k, 9f), z), new Vector3(0.3f + 0.7f * Hach(k, 1f), 0.05f + 0.25f * Hach(k, 6f), 0.25f + 0.4f * Hach(k, 4f)), Quaternion.Euler(60f * (Hach(k, 2f) - 0.5f), 360f * Hach(k, 3f), 60f * (Hach(k, 8f) - 0.5f))); } Fini("Benne", mb, d, s.g, c.o, c.R);
        }

        // ============================================================ DÔME
        void Dome2(Site s)
        {
            Vector3 o = s.p.position; o.y = HeightAt(o.x, o.z); var mb = Dessin(); var d = Dur(); const float yc = 20.6f, rx = 11f, ry = 7.7f;
            foreach (Transform t in Nommes(s.g, "Dôme")) Effacer(t); foreach (Transform t in Nommes(s.g, "Marche")) Effacer(t); foreach (string n in new[] { "Pied", "Montant" }) foreach (Transform t in Nommes(s.g, n)) Eteindre(t);
            // radôme à facettes : triangles alternés, nervures, quelques panneaux arrachés
            const int N = 20, A = 9; Vector3 P(int i, int k) { float b = (k / (float)A - 0.5f) * Mathf.PI, a = (i + (k % 2) * 0.5f) * 2f * Mathf.PI / N; return new Vector3(Mathf.Cos(b) * Mathf.Sin(a) * rx, yc + Mathf.Sin(b) * ry, Mathf.Cos(b) * Mathf.Cos(a) * rx); }
            void F(Vector3 a, Vector3 b, Vector3 c, int n)
            {
                Vector3 m = (a + b + c) / 3f, q = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(q, m - Vector3.up * yc) < 0f) q = -q; if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-4f) return;
                d.Quad(0, a, b, c, c, q); bool trou = Hach(n, 3f) < 0.045f && m.y > 15f; if (!trou) mb.Quad(Hach(n, 7f) < 0.12f ? TG : BL, a, b, c, c, q, Vector2.zero, Vector2.right, new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.9f)); mb.Quad(trou ? NO : TG, a - q * 0.12f, b - q * 0.12f, c - q * 0.12f, c - q * 0.12f, trou ? q : -q);
                Barre(mb, trou ? RI : TG, a, b, 0.07f); Barre(mb, TG, b, c, 0.07f);
            }
            for (int k = 0; k < A; k++) for (int i = 0; i < N; i++) { int h = k * 100 + i; if (k % 2 == 0) { F(P(i, k), P(i + 1, k), P(i, k + 1), h); F(P(i + 1, k), P(i, k + 1), P(i + 1, k + 1), h + 50); } else { F(P(i, k), P(i, k + 1), P(i + 1, k + 1), h); F(P(i, k), P(i + 1, k), P(i + 1, k + 1), h + 50); } }
            // couronne et pieds en treillis, contreventés
            for (int i = 0; i < 20; i++) { float a = i * 18f, e = a + 18f; Vector3 V(float t, float y) => Quaternion.Euler(0f, t, 0f) * Vector3.forward * 7.9f + Vector3.up * y; Barre(mb, RI, V(a, 14f), V(e, 14f), 0.4f); Barre(mb, AC, V(a, 14.2f), P(0, 3) * 0f + V(a, 15.2f), 0.2f); }
            for (int i = 0; i < 5; i++)
            {
                Vector3 v = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 7.7f, w = Quaternion.Euler(0f, i * 72f + 72f, 0f) * Vector3.forward * 7.7f; float g = HeightAt(o.x + v.x, o.z + v.z) - o.y; Treillis(mb, RO, v + Vector3.up * g, v + Vector3.up * 14f, 0.86f, 0.13f); B(mb, BE, v.x, g + 0.1f, v.z, 1.7f, 0.9f, 1.7f);
                Barre(mb, RI, v + Vector3.up * 7f, w + Vector3.up * 7f, 0.16f); Fil(mb, AC, v + Vector3.up * 7f, w + Vector3.up * 13.8f, 0.06f); Fil(mb, AC, w + Vector3.up * 7f, v + Vector3.up * 13.8f, 0.06f); if (i % 2 == 0) { Vector3 q = v * 1.09f; Tube(mb, NO, q + Vector3.up * (g + 0.3f), q + Vector3.up * 14f, 0.08f, 0.08f, 8); }
            }
            // rampe hélicoïdale continue à la place des marches isolées, puis passerelle jusqu'au sommet
            const float r0 = 11.55f, r1 = 13.55f, pas = 1.76875f / 30f; float fin = 456f, dep = -17f; Vector3 S(float a, float r, float h) => Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * (1f + a * pas + h); int nb = Mathf.RoundToInt((fin - dep) / 2.5f);
            for (int k = 0; k < nb; k++)
            {
                float a = Mathf.Lerp(dep, fin, k / (float)nb), e = Mathf.Lerp(dep, fin, (k + 1f) / nb), m = (a + e) / 2f; Quaternion q = Quaternion.Euler(0f, m, 0f); float h = Mathf.Max(1f + e * pas, 0.06f);
                Bloc(mb, k % 8 == 0 ? JA : AC, q * Vector3.forward * ((r0 + r1) / 2f) + Vector3.up * (h - 0.03f), new Vector3((r0 + r1) / 2f * (e - a) * Mathf.Deg2Rad + 0.05f, 0.05f, r1 - r0), q);
                d.Quad(0, S(a, r0, 0f), S(e, r0, 0f), S(e, r1, 0f), S(a, r1, 0f), Vector3.up); d.Quad(0, S(a, r0, -0.12f), S(e, r0, -0.12f), S(e, r1, -0.12f), S(a, r1, -0.12f), Vector3.down);
                foreach (float r in new[] { r0, r1 }) { Barre(mb, RI, S(a, r, -0.12f), S(e, r, -0.12f), 0.12f); if (a < 0f) continue; if (r == r0 && e > 446f) continue; foreach (float y in new[] { 0.55f, 1.05f }) Fil(mb, JA, S(a, r, y), S(e, r, y), 0.05f); if (k % 3 == 0) Barre(mb, JA, S(a, r, 0f), S(a, r, 1.05f), 0.045f); d.Quad(0, S(a, r, 0f), S(e, r, 0f), S(e, r, 1.05f), S(a, r, 1.05f), q * Vector3.forward); d.Quad(0, S(a, r, 0f), S(e, r, 0f), S(e, r, 1.05f), S(a, r, 1.05f), q * Vector3.back); }
            }
            for (int j = 0; j < 16; j++) { float a = j * 30f; Vector3 v = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 13.9f; float g = HeightAt(o.x + v.x, o.z + v.z) - o.y, h = 1f + a * pas; if (j < 12) { Tube(mb, RI, new Vector3(v.x, g - 0.4f, v.z), new Vector3(v.x, h + (j + 12 < 16 ? 12f * 1.76875f : 0f), v.z), 0.11f, 0.11f, 9); B(mb, BE, v.x, g + 0.05f, v.z, 0.6f, 0.5f, 0.6f); } Barre(mb, RI, S(a, r0, -0.18f), S(a, 13.95f, -0.18f), 0.13f); }
            {
                float a = 451f; Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 u = q * Vector3.forward, p0 = u * (r0 + 0.35f) + Vector3.up * (1f + a * pas), p1 = u * 2.55f + Vector3.up * 28.56f, e = p1 - p0, x = Vector3.Cross(Vector3.up, u) * 0.75f; Quaternion l = Quaternion.LookRotation(e); Bloc(mb, AC, (p0 + p1) / 2f - l * Vector3.up * 0.03f, new Vector3(1.5f, 0.06f, e.magnitude), l); Bloc(d, 0, (p0 + p1) / 2f - l * Vector3.up * 0.06f, new Vector3(1.5f, 0.12f, e.magnitude), l); Lisses(mb, d, JA, p0 + x, p1 + x); Lisses(mb, d, JA, p0 - x, p1 - x); Barre(mb, RI, p0 + x * 0.9f + Vector3.down * 0.15f, p1 + x * 0.9f + Vector3.down * 0.15f, 0.16f); Barre(mb, RI, p0 - x * 0.9f + Vector3.down * 0.15f, p1 - x * 0.9f + Vector3.down * 0.15f, 0.16f);
                // appui de la passerelle sur la coque, garde-corps du sommet ouvert de ce côté
                for (int k = 1; k < 4; k++) { Vector3 v = Vector3.Lerp(p0, p1, k / 4f); float r = new Vector2(v.x, v.z).magnitude; if (r > rx - 0.2f) continue; float ys = yc + ry * Mathf.Sqrt(1f - r * r / (rx * rx)); if (v.y - ys > 0.2f) foreach (float t in new[] { -1f, 1f }) Barre(mb, RI, v + x * t * 0.9f, new Vector3(v.x, ys - 0.1f, v.z) + x * t * 0.9f, 0.1f); }
                for (int c = 0; c < 4; c++) { Quaternion t = Quaternion.Euler(0f, c * 90f, 0f); Vector3 n = t * Vector3.forward; if (Vector3.Dot(n, u) > 0.75f) { foreach (float f in new[] { -1f, 1f }) Lisses(mb, d, JA, t * new Vector3(f * 2.45f, 28.55f, 2.45f), t * new Vector3(f * 0.95f, 28.55f, 2.45f), 1.5f); continue; } Lisses(mb, d, JA, t * new Vector3(-2.45f, 28.55f, 2.45f), t * new Vector3(2.45f, 28.55f, 2.45f)); } foreach (float f in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Barre(mb, RI, new Vector3(f * 2.2f, 28.3f, z * 2.2f), new Vector3(f * 2.2f, yc + ry * 0.94f, z * 2.2f), 0.14f);
                Tube(mb, RO, new Vector3(-2.2f, 28.5f, -2.2f), new Vector3(-2.2f, 32f, -2.2f), 0.05f, 0.03f, 8);
            }
            Fini("Radôme", mb, d, s.g, o, Quaternion.identity); s.pris.Add((new Vector2(o.x, o.z), 0f, 29f, 29f)); Eclairer(o + Vector3.up * 11f, 2600f, 24f, s.g); Eclairer(o + new Vector3(0f, 30.6f, 0f), 500f, 10f, s.g); Physics.SyncTransforms();
            float R = s.p.radius; if (Loger(s, 5.6f, 3.9f, 3.3f, R * 0.7f, R * 0.35f, out Cadre gr, loin: 40f, pente: 0.8f, bord: 1.3f)) Groupe(s, gr);
            for (int i = 0; i < 2; i++) if (Loger(s, 4.6f, 4.6f, 4.8f, (i == 0 ? -0.75f : 0.3f) * R, (i == 0 ? 0.4f : -0.8f) * R, out Cadre c, loin: 40f, pente: 0.8f, bord: 1.3f)) SoucoupeAuSol(s, c, 1.9f, 60f + 150f * i);
            if (Loger(s, 4.2f, 3f, 1.6f, -R * 0.6f, -R * 0.6f, out Cadre dp, loin: 40f, pente: 0.8f, bord: 1.3f)) Depot(s, dp, 1);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.8f; if (Loger(s, 1f, 1f, 7f, Mathf.Sin(a) * 16.5f, Mathf.Cos(a) * 16.5f, out Cadre c, loin: 14f, bord: 1.3f)) MatProjecteur(c.o, c.lacet, 6.5f, s.g); }
        }

        // ============================================================ HÔPITAL ET SUPERMARCHÉ : ABORDS
        void Hopital2(Site s)
        {
            float R = s.p.radius; if (Loger(s, 21f, 12.5f, 2.6f, R * 0.3f, -R * 0.55f, out Cadre pk, loin: 60f, pente: 0.4f, bord: 1.25f)) { Parking(s, pk, 21f, 12.5f, 1); }
            else if (Loger(s, 13.5f, 12.5f, 2.6f, R * 0.3f, -R * 0.55f, out pk, loin: 60f, pente: 0.5f, bord: 1.25f)) Parking(s, pk, 13.5f, 12.5f, 1);
            if (Loger(s, 9.4f, 7f, 3f, -R * 0.35f, -R * 0.4f, out Cadre tr, loin: 60f, bord: 1.2f)) Brancards(s, tr);
            foreach (int n in new[] { 3, 2 }) if (Loger(s, n * 6.3f, 9.2f, 3.4f, -R * 0.6f, R * 0.3f, out Cadre t, loin: 60f, pente: 0.6f, bord: 1.2f)) { Alignement(s, t, n); break; }
            if (Loger(s, 6.4f, 10.4f, 3.2f, R * 0.1f, -R * 0.8f, out Cadre sas, loin: 50f, bord: 1.2f)) Sas(s, sas);
            for (int i = 0; i < 2; i++) if (Loger(s, 5.6f, 2.8f, 2.2f, (i == 0 ? 0.7f : -0.7f) * R, R * 0.6f, out Cadre b, loin: 40f, bord: 1.2f)) Benne(s, b, i);
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.6f; if (Loger(s, 1f, 1f, 6f, Mathf.Sin(a) * R * 0.6f, Mathf.Cos(a) * R * 0.6f, out Cadre c, loin: 20f)) MatProjecteur(c.o, c.lacet, 6.4f, s.g); }
        }

        void Supermarche2(Site s)
        {
            float R = s.p.radius; Bati mag = batis.Find(b => new Vector2(b.r.center.x - s.p.position.x, b.r.center.y - s.p.position.z).magnitude < R && Mathf.Max(b.r.width, b.r.height) > 24f);
            foreach (Transform t in Nommes(s.g, "Chariot")) { Eteindre(t); var mb = Dessin(); Chariot(mb, new Vector3(0f, -0.5f, 0f), Quaternion.identity); Fin("Chariot de magasin", mb, s.g, t.position, t.rotation, false); }
            Vector2 v = mag != null ? new Vector2(mag.r.center.x - s.p.position.x, mag.r.yMin - s.p.position.z - 11f) : new Vector2(0f, -R * 0.4f);
            if (mag != null) Enseigne("epicerie", new Vector3(mag.r.center.x, mag.y + mag.haut + 1.15f, mag.r.yMin + 0.5f), 180f, 8.4f, s.g);
            foreach (var (l, p) in new[] { (26f, 16.5f), (21f, 12.5f), (13.5f, 12.5f) }) if (Loger(s, l, p, 2.6f, v.x, v.y, out Cadre c, 0f, 60f, 0.45f, 4.6f, 1.25f)) { Parking(s, c, l, p, 0); break; }
            if (Loger(s, 4.4f, 1.4f, 8f, v.x + 14f, v.y - 6f, out Cadre e, 180f, 40f, 0.4f, 5f, 1.25f))
            {
                var mb = Dessin(); var d = Dur(); B(mb, BE, 0f, 0.1f, 0f, 4f, 0.7f, 1f); B(d, 0, 0f, 0.1f, 0f, 4f, 0.7f, 1f); foreach (float x in new[] { -1.5f, 1.5f }) { B(mb, AC, x, 3.2f, 0f, 0.24f, 6.4f, 0.24f); B(d, 0, x, 3.2f, 0f, 0.24f, 6.4f, 0.24f); } B(mb, VE, 0f, 5.2f, 0f, 3.9f, 2.1f, 0.3f); for (int k = 0; k < 3; k++) B(mb, k == 1 ? JA : BL, 0f, 3.8f - 0.36f * k, 0f, 3f, 0.28f, 0.12f); Fini("Totem", mb, d, s.g, e.o, e.R); foreach (float f in new[] { 0f, 180f }) Enseigne("epicerie", e.o + e.R * Quaternion.Euler(0f, f, 0f) * new Vector3(0f, 5.2f, 0.16f), e.lacet + f, 3.7f, s.g); Eclairer(e.V(0f, 6.6f, 0.8f), 600f, 11f, s.g);
            }
            for (int i = 0; i < 2; i++) if (Loger(s, 4.2f, 3f, 1.6f, (i == 0 ? -0.5f : 0.55f) * R, R * 0.35f, out Cadre dp, loin: 40f)) Depot(s, dp, i); if (Loger(s, 5.6f, 2.8f, 2.2f, R * 0.5f, R * 0.5f, out Cadre b2, loin: 40f)) Benne(s, b2, 0);
        }

        /// Caddie de fil d'acier ; `p` au sol.
        static void Chariot(MeshBuilder mb, Vector3 p, Quaternion q)
        {
            Vector3 V(float x, float y, float z) => p + q * new Vector3(x, y, z); Vector3[] h = { V(-0.27f, 1f, -0.42f), V(0.27f, 1f, -0.42f), V(0.2f, 0.92f, 0.45f), V(-0.2f, 0.92f, 0.45f) }, b = { V(-0.23f, 0.48f, -0.34f), V(0.23f, 0.48f, -0.34f), V(0.17f, 0.55f, 0.4f), V(-0.17f, 0.55f, 0.4f) };
            for (int k = 0; k < 4; k++) { Vector3 a = h[k], c = h[(k + 1) % 4], d = b[k], e = b[(k + 1) % 4]; Barre(mb, AC, a, c, 0.022f); Barre(mb, AC, d, e, 0.018f); int n = k % 2 == 0 ? 6 : 9; for (int i = 0; i < n; i++) Barre(mb, AC, Vector3.Lerp(a, c, i / (float)n), Vector3.Lerp(d, e, i / (float)n), 0.008f); foreach (float t in new[] { 0.33f, 0.66f }) Barre(mb, AC, Vector3.Lerp(a, d, t), Vector3.Lerp(c, e, t), 0.008f); }
            for (int i = 1; i < 6; i++) Barre(mb, AC, Vector3.Lerp(b[0], b[1], i / 6f), Vector3.Lerp(b[3], b[2], i / 6f), 0.008f); Barre(mb, RO, V(-0.27f, 1.03f, -0.5f), V(0.27f, 1.03f, -0.5f), 0.035f);
            foreach (float x in new[] { -0.24f, 0.24f }) { Barre(mb, AC, V(x, 1.02f, -0.5f), V(x, 0.2f, -0.38f), 0.026f); Barre(mb, AC, V(x, 0.2f, -0.4f), V(x * 0.8f, 0.2f, 0.42f), 0.024f); Barre(mb, AC, V(x * 0.8f, 0.2f, 0.42f), V(x * 0.8f, 0.5f, 0.1f), 0.02f); foreach (float z in new[] { -0.38f, 0.4f }) { Vector3 w = V(z > 0f ? x * 0.8f : x, 0.07f, z), e = q * Vector3.right * 0.016f; Tube(mb, NO, w - e, w + e, 0.065f, 0.065f, 10, 1f, true); Barre(mb, AC, w, w + Vector3.up * 0.13f, 0.02f); } }
        }

        /// Aire de stationnement marquée : bitume, bandes, bordures, voitures abandonnées ; genre 0 = magasin (abri à chariots), 1 = hôpital (ambulances).
        void Parking(Site s, Cadre c, float L, float P, int genre)
        {
            float haut = 0f; for (int i = 0; i <= 8; i++) for (int k = 0; k <= 6; k++) haut = Mathf.Max(haut, c.Sol((i / 8f - 0.5f) * L, (k / 6f - 0.5f) * P)); float y = haut + 0.05f; Dalle(c.o, c.lacet, L, P, AS, s.g, y);
            var mb = Dessin(); var d = Dur(); int n = Mathf.FloorToInt((L - 0.6f) / 2.65f); float x0 = -n * 2.65f / 2f; float prof = P > 14f ? 5.2f : 4.8f; void M(float x, float z, float l, float p) => B(mb, BL, x, y + 0.006f, z, l, 0.012f, p);
            foreach (float f in new[] { -1f, 1f }) { for (int i = 0; i <= n; i++) if (Hach(i, f + 2f) > 0.1f) M(x0 + i * 2.65f, f * (P / 2f - 0.35f - prof / 2f), 0.11f, prof); B(mb, BE, 0f, y + 0.03f, f * (P / 2f - 0.02f), L, 0.2f, 0.22f); }
            float zv = 0f; for (int k = 0; k < 2; k++) { float x = (k == 0 ? -0.28f : 0.28f) * L, f = k == 0 ? 1f : -1f; M(x, zv, 1.6f, 0.14f); foreach (float e in new[] { -1f, 1f }) Bloc(mb, BL, new Vector3(x + f * 0.75f, y + 0.006f, zv + e * 0.2f), new Vector3(0.7f, 0.012f, 0.13f), Quaternion.Euler(0f, f * e * 40f, 0f)); }
            for (int k = 0; k < 7; k++) { float x = (Hach(k, 4f) - 0.5f) * (L - 3f), z = (Hach(5f, k) - 0.5f) * (P - 3f); Tube(mb, k % 2 == 0 ? NO : BI, new Vector3(x, y, z), new Vector3(x, y + 0.004f, z), 0.4f + 0.7f * Hach(k, k), 0.35f + 0.6f * Hach(k, k), 14, 2f, true); }
            var voitures = new List<(float x, float z, float r)>(); int pose = 0;
            for (int i = 0; i < n; i++) foreach (float f in new[] { -1f, 1f }) { float x = x0 + (i + 0.5f) * 2.65f, z = f * (P / 2f - 0.4f - prof / 2f); if (genre == 0 && f > 0f && i >= n - 2) continue; float t = Hach(i * 3f + f, L + s.p.radius); if (genre == 1 && f > 0f && i < 2) { Ambulance(mb, d, new Vector3(x, y, z - 0.1f), 180f + (i == 0 ? 2f : -4f)); continue; } if (t < 0.42f && pose < 7) { voitures.Add((x, z, (f > 0f ? 0f : 180f) + (t - 0.2f) * 16f)); pose++; } }
            if (genre == 0)
            {
                // abri à chariots sur deux places
                float x = x0 + (n - 1f) * 2.65f, z = P / 2f - 0.4f - prof / 2f; foreach (float e in new[] { -2.3f, 2.3f }) { foreach (float f in new[] { -1.9f, 1.9f }) { B(mb, VE, x + e, y + 1.1f, z + f, 0.08f, 2.2f, 0.08f); B(d, 0, x + e, y + 1.1f, z + f, 0.1f, 2.2f, 0.1f); } foreach (float h in new[] { 0.4f, 0.8f }) Barre(mb, AC, new Vector3(x + e, y + h, z - 1.9f), new Vector3(x + e, y + h, z + 1.9f), 0.05f); B(d, 0, x + e, y + 0.45f, z, 0.08f, 0.9f, 3.8f); } Bloc(mb, TG, new Vector3(x, y + 2.3f, z), new Vector3(5f, 0.04f, 4.4f), Quaternion.Euler(-5f, 0f, 0f));
                foreach (float e in new[] { -1.4f, 0f, 1.3f }) { int m = e == 0f ? 3 : 6; for (int k = 0; k < m; k++) Chariot(mb, new Vector3(x + e, y, z + 1.4f - 0.3f * k), Quaternion.identity); float l = 0.9f + 0.3f * (m - 1); B(d, 0, x + e, y + 0.5f, z + 1.4f - 0.15f * (m - 1), 0.56f, 1f, l); }
                foreach (var (u, w, r) in new[] { (-L * 0.2f, 0.7f, 60f), (L * 0.12f, -0.9f, 210f) }) { Chariot(mb, new Vector3(u, y, w), Quaternion.Euler(0f, r, 0f)); B(d, 0, u, y + 0.5f, w, 0.6f, 1f, 0.7f); } Chariot(mb, new Vector3(L * 0.02f, y + 0.27f, 0.9f), Quaternion.Euler(0f, 25f, 90f));
            }
            Fini("Marquages et abri", mb, d, s.g, c.o, c.R); int q = 0; string[] ids = { "sf_epave_berline", "covered_car", "sf_epave_suv", "sf_epave_berline2", "sf_epave_pickup" };
            foreach (var (x, z, r) in voitures) { string id = ids[(q++ * 2 + (int)L) % 5]; PropLibrary.Spawn(id, c.V(x, y, z), 0f, id.Contains("pickup") ? 5f : 4.4f, s.g, true, false, Hide)?.transform.Rotate(0f, c.lacet + r, 0f, Space.World); }
            Physics.SyncTransforms(); foreach (float e in new[] { -1f, 1f }) { Vector3 v = c.V(e * (L / 2f - 0.5f), y, 0f); if (Vide(v, new Vector3(0.8f, 5f, 0.8f), c.lacet)) MatProjecteur(v, c.lacet - e * 90f, 6.4f, s.g); }
        }

        static void Ambulance(MeshBuilder mb, MeshBuilder d, Vector3 p, float lacet)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f); Vector3 V(float x, float y, float z) => p + q * new Vector3(x, y, z); void K(int m, float x, float y, float z, float l, float h, float pr) => Bloc(mb, m, V(x, y, z), new Vector3(l, h, pr), q, 2.4f);
            // cellule, cabine à pare-brise incliné, capot
            K(BL, 0f, 1.5f, -0.75f, 2.04f, 1.95f, 3.3f); K(TG, 0f, 2.5f, -0.75f, 1.9f, 0.06f, 3.2f); Quaternion t = q * Quaternion.Euler(0f, 90f, 0f); Profil(mb, BL, new[] { new Vector2(-0.88f, 0.52f), new Vector2(-2.5f, 0.52f), new Vector2(-2.52f, 1f), new Vector2(-1.95f, 1.2f), new Vector2(-1.3f, 2.02f), new Vector2(-0.88f, 2.05f) }, -0.95f, 0.95f, t, p);
            Vector3 g0 = V(0f, 1.24f, 1.93f), g1 = V(0f, 1.95f, 1.36f), x = q * Vector3.right * 0.82f, n = Vector3.Cross(g1 - g0, x).normalized; if (Vector3.Dot(n, q * Vector3.forward) < 0f) n = -n; mb.Quad(VI, g0 - x + n * 0.02f, g0 + x + n * 0.02f, g1 + x * 0.94f + n * 0.02f, g1 - x * 0.94f + n * 0.02f, n);
            foreach (float e in new[] { -1f, 1f }) { K(VI, e * 0.955f, 1.62f, 1.18f, 0.02f, 0.5f, 0.66f); K(RO, e * 1.025f, 1.2f, -0.75f, 0.02f, 0.3f, 3.3f); K(RO, e * 0.955f, 1.05f, 1.6f, 0.02f, 0.2f, 1.4f); K(VI, e * 1.028f, 1.95f, -0.1f, 0.02f, 0.42f, 1f); K(RO, e * 1.03f, 1.92f, -1.65f, 0.02f, 0.5f, 0.16f); K(RO, e * 1.03f, 1.92f, -1.65f, 0.02f, 0.16f, 0.5f); foreach (float z in new[] { -1.5f, 1.65f }) { Vector3 w = V(e * 0.86f, 0.36f, z), u = q * Vector3.right * 0.12f; Tube(mb, NO, w - u, w + u, 0.36f, 0.36f, 18, 1f, true); Tube(mb, TG, w - u * 1.05f, w + u * 1.05f, 0.2f, 0.2f, 12, 1f, true); } K(BL, e * 0.72f, 0.85f, 2.53f, 0.34f, 0.2f, 0.03f); K(NO, e * 1.1f, 1.5f, 1.62f, 0.16f, 0.28f, 0.08f); K(RO, e * 0.93f, 1f, -2.42f, 0.12f, 0.3f, 0.03f); K(VI, e * 0.45f, 1.9f, -2.415f, 0.62f, 0.5f, 0.02f); }
            K(NO, 0f, 0.82f, 2.525f, 0.95f, 0.24f, 0.02f); K(NO, 0f, 0.5f, 2.55f, 1.95f, 0.22f, 0.12f); K(NO, 0f, 0.5f, -2.46f, 2f, 0.16f, 0.14f); K(NO, 0f, 0.45f, 0f, 1.7f, 0.25f, 4.6f); K(NO, 0f, 1.5f, -2.41f, 0.02f, 1.8f, 0.02f); K(BL, 0f, 2.12f, 1.05f, 1.2f, 0.12f, 0.24f); foreach (float e in new[] { -0.4f, 0.4f }) K(VI, e, 2.14f, 1.05f, 0.38f, 0.16f, 0.26f); foreach (float e in new[] { -0.8f, 0.8f }) K(VI, e, 2.58f, -2.2f, 0.26f, 0.12f, 0.2f);
            Bloc(d, 0, V(0f, 1.35f, -0.75f), new Vector3(2.08f, 2.4f, 3.4f), q); Bloc(d, 0, V(0f, 0.8f, 1.7f), new Vector3(1.95f, 0.95f, 1.75f), q); Bloc(d, 0, V(0f, 1.6f, 1.15f), new Vector3(1.8f, 0.9f, 0.6f), q);
        }
    }
}
