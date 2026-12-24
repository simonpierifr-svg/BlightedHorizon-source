using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Plans des lieux (règles de génération 2) : chaque endroit est dessiné d'après son nom, avec ses rues, ses murs et ses bâtiments.
    /// Repère de chaque plan : origine au centre du lieu, x vers la droite, z vers le « devant » (la mer pour les ports).
    /// </summary>
    public partial class WorldGenerator
    {
        sealed class Plan
        {
            public Poi p;
            public int quart;                 // orientation du plan, en quarts de tour
            public float hx, hz;              // demi-côtés de l'emprise à plat
            public Vector2[] portes = System.Array.Empty<Vector2>();    // là où les routes de l'île arrivent
            public (Vector2 a, Vector2 b)[] rues = System.Array.Empty<(Vector2, Vector2)>();
            public Quaternion R => Quaternion.Euler(0f, quart * 90f, 0f);
            public Vector3 V(float x, float z) => p.position + R * new Vector3(x, 0f, z);
        }

        readonly Dictionary<string, Plan> plans = new Dictionary<string, Plan>();

        /// Personnages postés à un endroit précis (pontons, quais) : lieu, position, lacet.
        public readonly List<(string lieu, Vector3 pos, float lacet)> Postes = new List<(string, Vector3, float)>();

        public static float RayonZone(Poi p, float defaut) => p.id == "garde" ? 80f : p.id == "pecheurs" ? 78f : defaut;

        /// Point du monde correspondant à un point du plan d'un lieu (y au-dessus du sol du lieu).
        public Vector3 DuPlan(string id, Vector3 v)
        {
            if (plans.TryGetValue(id, out Plan q)) return q.V(v.x, v.z) + Vector3.up * v.y;
            Poi p = Get(id); return (p != null ? p.position : Vector3.zero) + v;
        }

        /// Position et rotation du plan d'un lieu ; faux si le lieu garde son ancien dessin (vieille sauvegarde) ou n'existe pas.
        public bool PlanDe(string id, out Vector3 position, out Quaternion rotation)
        {
            bool ok = plans.TryGetValue(id, out Plan q);
            position = ok ? q.p.position : Vector3.zero; rotation = ok ? q.R : Quaternion.identity;
            return ok;
        }

        static Vector2 v2(float x, float z) => new Vector2(x, z);

        Plan plan(string id, float hx, float hz, Vector2[] portes, params (Vector2, Vector2)[] rues)
        {
            Poi p = Get(id); if (p == null) return null;
            return plans[id] = new Plan { p = p, hx = hx, hz = hz, portes = portes, rues = rues };
        }

        /// Appelé juste après le choix des lieux, avant les routes : met le terrain à plat et creuse les ports.
        void Tracer()
        {
            plans.Clear(); Postes.Clear();
            if (monde < 2 || !Reel) return;
            plan("garde", 66f, 50f, new[] { v2(0f, -52f), v2(-68f, -14f), v2(68f, -14f) }, (v2(0f, -52f), v2(0f, -14f)), (v2(-68f, -14f), v2(68f, -14f)));
            plan("aerodrome", 84f, 52f, new[] { v2(0f, -54f), v2(-86f, -24f), v2(86f, -24f) }, (v2(0f, -54f), v2(0f, -24f)), (v2(-86f, -24f), v2(86f, -24f)));
            plan("avant_poste_n", 34f, 28f, new[] { v2(0f, -30f), v2(0f, 30f) }, (v2(0f, -30f), v2(0f, -8f)), (v2(0f, 8f), v2(0f, 30f)));
            plan("avant_poste_s", 34f, 28f, new[] { v2(0f, -30f), v2(0f, 30f) }, (v2(0f, -30f), v2(0f, -8f)), (v2(0f, 8f), v2(0f, 30f)));
            plan("bunker", 36f, 32f, new[] { v2(0f, -34f), v2(-38f, -12f), v2(38f, -12f) }, (v2(0f, -34f), v2(0f, -12f)), (v2(-38f, -12f), v2(38f, -12f)));
            plan("harlow", 72f, 60f, new[] { v2(-72f, 0f), v2(72f, 0f), v2(-31f, -60f), v2(31f, -60f), v2(-31f, 60f), v2(31f, 60f) },
                (v2(-72f, 0f), v2(72f, 0f)), (v2(-31f, -60f), v2(-31f, 60f)), (v2(31f, -60f), v2(31f, 60f)));
            plan("village", 56f, 50f, new[] { v2(-56f, 0f), v2(56f, 0f), v2(12f, 50f), v2(-14f, -50f) }, (v2(-56f, 0f), v2(56f, 0f)), (v2(12f, 0f), v2(12f, 50f)), (v2(-14f, -50f), v2(-14f, 0f)));
            plan("ferme", 48f, 42f, new[] { v2(0f, -44f), v2(-50f, -6f), v2(50f, -6f) }, (v2(0f, -44f), v2(0f, -6f)), (v2(-50f, -6f), v2(50f, -6f)));
            plan("ranch", 48f, 42f, new[] { v2(0f, -44f), v2(-50f, -10f), v2(50f, -10f) }, (v2(0f, -44f), v2(0f, -10f)), (v2(-50f, -10f), v2(50f, -10f)));
            plan("pecheurs", 0f, 0f, new[] { v2(0f, -34f), v2(-34f, -14f), v2(34f, -14f) }, (v2(0f, -34f), v2(0f, -14f)), (v2(-34f, -14f), v2(34f, -14f)));
            plan("port", 0f, 0f, new[] { v2(0f, -40f), v2(-46f, -10f), v2(46f, -10f) }, (v2(0f, -40f), v2(0f, -10f)), (v2(-46f, -10f), v2(46f, -10f)));
            plan("terminal", 0f, 0f, new[] { v2(0f, -52f), v2(-56f, -26f), v2(56f, -26f) }, (v2(0f, -52f), v2(0f, -26f)), (v2(-56f, -26f), v2(56f, -26f)));
            Preserver();
            foreach (Plan q in plans.Values)
            {
                bool eau = q.p.id == "pecheurs" || q.p.id == "port" || q.p.id == "terminal";
                if (eau)
                {
                    // le devant regarde la mer la plus proche
                    float mieux = float.MaxValue;
                    for (int k = 0; k < 4; k++)
                    {
                        Quaternion r = Quaternion.Euler(0f, k * 90f, 0f); float s = 0f;
                        for (float u = 45f; u <= 115f; u += 10f) for (float v = -40f; v <= 40f; v += 20f) { Vector3 w = q.p.position + r * new Vector3(v, 0f, u); s += Mathf.Clamp(HeightAt(w.x, w.z), -4f, 12f); }
                        if (s < mieux) { mieux = s; q.quart = k; }
                    }
                    q.p.position.y = 2.3f;
                    bool village = q.p.id == "pecheurs"; float bord = village ? 12f : q.p.id == "port" ? 20f : 30f, large = village ? 46f : q.p.id == "port" ? 48f : 60f;
                    Modeler(q, 130f, (float x, float z, float h) =>
                    {
                        // terre-plein derrière le quai, bassin devant, puis pente douce jusqu'au fond naturel
                        float cote = Smooth(large + 26f, large, Mathf.Abs(x)); if (cote <= 0f) return h;
                        float terre = Smooth(-52f, -34f, z);
                        float sol = village ? Mathf.Lerp(2.3f, -2.7f, Mathf.Clamp01((z - bord) / 17f)) : (z < bord ? 2.3f : -4.6f);
                        if (z <= (village ? bord + 17f : bord)) return Mathf.Lerp(h, sol, cote * terre);
                        float loin = Smooth(125f, 85f, z);
                        return Mathf.Lerp(h, Mathf.Min(h, sol), cote * loin);
                    });
                }
                else
                    Modeler(q, Mathf.Max(q.hx, q.hz) + 26f, (float x, float z, float h) => Mathf.Lerp(h, q.p.position.y, Smooth(22f, 2f, Mathf.Max(Mathf.Abs(x) - q.hx, Mathf.Abs(z) - q.hz))));
            }
        }

        /// Constructions du joueur d'une ancienne partie : là où il a bâti, le lieu garde son ancien dessin.
        public static readonly List<Vector3> Proteger = new List<Vector3>();
        public static int ProtegerGraine = -1;
        static readonly string[] ordre = { "garde", "aerodrome", "avant_poste_n", "avant_poste_s", "bunker", "harlow", "village", "ferme", "ranch", "pecheurs", "port", "terminal" };

        void Preserver()
        {
            // les lieux gardés sont notés dans le numéro de règles (bits 8 et plus) : sauvegarde et invités refont la même île
            for (int i = 0; i < ordre.Length; i++)
            {
                if (!plans.TryGetValue(ordre[i], out Plan q)) continue;
                bool garde = (monde >> (8 + i) & 1) != 0;
                if (ProtegerGraine == seed) foreach (Vector3 v in Proteger) if (Dedans(q, v, 26f)) garde = true;
                if (!garde) continue;
                monde |= 1 << (8 + i); plans.Remove(ordre[i]);
            }
        }

        static bool Dedans(Plan q, Vector3 v, float marge)
        {
            Vector3 l = Quaternion.Inverse(q.R) * (v - q.p.position);
            bool eau = q.p.id == "pecheurs" || q.p.id == "port" || q.p.id == "terminal";
            return eau ? new Vector2(l.x, l.z).magnitude < 80f + marge : Mathf.Abs(l.x) < q.hx + marge && Mathf.Abs(l.z) < q.hz + marge;
        }

        /// Terrain d'un lieu redessiné où rien de sauvage ne pousse ; dans les villages, la verdure reste entre les bâtiments.
        Poi SurPlan(float x, float z)
        {
            foreach (Plan q in plans.Values)
            {
                if (q.p.id == "pecheurs" || q.p.id == "port" || q.p.id == "terminal")
                {
                    Vector3 l = Quaternion.Inverse(q.R) * (new Vector3(x, 0f, z) - q.p.position); float b = q.p.id == "pecheurs" ? 38f : q.p.id == "port" ? 50f : 60f;
                    if (Mathf.Abs(l.x) < b && l.z > -b * 0.9f && l.z < 40f) return q.p;
                    continue;
                }
                bool civil = q.p.id == "harlow" || q.p.id == "village" || q.p.id == "ferme" || q.p.id == "ranch";
                // devant les murs d'une base, le glacis reste dégagé
                if (!Dedans(q, new Vector3(x, 0f, z), civil ? -1f : 9f)) continue;
                if (!civil || !Free(x, z, 1.6f, 1.6f, 1.2f)) return q.p;
            }
            return null;
        }

        /// Un joueur ou un véhicule laissé dans un lieu redessiné est ramené à son entrée.
        public void Degager(ref Vector3 v)
        {
            foreach (Plan q in plans.Values)
            {
                if (!Dedans(q, v, 4f)) continue;
                Vector3 m = q.V(q.portes[0].x, q.portes[0].y); m.y = HeightAt(m.x, m.z) + 0.6f; v = m; return;
            }
        }

        void Modeler(Plan q, float r, System.Func<float, float, float, float> f)
        {
            int cx = Mathf.RoundToInt(Gi(q.p.position.x)), cz = Mathf.RoundToInt(Gi(q.p.position.z)), n = Mathf.CeilToInt(r / Cell); Quaternion inv = Quaternion.Inverse(q.R);
            for (int j = Mathf.Max(0, cz - n); j <= Mathf.Min(heightRes - 1, cz + n); j++)
                for (int i = Mathf.Max(0, cx - n); i <= Mathf.Min(heightRes - 1, cx + n); i++)
                {
                    Vector3 l = inv * new Vector3(-half + i * Cell - q.p.position.x, 0f, -half + j * Cell - q.p.position.z);
                    hm[j, i] = f(l.x, l.z, hm[j, i]);
                }
        }

        /// Où la route qui vient de `autre` entre dans le lieu.
        Vector3? PorteVers(Poi p, Poi autre)
        {
            if (!plans.TryGetValue(p.id, out Plan q)) return null;
            float d = float.MaxValue; Vector3 m = p.position;
            foreach (Vector2 v in q.portes) { Vector3 w = q.V(v.x, v.y); float e = new Vector2(w.x - autre.position.x, w.z - autre.position.z).magnitude; if (e < d) { d = e; m = w; } }
            return m;
        }

        /// Rues intérieures : ajoutées aux routes (donc goudronnées, éclairées, dégagées).
        void Rues()
        {
            foreach (Plan q in plans.Values)
                foreach (var (a, b) in q.rues)
                {
                    int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / 3f)); var l = new List<Vector3>();
                    for (int i = 0; i <= n; i++) { Vector2 v = Vector2.Lerp(a, b, (float)i / n); Vector3 w = q.V(v.x, v.y); w.y = HeightAt(w.x, w.z); l.Add(w); }
                    float pas = size / alphaRes; int r = Mathf.CeilToInt(10f / pas);
                    for (int k = 0; k + 1 < l.Count; k++)
                    {
                        int cx = (int)((l[k].x + half) / pas), cz = (int)((l[k].z + half) / pas);
                        for (int j = Mathf.Max(0, cz - r); j <= Mathf.Min(alphaRes - 1, cz + r); j++)
                            for (int i = Mathf.Max(0, cx - r); i <= Mathf.Min(alphaRes - 1, cx + r); i++)
                            {
                                Vector2 c = new Vector2(-half + (i + 0.5f) * pas, -half + (j + 0.5f) * pas), u = new Vector2(l[k].x, l[k].z), v = new Vector2(l[k + 1].x, l[k + 1].z);
                                float t = Mathf.Clamp01(Vector2.Dot(c - u, v - u) / Mathf.Max(0.01f, (v - u).sqrMagnitude)), d = (c - Vector2.Lerp(u, v, t)).magnitude;
                                if (d < roadDist[j, i]) roadDist[j, i] = d;
                            }
                    }
                    Roads.Add(l);
                }
        }

        // ------------------------------------------------------------ outils de plan
        bool nef;                     // église : toujours couverte d'un toit à deux pans
        float partRuines = 0.45f;     // part de bâtiments effondrés : aucun dans un lieu habité ou tenu
        float niveau = float.NaN;      // hauteur de plancher imposée (maison sur pilotis)

        /// Bâtiment visitable placé dans le repère du plan. `face` : côté de la porte (0 = +z, 1 = +x, 2 = -z, 3 = -x).
        GameObject Bat(Plan q, string nom, float x, float z, float w, float d, float h, int face, Material mur, Usage u, Transform g)
        {
            Vector3 c = q.V(x, z); int k = (q.quart + face + 2) % 4, f = footprints.Count, b = batis.Count;
            GameObject go = Hollow(nom, c.x, c.z, w, d, h, mur, mRoof, u, g);
            go.transform.rotation = Quaternion.Euler(0f, k * 90f, 0f);
            if (k % 2 == 1) { Rect e = footprints[f]; footprints[f] = new Rect(c.x - e.height / 2f, c.z - e.width / 2f, e.height, e.width); }
            for (int i = b; i < batis.Count; i++) Pivoter(batis[i], k);
            return go;
        }

        static void Pivoter(Bati b, int k)
        {
            for (; k > 0; k--)
            {
                Vector2 c = b.r.center; float w = b.r.width; var m = b.murs;
                List<Vector4> Inverse(List<Vector4> l) { var s = new List<Vector4>(); foreach (Vector4 o in l) s.Add(new Vector4(w - o.x, o.y, o.z, o.w)); return s; }
                b.murs = new[] { m[3], m[2], Inverse(m[0]), Inverse(m[1]) };
                b.r = new Rect(c.x - b.r.height / 2f, c.y - w / 2f, b.r.height, w);
            }
        }

        float Lac(Plan q, float lacet) => q.quart * 90f + lacet;
        Vector3 Au(Plan q, float x, float z) { Vector3 v = q.V(x, z); v.y = SolAt(v.x, v.z); return v; }

        GameObject Objet(Plan q, string id, float x, float z, float lacet, Transform g, bool solide = true)
        {
            if (!PropLibrary.Has(id)) return null;
            Vector3 p = Au(q, x, z), v = Encombrement(id); float e = Mathf.Max(v.x, v.y);
            // les véhicules n'ont pas tous été modélisés en mètres : on impose leur longueur réelle
            float reel = id == "sf_camion_ural" ? 7.4f : id.Contains("pickup") ? 5.3f : id.StartsWith("sf_epave") || id == "covered_car" ? 4.6f : 0f;
            if (reel > 0f) e = reel;
            footprints.Add(new Rect(p.x - e / 2f, p.z - e / 2f, e, e));
            if (reel > 0f) return PropLibrary.Spawn(id, p, Lac(q, lacet) + Avant(id), reel, g, solide, false, Hide);
            return PropLibrary.SpawnNative(id, p, Lac(q, lacet) + Avant(id), g, solide, Hide);
        }

        void Poste(Plan q, float x, float z, float lacet, bool hostile) => SoldierPosts.Add(new Post { pos = Au(q, x, z), yaw = Lac(q, lacet), hostile = hostile, zone = q.p.id });
        void Installe(string kind, Plan q, float x, float z, float lacet) { Vector3 p = Au(q, x, z); Fixtures.Add(new Fixture { kind = kind, pos = p, yaw = Lac(q, lacet) }); footprints.Add(new Rect(p.x - 2f, p.z - 2f, 4f, 4f)); }

        /// Enseigne au-dessus de la porte d'un bâtiment, à `haut` mètres.
        void Facade(Plan q, string cle, float x, float z, float d, int face, float haut, float l, Transform g)
        {
            Vector3 dehors = q.R * (Quaternion.Euler(0f, face * 90f, 0f) * Vector3.forward), p = q.V(x, z) + dehors * (d / 2f + 0.24f); p.y = HeightAt(q.V(x, z).x, q.V(x, z).z) + haut;
            Enseigne(cle, p, Lac(q, face * 90f), l, g);
        }

        void Store(Plan q, float x, float z, float d, int face, float l, int couleur, Transform g)
        {
            Vector3 dehors = q.R * (Quaternion.Euler(0f, face * 90f, 0f) * Vector3.forward), p = q.V(x, z) + dehors * (d / 2f + 0.14f); p.y = HeightAt(p.x, p.z) + 0.1f;
            Marquise(p, Lac(q, face * 90f), l, couleur, g);
        }

        List<Vector3> Contour(Plan q, float x0, float z0, float x1, float z1) => new List<Vector3> { q.V(x0, z1), q.V(x1, z1), q.V(x1, z0), q.V(x0, z0), q.V(x0, z1) };

        /// Grillage scanné le long d'une ligne brisée, ouvert là où passe une route.
        void Grillage(List<Vector3> pts, Transform g)
        {
            const float pas = 1.93f; if (!PropLibrary.Has("modular_chainlink_fence__pan")) { Rempart(pts, Mur_.Tole, 2.2f, g); return; }
            for (int e = 0; e + 1 < pts.Count; e++)
            {
                Vector3 a = pts[e], b = pts[e + 1]; a.y = b.y = 0f; int n = Mathf.RoundToInt((b - a).magnitude / pas); Vector3 d = (b - a) / n; float lacet = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = a + d * i, m = p + d / 2f; p.y = HeightAt(p.x, p.z); m.y = Mathf.Min(p.y, HeightAt((p + d).x, (p + d).z)); if (p.y < 0.6f || RoadDistAt(p.x, p.z) < 4.4f) continue;
                    PropLibrary.SpawnNative("modular_chainlink_fence__poteau", p - Vector3.up * 0.12f, lacet, g, true, Hide); footprints.Add(new Rect(p.x - 1f, p.z - 1f, 2f, 2f));
                    if (RoadDistAt(m.x + d.x / 2f, m.z + d.z / 2f) > 4.4f) PropLibrary.SpawnNative("modular_chainlink_fence__pan", m - Vector3.up * 0.06f, lacet, g, true, Hide);
                }
            }
        }

        void Trottoirs(Plan q, Transform g)
        {
            // bordures et dalles de part et d'autre de chaque rue, interrompues aux croisements
            var mb = Dessin(); const float demi = 3.6f, l = 2.4f;
            foreach (var (a, b) in q.rues)
            {
                Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x); float L = (b - a).magnitude;
                foreach (float s in new[] { -1f, 1f })
                    for (float t = 0.5f; t < L - 1f; t += 2f)
                    {
                        Vector2 c = a + d * (t + 1f) + n * s * (demi + l / 2f); bool libre = true;
                        foreach (var (e, f) in q.rues) { if (e == a && f == b) continue; Vector2 u = f - e; float k = Mathf.Clamp01(Vector2.Dot(c - e, u) / u.sqrMagnitude); if ((c - (e + u * k)).magnitude < demi + 1.2f) libre = false; }
                        if (!libre) continue;
                        Quaternion r = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
                        Bloc(mb, BE, new Vector3(c.x, -0.08f, c.y), new Vector3(l, 0.42f, 1.985f), r, 3f); Vector2 bo = a + d * (t + 1f) + n * s * (demi - 0.02f); Bloc(mb, PL, new Vector3(bo.x, -0.07f, bo.y), new Vector3(0.18f, 0.46f, 1.96f), r);
                    }
            }
            Fin("Trottoirs", mb, g, q.p.position, q.R);
        }

        // ============================================================ BASE DE LA GARDE
        void BaseDeLaGarde(Plan q, Transform g)
        {
            Rempart(Contour(q, -64f, -48f, 64f, 48f), Mur_.Beton, 4.2f, g);
            Portail(Au(q, 0f, -48f), Lac(q, 180f), 9f, 4.2f, g, "garde"); Portail(Au(q, -64f, -14f), Lac(q, 270f), 9f, 4.2f, g, "zone"); Portail(Au(q, 64f, -14f), Lac(q, 90f), 9f, 4.2f, g, "zone");
            foreach (var (x, z, l) in new[] { (-59f, 43f, 315f), (59f, 43f, 45f), (59f, -43f, 135f), (-59f, -43f, 225f) }) Mirador(Au(q, x, z), Lac(q, l), false, "garde", g);
            foreach (var (x, z, l) in new[] { (5.5f, -44f, 180f), (-5.5f, -44f, 180f), (-60f, -9f, 270f), (60f, -9f, 90f), (36f, -3f, 180f), (-22f, 14f, 0f), (14f, 14f, 0f) }) Poste(q, x, z, l, false);
            // piste, aire de trafic, quatre grands hangars à la suite, tour
            Piste(Au(q, 0f, 34f), Lac(q, 90f), 118f, 17f, 9, g); Dalle(Au(q, -9f, 20.4f), Lac(q, 90f), 10.2f, 84f, BE, g, 0.06f);
            for (int i = 0; i < 4; i++) { float x = -43f + i * 18.5f; Hangar(Au(q, x, 4.5f), Lac(q, 180f), 17f, 21f, 8.4f, new[] { 0.9f, 0.35f, 1f, 0.15f }[i], i + 1, g, VE, i % 2 == 0 ? TV : TG); }
            Objet(q, "sf_camion_ural", -43f, 6f, 8f, g); Objet(q, "sf_camion_ural", -6f, 3f, 180f, g); Helicoptere(Au(q, -24.5f, 7f), Lac(q, 0f), g);
            foreach (var (x, z) in new[] { (-49f, -3f), (-37.5f, -2f), (-30f, -3f), (-19f, -2.5f), (-12f, -3f), (6f, -3f), (18f, -2f), (14f, 10f) }) { Objet(q, "old_military_crate", x, z, x * 7f, g); Objet(q, x > 0f ? "Barrel_01" : "steel_frame_shelves_01", x + 1.7f, z + 0.2f, 0f, g); }
            TourDeControle(Au(q, 29f, 13f), Lac(q, 180f), 12f, g); Manche(Au(q, 40f, 23f), 40f, g);
            AvionLeger(Au(q, 14f, 20.5f), Lac(q, 65f), VE, g); if (PropLibrary.Has("bh_avion")) Objet(q, "bh_avion", -40f, 33f, 78f, g);
            Helisurface(Au(q, 52f, 13f), Lac(q, 0f), g); Helicoptere(Au(q, 52f, 13f) + Vector3.up * 0.1f, Lac(q, 210f), g);
            Radar(Au(q, 44f, 27f - 24f), Lac(q, 0f), g);
            // casernements le long de la rue, état-major, armurerie
            Bat(q, "Caserne", -47f, -26.5f, 22f, 10f, 6.6f, 0, mConcrete, Usage.Bureau, g); Bat(q, "Caserne", -21f, -26.5f, 22f, 10f, 6.6f, 0, mConcrete, Usage.Bureau, g);
            Bat(q, "État-major", 18f, -26.5f, 18f, 11f, 9.8f, 0, mPlaster, Usage.Bureau, g); Facade(q, "garde", 18f, -26.5f, 11f, 0, 3.9f, 6f, g);
            Bat(q, "Infirmerie", 38f, -26f, 13f, 9f, 3.4f, 0, mPlaster, Usage.Hopital, g); Bat(q, "Atelier mécanique", 54f, -27f, 12f, 11f, 5f, 0, mMetal, Usage.Atelier, g);
            for (int i = 0; i < 7; i++) { Vector3 t = Au(q, -52f + i * 6.4f, -39f); footprints.Add(new Rect(t.x - 2.6f, t.z - 2.6f, 5.2f, 5.2f)); PropLibrary.Spawn("sf_tente_militaire", t, Lac(q, 0f), 4.8f, g, true, false, Hide); }
            Citerne(Au(q, 30f, -40f), Lac(q, 90f), VE, g); Citerne(Au(q, 40f, -40f), Lac(q, 90f), VE, g); Cuve(Au(q, 53f, -40f), 3.2f, 5.4f, BL, g);
            Objet(q, "sf_camion_ural", 13f, -40f, 90f, g); Objet(q, "portable_generator", 24f, -36f, 0f, g);
            // place d'armes : comptoir, recycleurs, mât
            Halle(Au(q, 45f, -4.5f), Lac(q, 90f), 6f, 12f, 3f, TV, g); Installe("comptoir", q, 45f, -4.5f, 180f); Installe("recycleur", q, 40.5f, -3.5f, 180f); Installe("recycleur", q, 49.5f, -3.5f, 180f);
            Mat(Au(q, 27f, -6f), 9f, g);
        }

        void Mat(Vector3 p, float h, Transform g)
        {
            var mb = Dessin(); Tube(mb, BE, Vector3.down * 0.3f, Vector3.up * 0.4f, 0.7f, 0.6f, 14, 2f, true); Tube(mb, BL, Vector3.zero, Vector3.up * h, 0.07f, 0.045f, 10);
            for (int k = 0; k < 9; k++) { float y0 = 0.08f * Mathf.Sin(k * 0.8f), y1 = 0.08f * Mathf.Sin((k + 1) * 0.8f); Vector3 a = new Vector3(0.06f + k * 0.2f, h - 0.15f - k * 0.05f, y0), b = new Vector3(0.26f + k * 0.2f, h - 0.2f - k * 0.05f, y1); int c = k < 3 ? VE : k < 6 ? BL : RO; foreach (float s in new[] { -1f, 1f }) mb.Quad(c, a, b, b + Vector3.down * 1.15f, a + Vector3.down * 1.15f, Vector3.forward * s); }
            Fin("Mât des couleurs", mb, g, p, Quaternion.Euler(0f, 35f, 0f));
        }

        // ============================================================ AÉRODROME
        void Aerodrome(Plan q, Transform g)
        {
            Grillage(Contour(q, -82f, -50f, 82f, 50f), g);
            Enseigne("aerodrome", Au(q, 12f, -51.4f) + Vector3.up * 2.6f, Lac(q, 180f), 7.2f, g, true);
            Piste(Au(q, 0f, 32f), Lac(q, 90f), 156f, 21f, 7, g); Dalle(Au(q, -18f, 16f), Lac(q, 90f), 11f, 116f, BE, g, 0.06f); foreach (float x in new[] { -70f, 34f }) Dalle(Au(q, x, 19f), Lac(q, 0f), 9f, 6f, BE, g, 0.055f);
            for (int i = 0; i < 3; i++) Hangar(Au(q, -62f + i * 25f, -2.5f), Lac(q, 180f), 23f, 25f, 10.5f, new[] { 1f, 0.5f, 0.85f }[i], i + 1, g, new[] { RO, VE, BL }[i], new[] { TG, TO, TG }[i]);
            AvionLeger(Au(q, -62f, -3f), Lac(q, 0f), RO, g); AvionLeger(Au(q, -40f, 16f), Lac(q, 30f), JA, g); AvionLeger(Au(q, 2f, 16f), Lac(q, -48f), RO, g); if (PropLibrary.Has("bh_avion")) { GameObject a = Objet(q, "bh_avion", 38f, 33f, 60f, g); if (a != null) { a.transform.rotation = Quaternion.Euler(4f, 0f, 6f) * a.transform.rotation; Poser(a, 0.3f); } }
            Bat(q, "Aérogare", 28f, -6f, 28f, 12f, 6.8f, 0, mPlaster, Usage.Bureau, g); Facade(q, "aerodrome", 28f, -6f, 12f, 0, 4.1f, 9f, g);
            TourDeControle(Au(q, 53f, -5f), Lac(q, 180f), 14.4f, g); Manche(Au(q, 70f, 18f), 70f, g);
            Room(Au(q, 70f, -8f), 8f, 6f, 3.4f, Lac(q, 180f), mBunker, g, 1, "salle_verte", 2);
            // côté rue : fret, garage, dépôt de carburant, parking
            Bat(q, "Fret", -58f, -37f, 24f, 12f, 6f, 0, mMetal, Usage.Entrepot, g); Bat(q, "Fret", -28f, -37f, 20f, 12f, 6f, 0, mMetal, Usage.Entrepot, g); Bat(q, "Atelier avionique", 18f, -36f, 16f, 11f, 4.6f, 0, mBrick, Usage.Atelier, g);
            for (int i = 0; i < 3; i++) Citerne(Au(q, 42f + i * 6f, -38f), Lac(q, 0f), i == 1 ? RO : BL, g, 7f); Cuve(Au(q, 70f, -38f), 4.2f, 6.5f, BL, g);
            foreach (var (id, x) in new[] { ("sf_epave_berline", -8f), ("covered_car", -4.6f), ("sf_epave_suv", 30f) }) Objet(q, id, x, -38f, 0f, g);
            Installe("recycleur", q, 60f, -16f, 0f);
        }

        // ============================================================ AVANT-POSTES
        void AvantPoste(Plan q, Transform g)
        {
            Rempart(Contour(q, -32f, -26f, 32f, 26f), Mur_.Gabions, 2.8f, g);
            Portail(Au(q, 0f, -26f), Lac(q, 180f), 9f, 2.8f, g, "zone"); Portail(Au(q, 0f, 26f), Lac(q, 0f), 9f, 2.8f, g, "zone");
            Mirador(Au(q, -26.5f, 20.5f), Lac(q, 315f), true, q.p.id, g); Mirador(Au(q, 26.5f, -20.5f), Lac(q, 135f), true, q.p.id, g);
            Room(Au(q, 0f, 0f), 8f, 6.5f, 3.4f, Lac(q, 180f), mBunker, g, 1, "salle_verte", 2);
            Hangar(Au(q, -21.5f, -11f), Lac(q, 180f), 13f, 15f, 6.4f, 0.8f, 1, g, VE, TV); Objet(q, "sf_camion_ural", -21.5f, -11f, 0f, g);
            Helisurface(Au(q, 20f, 13f), Lac(q, 0f), g); Helicoptere(Au(q, 20f, 13f) + Vector3.up * 0.1f, Lac(q, 140f), g);
            Bat(q, "Baraquement", 14f, -14f, 13f, 7f, 3.3f, 3, mMetal, Usage.Bureau, g);
            for (int i = 0; i < 3; i++) { Vector3 t = Au(q, -25f + i * 6.2f, 8f); footprints.Add(new Rect(t.x - 2.6f, t.z - 2.6f, 5.2f, 5.2f)); PropLibrary.Spawn("sf_tente_militaire", t, Lac(q, 0f), 4.8f, g, true, false, Hide); }
            Pylone(Au(q, -9f, 18f), 24f, g); Citerne(Au(q, -18f, 19f), Lac(q, 90f), VE, g, 4.6f, 1f);
            foreach (var (x, z, l) in new[] { (7f, -20f, 180f), (-7f, 20f, 0f), (9f, 3f, 90f) }) { Vector3 s = Au(q, x, z); Sandbags(s.x, s.z, Lac(q, l + 90f), g); Poste(q, x + 1.4f, z + 1.2f, l, true); }
            Poste(q, -8f, -4f, 270f, true); Installe("recycleur", q, 28f, -3f, 270f);
            foreach (var (x, z) in new[] { (-28f, 2f), (24f, -4f), (10f, 21f), (-14f, -20f) }) { Objet(q, "old_military_crate", x, z, x * 9f, g); Objet(q, "wooden_crate_01", x + 1.3f, z + 0.3f, 12f, g); }
        }

        void Pylone(Vector3 p, float h, Transform g)
        {
            var mb = Dessin(); B(mb, BE, 0f, 0f, 0f, 2.2f, 0.7f, 2.2f); Treillis(mb, RO, Vector3.zero, Vector3.up * h * 0.5f, 1.1f, 0.09f); Treillis(mb, BL, Vector3.up * h * 0.5f, Vector3.up * h, 0.8f, 0.08f); Barre(mb, AC, Vector3.up * h, Vector3.up * (h + 3f), 0.05f);
            for (int k = 0; k < 3; k++) { Quaternion q = Quaternion.Euler(0f, k * 120f + 20f, 0f); Tube(mb, BL, q * new Vector3(0f, h * (0.6f + 0.13f * k), 0.5f), q * new Vector3(0f, h * (0.6f + 0.13f * k), 0.85f), 0.65f, 0.65f, 18, 2f, true); Fil(mb, AC, Vector3.up * h * 0.95f, q * Vector3.forward * h * 0.32f, 0.03f); B(mb, BE, (q * Vector3.forward * h * 0.32f).x, 0.05f, (q * Vector3.forward * h * 0.32f).z, 0.7f, 0.5f, 0.7f); }
            Fin("Pylône radio", mb, g, p, Quaternion.identity); footprints.Add(new Rect(p.x - 1.3f, p.z - 1.3f, 2.6f, 2.6f));
        }

        // ============================================================ BUNKER DE VAUCLAIR
        void FortDeVauclair(Plan q, Transform g)
        {
            Rempart(Contour(q, -34f, -30f, 34f, 30f), Mur_.Beton, 5f, g);
            Portail(Au(q, 0f, -30f), Lac(q, 180f), 9f, 5f, g, "zone"); Portail(Au(q, -34f, -12f), Lac(q, 270f), 9f, 5f, g); Portail(Au(q, 34f, -12f), Lac(q, 90f), 9f, 5f, g);
            Room(Au(q, 0f, 10f), 16f, 13f, 4.4f, Lac(q, 0f), mBunker, g, 2, "salle_bleue", 2); Room(Au(q, 0f, 12.6f), 7f, 4.8f, 3.2f, Lac(q, 0f), mBunker, g, 3, "salle_rouge", 3);
            foreach (var (x, z, l) in new[] { (-26f, 22f, 315f), (26f, 22f, 45f), (-26f, -23f, 225f), (26f, -23f, 135f) }) { Blockhaus(Au(q, x, z), Lac(q, l), g); Poste(q, x * 0.78f, z * 0.78f, l, true); }
            Mirador(Au(q, 13.5f, 23f), Lac(q, 0f), true, "bunker", g); Mirador(Au(q, -13.5f, 23f), Lac(q, 0f), true, "bunker", g);
            CanonAA(Au(q, -20f, 4f), Lac(q, 300f), g); CanonAA(Au(q, 20f, 4f), Lac(q, 60f), g); Radar(Au(q, 27f, 5f), 0f, g);
            Bat(q, "Casernement", -17f, -22f, 13f, 7f, 3.4f, 0, mBunker, Usage.Bureau, g); Bat(q, "Magasin aux vivres", 15f, -22f, 10f, 7f, 3.4f, 0, mBunker, Usage.Entrepot, g);
            // dents de dragon devant l'entrée
            var mb = Dessin(); for (int i = 0; i < 22; i++) for (int j = 0; j < 2; j++) { float x = -33f + i * 3f + j * 1.5f, z = -35f - j * 2.4f; if (Mathf.Abs(x) < 6f) continue; Vector3 w = q.V(x, z); float y = HeightAt(w.x, w.z) - q.p.position.y; Tube(mb, BE, new Vector3(x, y - 0.4f, z), new Vector3(x, y + 1f, z), 0.85f, 0.32f, 4, 2f, true); }
            Fin("Dents de dragon", mb, g, q.p.position, q.R);
            Objet(q, "sf_camion_ural", -26f, -5f, 90f, g); Poste(q, -4.5f, 0f, 180f, true); Poste(q, 4.5f, 0f, 180f, true);
        }

        void Blockhaus(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); const float W = 6f, D = 5f, H = 2.6f; Quaternion Q(int c) => Quaternion.Euler(0f, c * 90f, 0f);
            B(mb, BE, 0f, -0.2f, 0f, W + 1f, 0.6f, D + 1f, 3f); B(mb, BE, 0f, H + 0.35f, 0f, W + 1.4f, 0.7f, D + 1.4f, 3f); B(mb, BE, 0f, H + 0.85f, 0f, W - 0.6f, 0.4f, D - 0.6f, 3f);
            for (int c = 0; c < 4; c++) { float l = c % 2 == 0 ? W : D, e = (c % 2 == 0 ? D : W) / 2f; if (c == 2) { foreach (float s in new[] { -1f, 1f }) Bloc(mb, BE, Q(c) * new Vector3(s * (l / 4f + 0.3f), H / 2f, e - 0.3f), new Vector3(l / 2f - 0.6f, H, 0.6f), Q(c), 3f); continue; } Bloc(mb, BE, Q(c) * new Vector3(0f, 0.65f, e - 0.3f), new Vector3(l, 1.3f, 0.6f), Q(c), 3f); Bloc(mb, BE, Q(c) * new Vector3(0f, H - 0.42f, e - 0.3f), new Vector3(l, 0.84f, 0.6f), Q(c), 3f); foreach (float s in new[] { -1f, 0f, 1f }) Bloc(mb, BE, Q(c) * new Vector3(s * (l / 2f - 0.3f), H / 2f, e - 0.3f), new Vector3(0.6f, H, 0.6f), Q(c), 3f); }
            Barre(mb, AC, new Vector3(-1.4f, 1.55f, D / 2f - 1.1f), new Vector3(-1.4f, 1.6f, D / 2f + 0.5f), 0.08f);
            Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Blockhaus", mb, g, p, r); Emprise(p, r, W + 1.4f, D + 1.4f); dalles.Add((p + Vector3.up * 0.1f, r, W - 1f, D - 1f)); PropLibrary.SpawnNative("ammo_box", p + r * new Vector3(1.6f, 0.1f, 1f), lacet + 20f, g, true, Hide);
        }

        void CanonAA(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); for (int k = 0; k < 20; k++) { if (k == 9 || k == 10) continue; Quaternion q = Quaternion.Euler(0f, k * 18f, 0f); Bloc(mb, BE, q * new Vector3(0f, 0.4f, 3.7f), new Vector3(1.25f, 1.3f, 0.5f), q, 3f); }
            Tube(mb, BE, Vector3.down * 0.4f, Vector3.up * 0.08f, 3.6f, 3.6f, 24, 3f, true); Tube(mb, VE, Vector3.zero, Vector3.up * 0.9f, 0.8f, 0.5f, 16, 2f, true); B(mb, VE, 0f, 1.35f, 0f, 1.3f, 0.7f, 1.7f); Bloc(mb, VE, new Vector3(0f, 1.7f, 1f), new Vector3(2f, 1.3f, 0.06f), Quaternion.Euler(-18f, 0f, 0f));
            foreach (float s in new[] { -0.36f, 0.36f }) { Tube(mb, NO, new Vector3(s, 1.6f, 0.4f), new Vector3(s, 3.7f, 3.9f), 0.075f, 0.05f, 10); Tube(mb, NO, new Vector3(s, 3.7f, 3.9f), new Vector3(s, 3.86f, 4.16f), 0.1f, 0.12f, 10); } B(mb, NO, 0f, 1.1f, -1.2f, 0.5f, 0.1f, 0.5f);
            Fin("Canon antiaérien", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); footprints.Add(new Rect(p.x - 4f, p.z - 4f, 8f, 8f));
        }

        // ============================================================ VILLAGE DE PÊCHEURS
        void VillagePecheurs(Plan q, Transform g)
        {
            const float Y = 1.35f; Vector3 M(float x, float z) { Vector3 v = q.V(x, z); v.y = 0f; return v; }
            // grand ponton, deux traverses, plate-forme du bout
            Ponton(M(0f, 13.5f), M(0f, 74f), 3.4f, Y, g); foreach (float z in new[] { 34f, 56f }) { Ponton(M(-1.7f, z), M(-35f, z), 2.6f, Y, g); Ponton(M(1.7f, z), M(35f, z), 2.6f, Y, g); }
            // maisons sur pilotis : leur terrasse touche la traverse, la porte la regarde
            var maisons = new[] { (-10f, 34f, 1), (-22f, 34f, -1), (-31f, 34f, 1), (11f, 34f, -1), (21f, 34f, 1), (31f, 34f, -1), (-12f, 56f, -1), (-24f, 56f, 1), (13f, 56f, 1), (25f, 56f, -1) };
            for (int i = 0; i < maisons.Length; i++)
            {
                var (x, z, s) = maisons[i]; float w = 6.4f + (i * 7 % 3) * 0.6f, d = 5.6f, cz = z + s * (1.3f + 4.35f); Vector3 c = M(x, cz);
                bool droit = q.quart % 2 == 0; Plateforme(c, droit ? w + 1.9f : 8.7f, droit ? 8.7f : w + 1.9f, Y, ((s > 0 ? 2 : 0) + q.quart) % 4, g);
                niveau = Y + 0.06f; Material m = mBardage == null ? mPlanks : i % 3 == 0 ? mPlanks : i % 3 == 1 ? mBardageUse : mBardage; Bat(q, "Maison sur pilotis", x, cz + s * 1.05f, w, d, 3.2f, s > 0 ? 2 : 0, m, Usage.Maison, g); niveau = float.NaN;
                Vector3 lan = M(x + w / 2f - 0.2f, z + s * 1.7f) + Vector3.up * (Y + 0.02f); PropLibrary.Spawn("wooden_lantern_01", lan, i * 40f, 0.34f, g, false, true, Hide); if (i % 2 == 0) Eclairer(lan + Vector3.up * 0.4f, 500f, 9f, g);
                string id = new[] { "wine_barrel_01", "wicker_basket_01", "wooden_bucket_01", "plastic_crate_02", "wooden_crate_01" }[i % 5]; PropLibrary.SpawnNative(id, M(x - w / 2f, z + s * 2f) + Vector3.up * Y, i * 31f, g, true, Hide);
                BarqueAFlot(M(x + (i % 2 == 0 ? 4.6f : -4.6f), z - s * 2.6f), Lac(q, 90f + i * 5f % 9f), i % 3, g);
            }
            // bout du ponton : pêcherie, treuil, grand bateau
            Plateforme(M(0f, 78.5f), q.quart % 2 == 0 ? 13f : 9f, q.quart % 2 == 0 ? 9f : 13f, Y, (2 + q.quart) % 4, g); niveau = Y + 0.06f; Bat(q, "Pêcherie", 0f, 79.8f, 9f, 5.6f, 3.2f, 2, mBardageUse != null ? mBardageUse : mPlanks, Usage.Entrepot, g); niveau = float.NaN; Enseigne("pecherie", M(0f, 76.6f) + Vector3.up * (Y + 3.5f), Lac(q, 180f), 5f, g);
            Chalutier(M(5.4f, 67f), Lac(q, 4f), VE, g, 12f); Chalutier(M(-5.6f, 46f), Lac(q, 184f), BL, g, 11f);
            foreach (var (x, z, l) in new[] { (1.1f, 26f, 90f), (-1.1f, 41f, 270f), (1.1f, 62f, 90f) }) Casiers(M(x, z) + Vector3.up * Y, Lac(q, l), 6, g);
            // rive : halle au poisson, fumoir, filets, barques tirées, cabanes
            Halle(Au(q, 0f, 2f), Lac(q, 90f), 7f, 12f, 3f, BA, g); Installe("comptoir", q, 0f, 2f, 180f); Installe("recycleur", q, -10f, -4f, 90f); Etal(Au(q, 4.4f, 0.6f), Lac(q, 180f), VE, g); Etal(Au(q, -4.4f, 0.6f), Lac(q, 180f), RO, g);
            Bat(q, "Fumoir", 17f, 4f, 6f, 5f, 3.3f, 3, mPlanks, Usage.Atelier, g); FumoirCheminee(Au(q, 17f, 4f), g); Bat(q, "Cabane de pêcheur", -19f, 3f, 7f, 6f, 3.2f, 0, mPlanks, Usage.Maison, g); Bat(q, "Capitainerie", 27f, -4f, 8f, 7f, 6.4f, 3, mPlaster, Usage.Bureau, g); Facade(q, "capitainerie", 27f, -4f, 7f, 3, 3.7f, 4.6f, g);
            Bat(q, "Cabane de pêcheur", -20f, -22f, 8f, 6.5f, 3.2f, 0, mPlaster, Usage.Maison, g); Bat(q, "Cabane de pêcheur", 14f, -22f, 7.5f, 6.5f, 3.2f, 0, mPlanks, Usage.Maison, g); Bat(q, "Maison du passeur", -29f, -4f, 8f, 7f, 6.4f, 1, mPlanks, Usage.Maison, g);
            SechoirFilets(Au(q, -9f, 10.5f), Lac(q, 12f), g); SechoirFilets(Au(q, -16f, 12f), Lac(q, -8f), g); SechoirFilets(Au(q, 9f, 11f), Lac(q, 172f), g); SechoirPoissons(Au(q, 11f, 5f), Lac(q, 90f), g); SechoirPoissons(Au(q, 22f, 9.5f), Lac(q, 0f), g); Casiers(Au(q, 5f, 10f), Lac(q, 20f), 8, g);
            Slip(q, -27f, g);
            Postes.Add(("pecheurs", M(1f, 20f) + Vector3.up * Y, Lac(q, 20f))); Postes.Add(("pecheurs", M(-6f, 34f) + Vector3.up * Y, Lac(q, 160f))); Postes.Add(("pecheurs", M(16f, 34.4f) + Vector3.up * Y, Lac(q, 200f))); Postes.Add(("pecheurs", M(1f, 72f) + Vector3.up * Y, Lac(q, 60f)));
        }

        void FumoirCheminee(Vector3 p, Transform g) { var mb = Dessin(); Tube(mb, RI, Vector3.up * 2f, Vector3.up * 6.6f, 0.24f, 0.24f, 12); Tube(mb, RI, Vector3.up * 6.75f, Vector3.up * 7f, 0.44f, 0.05f, 12); foreach (float a in new[] { 0f, 120f, 240f }) Barre(mb, AC, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.22f + Vector3.up * 6.5f, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.3f + Vector3.up * 6.8f, 0.03f); Fin("Cheminée du fumoir", mb, g, p, Quaternion.identity); }

        /// Cale de halage : rails qui descendent dans l'eau, bateau sur son ber.
        void Slip(Plan q, float x, Transform g)
        {
            var mb = Dessin(); Vector3 o = q.V(x, 0f); float y0 = q.p.position.y; float H(float z) { Vector3 w = q.V(x, z); return HeightAt(w.x, w.z); }
            for (float z = 6f; z < 27f; z += 1f) { Vector3 a = new Vector3(0f, H(z) + 0.1f - y0, z), b = new Vector3(0f, H(z + 1f) + 0.1f - y0, z + 1f); Poutre(mb, BO, a + new Vector3(-1.7f, -0.08f, 0f), a + new Vector3(1.7f, -0.08f, 0f), 0.2f); foreach (float s in new[] { -1.1f, 1.1f }) Barre(mb, RI, a + Vector3.right * s, b + Vector3.right * s, 0.09f); }
            foreach (float z in new[] { 9f, 13f }) { float y = H(z) - y0; BP(mb, BO, 0f, y + 0.35f, z, 3f, 0.24f, 0.3f); foreach (float s in new[] { -1f, 1f }) Poutre(mb, BO, new Vector3(s * 1.4f, y + 0.3f, z), new Vector3(s * 1.25f, y + 1.5f, z), 0.16f); }
            Fin("Cale de halage", mb, g, new Vector3(o.x, y0, o.z), q.R); Vector3 c = q.V(x, 11f); Chalutier(new Vector3(c.x, H(11f) + 1.5f, c.z), Lac(q, 0f), RO, g, 9f); Emprise(c, q.R, 4f, 12f);
        }

        // ============================================================ PORT DE PÊCHE
        void QuaiBeton(Plan q, float x0, float x1, float z, float fond, Transform g)
        {
            float L = x1 - x0; var mb = Dessin(); float y = 0.12f; B(mb, BE, 0f, y - (fond + 2.3f) / 2f, 0f, L, fond + 2.3f, 2.6f, 3.4f); B(mb, PL, 0f, y - 0.1f, 1.22f, L, 0.34f, 0.5f);
            for (float x = -L / 2f + 4f; x < L / 2f; x += 8f) { Tube(mb, RI, new Vector3(x, y, 0.7f), new Vector3(x, y + 0.42f, 0.7f), 0.17f, 0.15f, 12, 2f, true); Tube(mb, RI, new Vector3(x, y + 0.42f, 0.7f), new Vector3(x, y + 0.56f, 0.7f), 0.28f, 0.26f, 12, 2f, true); for (int k = 0; k < 3; k++) Tube(mb, NO, new Vector3(x + 3f, y - 0.9f - k * 0.55f, 1.32f), new Vector3(x + 3f, y - 0.9f - k * 0.55f, 1.62f), 0.44f, 0.44f, 14, 2f, true); }
            for (float x = -L / 2f + 10f; x < L / 2f; x += 24f) for (int k = 0; k < 9; k++) B(mb, JA, x, y - 0.3f - k * 0.32f, 1.42f, 0.55f, 0.05f, 0.12f);     // échelles de quai
            Fin("Quai", mb, g, q.V((x0 + x1) / 2f, z), q.R); Emprise(q.V((x0 + x1) / 2f, z), q.R, L, 2.6f);
        }

        void PortDePeche(Plan q, Transform g)
        {
            QuaiBeton(q, -46f, 46f, 19.2f, 5.4f, g); Vector3 M(float x, float z) { Vector3 v = q.V(x, z); v.y = 0f; return v; }
            for (int i = 0; i < 3; i++) { float x = -30f + i * 30f; Ponton(M(x, 20.4f), M(x, 56f), 3f, 2.15f, g); Chalutier(M(x + 4.6f, 32f + i * 3f), Lac(q, i * 180f), new[] { VE, RO, BL }[i], g, 13.5f + i); if (i != 1) Chalutier(M(x - 4.6f, 47f), Lac(q, 180f), new[] { BL, VE, VE }[i], g, 12f); for (int k = 0; k < 3; k++) BarqueAFlot(M(x + (k % 2 == 0 ? -3.2f : 3.2f), 25f + k * 13f), Lac(q, k * 12f), k, g); Casiers(M(x + 0.8f, 44f) + Vector3.up * 2.15f, Lac(q, 90f), 6, g); }
            Bat(q, "Criée", -26f, 6f, 30f, 13f, 6.5f, 0, mBrick, Usage.Entrepot, g); Facade(q, "criee", -26f, 6f, 13f, 0, 4.4f, 9f, g);
            Bat(q, "Entrepôt frigorifique", 11f, 6f, 22f, 12f, 7.5f, 0, mMetal, Usage.Entrepot, g); Bat(q, "Capitainerie", 34f, 6f, 11f, 9f, 9.8f, 0, mPlaster, Usage.Bureau, g); Facade(q, "capitainerie", 34f, 6f, 9f, 0, 3.9f, 6f, g);
            Bat(q, "Atelier de marine", -34f, -24f, 18f, 12f, 6f, 0, mMetal, Usage.Atelier, g); Bat(q, "Café du port", -13f, -21f, 11f, 9f, 6.6f, 0, mBrick, Usage.Maison, g); Facade(q, "cafe", -13f, -21f, 9f, 0, 3.6f, 5f, g); Store(q, -13f, -21f, 9f, 0, 8f, RO, g);
            Bat(q, "Maison de marin", 13f, -21f, 9f, 8f, 6.4f, 0, mPlaster, Usage.Maison, g); Bat(q, "Maison de marin", 25f, -21f, 8f, 8f, 6.4f, 0, mBrick, Usage.Maison, g); Bat(q, "Maison de marin", 36f, -21f, 9f, 8f, 6.4f, 0, mPlaster, Usage.Maison, g);
            SechoirFilets(Au(q, -4f, 14.6f), Lac(q, 0f), g); SechoirFilets(Au(q, 24f, 14.8f), Lac(q, 0f), g); Casiers(Au(q, 2.5f, 15f), Lac(q, 0f), 9, g); Citerne(Au(q, 43f, -6f + 6f), Lac(q, 0f), RO, g, 5f);
            for (int i = 0; i < 6; i++) Conteneur(q, -40f + i * 3.1f, -35f, 90f, i, i % 3 == 0 ? 2 : 1, g);
            Fixtures.Add(new Fixture { kind = "recycleur", pos = Au(q, 26f, -5f + 2f), yaw = Lac(q, 0f) }); Trottoirs(q, g);
        }

        void Conteneur(Plan q, float x, float z, float lacet, int couleur, int pile, Transform g)
        {
            Vector3 p = Au(q, x, z); for (int k = 0; k < pile; k++) { GameObject c = Piece("Conteneur", p + Vector3.up * (1.3f + 2.6f * k), Quaternion.Euler(0f, Lac(q, lacet) + (k * 1.7f), 0f), new Vector3(6.1f, 2.6f, 2.45f), mContainers[(couleur + k) % 3], g, true); }
            Emprise(p, Quaternion.Euler(0f, Lac(q, lacet), 0f), 6.1f, 2.45f);
        }

        // ============================================================ TERMINAL MARITIME
        void TerminalMaritime(Plan q, Transform g)
        {
            QuaiBeton(q, -58f, 58f, 29.2f, 5.4f, g); Portique(q, -26f, 22f, g); Portique(q, 18f, 22f, g);
            // parc à conteneurs en rangées droites
            for (int r = 0; r < 4; r++) for (int i = 0; i < 9; i++) { float x = -46f + i * 6.9f + (i > 4 ? 6f : 0f), z = -14f + r * 5.4f + (r > 1 ? 3f : 0f); int h = (r * 5 + i * 7 + 3) % 5; if (h > 0) Conteneur(q, x, z, 0f, r + i, Mathf.Min(h, 4), g); }
            Bat(q, "Entrepôt du terminal", -36f, -40f, 28f, 14f, 8f, 0, mMetal, Usage.Entrepot, g); Bat(q, "Entrepôt du terminal", 26f, -40f, 26f, 14f, 8f, 0, mMetal, Usage.Entrepot, g); Bat(q, "Bureaux du port", 47f, -38f, 12f, 10f, 9.8f, 0, mConcrete, Usage.Bureau, g); Facade(q, "capitainerie", 47f, -38f, 10f, 0, 3.9f, 6f, g);
            Vector3 M(float x, float z) { Vector3 v = q.V(x, z); v.y = 0f; return v; } Chalutier(M(38f, 36f), Lac(q, 90f), RO, g, 17f); BarqueAFlot(M(-48f, 34f), Lac(q, 80f), 1, g);
            Grillage(new List<Vector3> { q.V(-58f, 26f), q.V(-58f, -50f), q.V(58f, -50f), q.V(58f, 26f) }, g); Objet(q, "sf_camion_ural", 8f, -18f, 90f, g); Fixtures.Add(new Fixture { kind = "recycleur", pos = Au(q, 40f, -20f), yaw = Lac(q, 180f) }); Mirador(Au(q, -52f, -44f), Lac(q, 225f), false, "terminal", g); SoldierPosts.RemoveAt(SoldierPosts.Count - 1);
        }

        void Portique(Plan q, float x, float z, Transform g)
        {
            var mb = Dessin(); const float H = 21f; foreach (float a in new[] { -6f, 6f }) { foreach (float b in new[] { -6f, 5f }) { B(mb, JA, a, H / 2f + 0.5f, b, 0.9f, H, 0.9f); B(mb, AC, a, 0.45f, b, 1.4f, 0.8f, 2.4f); for (int k = -1; k <= 1; k++) Tube(mb, NO, new Vector3(a - 0.3f, 0.35f, b + k * 0.75f), new Vector3(a + 0.3f, 0.35f, b + k * 0.75f), 0.33f, 0.33f, 12, 2f, true); } B(mb, JA, a, 8f, -0.5f, 0.7f, 0.7f, 11f); B(mb, JA, a, H + 0.6f, -0.5f, 0.9f, 1f, 11.8f); Barre(mb, JA, new Vector3(a, 8.4f, -6f), new Vector3(a, H, 5f), 0.35f); }
            foreach (float a in new[] { -2.2f, 2.2f }) { Treillis(mb, JA, new Vector3(a, H + 1.8f, -15f), new Vector3(a, H + 1.8f, 27f), 1.3f, 0.16f); Barre(mb, AC, new Vector3(a, H + 9f, 1f), new Vector3(a, H + 2.4f, 24f), 0.1f); Barre(mb, AC, new Vector3(a, H + 9f, 1f), new Vector3(a, H + 2.4f, -14f), 0.1f); Barre(mb, JA, new Vector3(a, H + 1f, 5f), new Vector3(a, H + 9f, 1f), 0.4f); Barre(mb, JA, new Vector3(a, H + 1f, -5f), new Vector3(a, H + 9f, 1f), 0.4f); } B(mb, JA, 0f, H + 9f, 1f, 5f, 0.5f, 0.5f); foreach (float b in new[] { -6f, 5f }) B(mb, JA, 0f, H + 0.6f, b, 12f, 0.9f, 0.8f);
            B(mb, BL, 0f, H + 0.4f, 13f, 2f, 1.9f, 2f); B(mb, VI, 0f, H + 0.2f, 14.02f, 1.8f, 1.2f, 0.06f); B(mb, BL, 0f, H + 3.4f, -11f, 4f, 2.6f, 4.6f); foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -2.2f, 2.2f }) Fil(mb, NO, new Vector3(a, H + 1f, 16f + b * 0.4f), new Vector3(a, H - 9.6f, 16f + b), 0.05f); B(mb, RO, 0f, H - 9.8f, 16f, 2.4f, 0.4f, 6f); Escalier(mb, new Vector3(9.2f, 0f, -0.5f), 0f, 12f);
            Fin("Portique à conteneurs", mb, g, Au(q, x, z), q.R); Vector3 c = q.V(x, z); foreach (float a in new[] { -6f, 6f }) { Vector3 w = c + q.R * new Vector3(a, 0f, 0f); Emprise(w, q.R, 2f, 13f); } Emprise(c + q.R * new Vector3(9.2f, 0f, -0.5f), q.R, 5.4f, 3f);
        }

        // ============================================================ HARLOW
        void Harlow(Plan q, Transform g)
        {
            Trottoirs(q, g); foreach (float s in new[] { -1f, 1f }) Enseigne("harlow", Au(q, s * 70f, -s * 6.6f) + Vector3.up * 2.1f, Lac(q, s * 90f), 3.6f, g, true);
            void Boutique(string nom, string cle, float x, float z, float w, float d, float h, int face, Material m, int store, Usage u = Usage.Maison) { Bat(q, nom, x, z, w, d, h, face, m, u, g); Facade(q, cle, x, z, d, face, 3.62f, Mathf.Min(w * 0.72f, 6.6f), g); if (store >= 0) Store(q, x, z, d, face, w * 0.8f, store, g); }
            void Immeuble(float x, float z, float w, float d, float h, int face, Material m) { Bat(q, "Immeuble", x, z, w, d, h, face, m, Usage.Maison, g); Vector3 o = q.R * (Quaternion.Euler(0f, face * 90f, 0f) * Vector3.forward), p = q.V(x, z) + o * (d / 2f + 0.12f); p.y = q.p.position.y; Balcons(p, Lac(q, face * 90f), w, h, g); }
            // place de la mairie
            Dalle(Au(q, 0f, 12.5f), Lac(q, 0f), 26f, 12f, BE, g, 0.09f); Fontaine(Au(q, 0f, 12.8f), g); foreach (var (x, l) in new[] { (-9f, 0f), (9f, 0f), (-9f, 180f), (9f, 180f) }) Objet(q, "painted_wooden_bench", x, l > 0f ? 17.2f : 8.6f, l, g);
            Bat(q, "Mairie", 0f, 26f, 22f, 13f, 10f, 2, mPlaster, Usage.Bureau, g); Mairie(Au(q, 0f, 19.5f), Lac(q, 180f), g); Mat(Au(q, 12.6f, 17f), 8f, g);
            Boutique("Café", "cafe", -19f, 12.5f, 11f, 11f, 9.8f, 2, mBrick, RO); Boutique("Banque", "banque", 19f, 12.5f, 11f, 11f, 9.8f, 2, mConcrete, -1, Usage.Bureau);
            // rue principale, côté sud
            Boutique("Hôtel", "hotel", -15f, -13f, 17f, 12f, 16.4f, 0, mPlaster, VE); Boutique("Épicerie", "epicerie", 1f, -12f, 11f, 10f, 6.6f, 0, mBrick, VE); Immeuble(16.5f, -13f, 15f, 12f, 19.6f, 0, mBrick);
            // quartier ouest
            Boutique("Boulangerie", "boulangerie", -43f, 12f, 11f, 10f, 6.6f, 2, mPlaster, JA); Immeuble(-58f, 13f, 14f, 12f, 16.4f, 2, mConcrete); Bat(q, "Garage", -46f, -13.5f, 17f, 13f, 5.4f, 0, mMetal, Usage.Atelier, g); Facade(q, "garage", -46f, -13.5f, 13f, 0, 4.3f, 8f, g); Boutique("Poste", "poste", -62f, -12f, 11f, 10f, 6.6f, 0, mBrick, -1, Usage.Bureau);
            // quartier est
            Boutique("Cinéma", "cinema", 46f, 15.5f, 16f, 17f, 10f, 2, mBrick, -1, Usage.Bureau); Auvent(Au(q, 46f, 7f), Lac(q, 180f), 12f, g); Boutique("Pharmacie", "pharmacie", 61.5f, 12f, 11f, 10f, 9.8f, 2, mPlaster, VE, Usage.Hopital);
            Bat(q, "Caserne des pompiers", 45.5f, -13.5f, 17f, 13f, 7f, 0, mBrick, Usage.Atelier, g); Facade(q, "pompiers", 45.5f, -13.5f, 13f, 0, 5.2f, 8f, g); Boutique("Gendarmerie", "gendarmerie", 62f, -12.5f, 12f, 11f, 9.8f, 0, mConcrete, -1, Usage.Bureau);
            // rues transversales : église, école, maisons et immeubles
            Eglise(q, 45f, 40f, g); Bat(q, "École", -48f, -40f, 12f, 26f, 7f, 1, mPlaster, Usage.Bureau, g); Vector3 ec = Au(q, -48f, -40f) + q.R * new Vector3(6.24f, 0f, 9f); Enseigne("ecole", ec + Vector3.up * 3.7f, Lac(q, 90f), 5f, g);
            Immeuble(-43.5f, 34f, 13f, 12f, 16.4f, 1, mBrick); Immeuble(-43.5f, 51f, 13f, 12f, 13.1f, 1, mPlaster); Bat(q, "Maison", -20f, 38f, 10f, 9f, 6.4f, 3, mPlaster, Usage.Maison, g); Bat(q, "Maison", -20f, 51f, 9f, 9f, 6.4f, 3, mBrick, Usage.Maison, g); Immeuble(18.5f, 47f, 14f, 12f, 16.4f, 1, mConcrete);
            Bat(q, "Maison", -19.5f, -32f, 10f, 9f, 6.4f, 3, mBrick, Usage.Maison, g); Bat(q, "Maison", -19.5f, -46f, 9f, 9f, 6.4f, 3, mPlaster, Usage.Maison, g); Immeuble(18f, -34f, 15f, 12f, 13.1f, 1, mPlaster); Bat(q, "Maison", 19.5f, -51f, 10f, 9f, 6.4f, 1, mBrick, Usage.Maison, g); Immeuble(44f, -34f, 15f, 12f, 19.6f, 3, mConcrete); Bat(q, "Maison", 42.5f, -51f, 10f, 9f, 6.4f, 3, mPlaster, Usage.Maison, g); Bat(q, "Maison", 60f, 40f, 10f, 9f, 6.4f, 0, mBrick, Usage.Maison, g);
            ChateauDEau(Au(q, 62f, -40f), 13f, BL, g); for (int i = 0; i < 5; i++) if (i != 2) Objet(q, new[] { "sf_epave_berline", "covered_car", "", "sf_epave_pickup", "sf_epave_suv" }[i], -8f + i * 4.4f, -40f, i * 3f, g); Dalle(Au(q, 0f, -40f), Lac(q, 0f), 24f, 14f, BI, g, 0.05f); Objet(q, "korean_public_payphone_01", 12.8f, 7.4f, 180f, g);
            foreach (float x in new[] { -4f, 4f }) Etal(Au(q, x, 51f), Lac(q, 180f), x < 0f ? RO : VE, g); Installe("recycleur", q, 0f, -29f, 180f);
        }

        void Mairie(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); for (int k = 0; k < 4; k++) B(mb, BE, 0f, 0.05f + k * 0.13f, 2.3f - k * 0.34f, 12f - k * 0.5f, 0.16f, 2.6f, 3f); foreach (float x in new[] { -4.4f, -2.2f, 2.2f, 4.4f }) { Tube(mb, PL, new Vector3(x, 0.5f, 1.4f), new Vector3(x, 7f, 1.4f), 0.36f, 0.29f, 18); B(mb, PL, x, 0.6f, 1.4f, 0.95f, 0.26f, 0.95f); B(mb, PL, x, 7.05f, 1.4f, 0.9f, 0.22f, 0.9f); }
            B(mb, PL, 0f, 7.45f, 0.9f, 10.8f, 0.7f, 2.2f); for (int k = 0; k < 12; k++) { float w = 10.8f * (1f - k / 12f); B(mb, PL, 0f, 7.9f + k * 0.17f, 0.9f, w, 0.172f, 2f); }
            // clocheton à horloge sur le toit
            B(mb, PL, 0f, 11.6f, -5.5f, 3f, 3.6f, 3f); Tube(mb, BL, new Vector3(0f, 12.2f, -3.98f), new Vector3(0f, 12.2f, -3.9f), 0.95f, 0.95f, 26, 2f, true); Bloc(mb, NO, new Vector3(0.12f, 12.42f, -3.87f), new Vector3(0.07f, 0.6f, 0.02f), Quaternion.Euler(0f, 0f, -28f)); Bloc(mb, NO, new Vector3(-0.32f, 12.28f, -3.86f), new Vector3(0.05f, 0.75f, 0.02f), Quaternion.Euler(0f, 0f, 75f)); Tube(mb, BA, new Vector3(0f, 13.4f, -5.5f), new Vector3(0f, 16.2f, -5.5f), 2.4f, 0.05f, 4); Barre(mb, AC, new Vector3(0f, 16f, -5.5f), new Vector3(0f, 17.6f, -5.5f), 0.05f);
            Fin("Fronton de la mairie", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Enseigne("mairie", p + Quaternion.Euler(0f, lacet, 0f) * new Vector3(0f, 7.46f, 2.06f), lacet, 3.8f, g); Emprise(p + Quaternion.Euler(0f, lacet, 0f) * Vector3.forward * 2f, Quaternion.Euler(0f, lacet, 0f), 12f, 4f);
        }

        void Auvent(Vector3 p, float lacet, float l, Transform g)
        {
            var mb = Dessin(); B(mb, RO, 0f, 3.05f, 1.3f, l, 0.5f, 2.6f); B(mb, BL, 0f, 3.05f, 2.62f, l - 0.3f, 0.36f, 0.05f); for (int k = 0; k < 18; k++) Corps(mb, JA, Boule(new Vector3(-l / 2f + l * (k + 0.5f) / 18f, 2.78f, 2.4f), 0.06f), 8); foreach (float s in new[] { -1f, 1f }) Barre(mb, AC, new Vector3(s * l * 0.42f, 5f, 0f), new Vector3(s * l * 0.42f, 3.3f, 2.3f), 0.05f); Fin("Auvent", mb, g, p, Quaternion.Euler(0f, lacet, 0f));
        }

        /// Église : nef visitable, contreforts, clocher à flèche contre la façade. La porte regarde la rue de gauche.
        void Eglise(Plan q, float x, float z, Transform g)
        {
            nef = true; Bat(q, "Église", x, z, 11f, 20f, 7.4f, 3, mPlaster, Usage.Maison, g); nef = false; var mb = Dessin();
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 4; k++) { float a = -7.5f + k * 5f; B(mb, BE, a, 2.6f, s * 5.95f, 0.8f, 5.8f, 0.8f); Bloc(mb, BE, new Vector3(a, 5.6f, s * 5.85f), new Vector3(0.82f, 0.9f, 0.7f), Quaternion.Euler(s * 35f, 0f, 0f)); }
            Vector3 o = Au(q, x, z); Fin("Contreforts", mb, g, o, q.R); Clocher(Au(q, x + 2f, z + 8.2f), 17f, g); Emprise(q.V(x + 2f, z + 8.2f), q.R, 4f, 4f); Emprise(q.V(x, z), q.R, 20f, 12.8f); Rempart(new List<Vector3> { q.V(x + 12f, z - 9f), q.V(x + 12f, z + 13f), q.V(x - 6f, z + 13f) }, Mur_.Pierre, 1.1f, g);
            for (int k = 0; k < 8; k++) Tombe(Au(q, x - 4f + (k % 4) * 3.4f, z + 9.2f + (k / 4) * 2f - (k % 4 == 1 || k % 4 == 2 ? 0f : 0f)), Lac(q, 180f + k * 3f), k, g, x + 2f, q, z + 8.2f);
        }

        void Tombe(Vector3 p, float lacet, int k, Transform g, float tx, Plan q, float tz)
        {
            if ((p - q.V(tx, tz)).magnitude < 3.6f + 1e-3f && Mathf.Abs(p.y) < 1e3f && new Vector2(p.x - q.V(tx, tz).x, p.z - q.V(tx, tz).z).magnitude < 3f) return;
            var mb = Dessin(); if (k % 3 == 0) { B(mb, BE, 0f, 0.55f, 0f, 0.13f, 1.4f, 0.12f); B(mb, BE, 0f, 0.92f, 0f, 0.6f, 0.13f, 0.12f); } else { B(mb, BE, 0f, 0.32f, 0f, 0.62f, 1f, 0.12f); Tube(mb, BE, new Vector3(0f, 0.8f, -0.06f), new Vector3(0f, 0.8f, 0.06f), 0.31f, 0.31f, 14, 2f, true); } B(mb, BE, 0f, 0.05f, 0.85f, 0.75f, 0.2f, 1.6f); Fin("Tombe", mb, g, p, Quaternion.Euler((k % 4 - 1) * 2f, lacet, (k % 3 - 1) * 3f));
        }

        // ============================================================ HAMEAU DE MORVAN
        void HameauDeMorvan(Plan q, Transform g)
        {
            foreach (float s in new[] { -1f, 1f }) Enseigne("morvan", Au(q, s * 54f, -s * 5.4f) + Vector3.up * 1.9f, Lac(q, s * 90f), 3f, g, true);
            void Maison(float x, float z, float w, float d, float h, int face, Material m) => Bat(q, "Maison", x, z, w, d, h, face, m, Usage.Maison, g);
            // place : halle, puits, église, mairie-école, auberge
            Halle(Au(q, -2f, 14f), Lac(q, 90f), 7f, 12f, 3.2f, BA, g); Etal(Au(q, -4.6f, 13.4f), Lac(q, 180f), VE, g); Etal(Au(q, 0.8f, 13.4f), Lac(q, 180f), JA, g); Puits(Au(q, -13f, 9f), g); Eglise(q, 27f, 23f, g);
            Maison(-24f, 14f, 12f, 9f, 6.4f, 2, mBrick); Facade(q, "cafe", -24f, 14f, 9f, 2, 3.5f, 4.6f, g); Bat(q, "Mairie-école", 3f, -13f, 14f, 9f, 6.6f, 0, mPlaster, Usage.Bureau, g); Facade(q, "ecole", 3f, -13f, 9f, 0, 3.6f, 4.6f, g);
            Maison(-40f, 13f, 10f, 8.5f, 6.4f, 2, mPlaster); Maison(-28f, -13f, 9.5f, 9f, 3.2f, 0, mPlaster); Maison(-42f, -13f, 9f, 8f, 6.4f, 0, mBrick); Maison(19f, -13f, 9f, 8.5f, 6.4f, 0, mBrick); Maison(32f, -13.5f, 11f, 9f, 6.4f, 0, mPlaster); Maison(46f, -13f, 9f, 8f, 3.2f, 0, mPlaster); Maison(46f, 13f, 9f, 9f, 6.4f, 2, mPlaster);
            Maison(1f, 32f, 9f, 8f, 6.4f, 1, mPlaster); Maison(0f, 44f, 9f, 8f, 3.2f, 1, mBrick); Maison(-26f, -33f, 9.5f, 8f, 6.4f, 1, mPlaster); Maison(-3f, -34f, 9f, 8f, 6.4f, 3, mPlaster);
            // grange, four à pain, lavoir, jardins, bois
            Bat(q, "Grange", 30f, -34f, 15f, 10f, 6f, 0, mPlanks, Usage.Entrepot, g); Bat(q, "Remise", -40f, 32f, 10f, 8f, 4f, 2, mPlanks, Usage.Atelier, g); Four(Au(q, -12f, 27f), Lac(q, 180f), g); Halle(Au(q, -26f, 34f), Lac(q, 0f), 6f, 7f, 2.4f, BA, g); Lavoir(Au(q, -26f, 34f), Lac(q, 0f), g);
            foreach (var (x, z, l, p, c) in new[] { (-40f, 22.5f, 10f, 7f, false), (46f, -23f, 11f, 9f, true), (-42f, -24f, 11f, 8f, true), (13f, -27f, 9f, 8f, false) }) { Champ(Au(q, x, z), Lac(q, 0f), l, p, c, g); Palis(q, x, z, l + 1.4f, p + 1.4f, g); }
            Rempart(new List<Vector3> { q.V(-19f, -20f), q.V(-34f, -20f), q.V(-34f, -8.6f) }, Mur_.Pierre, 1f, g); Rempart(new List<Vector3> { q.V(39f, -8.6f), q.V(39f, -21f), q.V(25.5f, -21f) }, Mur_.Pierre, 1f, g); foreach (var (x, z) in new[] { (20f, -30f), (38f, -26f), (41f, -31f) }) BotteRonde(Au(q, x, z), Lac(q, x * 5f), g); TasDeBois(Au(q, 7.4f, 32f), Lac(q, 0f), g); TasDeBois(Au(q, -33.6f, 30.6f), Lac(q, 90f), g);
        }

        void Palis(Plan q, float x, float z, float l, float p, Transform g)
        {
            var mb = Dessin(); void Cote(Vector2 a, Vector2 b) { int n = Mathf.RoundToInt((b - a).magnitude / 0.24f); for (int k = 0; k <= n; k++) { Vector2 v = Vector2.Lerp(a, b, k / (float)n); Vector3 w = q.V(v.x, v.y); float y = HeightAt(w.x, w.z) - q.p.position.y, h = 0.85f + 0.08f * Mathf.Sin(k * 5.3f); Planche(mb, BO, new Vector3(v.x, y + h / 2f, v.y), new Vector3(a.x == b.x ? 0.03f : 0.09f, h + 0.1f, a.x == b.x ? 0.09f : 0.03f), Quaternion.Euler(Mathf.Sin(k * 3f) * 2f, 0f, Mathf.Cos(k * 4f) * 2f)); if (k % 9 == 0 && k < n) { Vector2 e = Vector2.Lerp(a, b, Mathf.Min(1f, (k + 9f) / n)); Vector3 w2 = q.V(e.x, e.y); foreach (float t in new[] { 0.22f, 0.66f }) Poutre(mb, BO, new Vector3(v.x, y + t, v.y), new Vector3(e.x, HeightAt(w2.x, w2.z) - q.p.position.y + t, e.y), 0.06f); } } }
            Cote(v2(x - l / 2f, z - p / 2f), v2(x - l / 2f, z + p / 2f)); Cote(v2(x - l / 2f, z + p / 2f), v2(x + l / 2f, z + p / 2f)); Cote(v2(x + l / 2f, z + p / 2f), v2(x + l / 2f, z - p / 2f)); Cote(v2(x - l / 2f, z - p / 2f), v2(x + l * 0.2f, z - p / 2f)); Fin("Palissade de jardin", mb, g, q.p.position, q.R);
        }

        void TasDeBois(Vector3 p, float lacet, Transform g) { var mb = Dessin(); for (int r = 0; r < 6; r++) for (int k = 0; k < 13; k++) { float a = 0.095f + 0.012f * Mathf.Sin(k * 7f + r * 3f); Tube(mb, BO, new Vector3(-0.42f + 0.03f * Mathf.Sin(k + r), 0.1f + r * 0.19f, -1.3f + k * 0.21f + (r % 2) * 0.1f), new Vector3(0.42f, 0.1f + r * 0.19f, -1.3f + k * 0.21f + (r % 2) * 0.1f), a, a, 8, 1f, true); } foreach (float z in new[] { -1.45f, 1.45f }) BP(mb, BO, 0f, 0.7f, z, 0.1f, 1.6f, 0.08f); Bloc(mb, RI, new Vector3(0f, 1.38f, 0f), new Vector3(1.2f, 0.04f, 3.1f), Quaternion.Euler(0f, 0f, 5f)); Fin("Tas de bois", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Emprise(p, Quaternion.Euler(0f, lacet, 0f), 1.2f, 3f); }

        void Four(Vector3 p, float lacet, Transform g) { var mb = Dessin(); B(mb, BE, 0f, 0.45f, 0f, 3f, 1.3f, 3f, 1.4f); for (int k = 0; k < 7; k++) { float a = k * Mathf.PI / 14f, b = (k + 1) * Mathf.PI / 14f; Tube(mb, BE, Vector3.up * (1.1f + Mathf.Sin(a) * 1.15f), Vector3.up * (1.1f + Mathf.Sin(b) * 1.15f), Mathf.Cos(a) * 1.4f, Mathf.Cos(b) * 1.4f, 20, 1.4f); } B(mb, NO, 0f, 1.42f, 1.34f, 0.8f, 0.6f, 0.2f); B(mb, BE, 0f, 1.84f, 1.38f, 1.3f, 0.26f, 0.4f, 1.4f); foreach (float s in new[] { -0.55f, 0.55f }) B(mb, BE, s, 1.42f, 1.38f, 0.28f, 0.64f, 0.4f, 1.4f); B(mb, BE, 0f, 2.9f, 0.6f, 0.7f, 2.2f, 0.7f, 1.4f); Fin("Four à pain", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); footprints.Add(new Rect(p.x - 1.8f, p.z - 1.8f, 3.6f, 3.6f)); }

        void Lavoir(Vector3 p, float lacet, Transform g) { var mb = Dessin(); foreach (float s in new[] { -1f, 1f }) { B(mb, BE, s * 1.7f, 0.35f, 0f, 0.5f, 0.6f, 5.2f, 1.4f); B(mb, BE, 0f, 0.35f, s * 2.4f, 3.9f, 0.6f, 0.4f, 1.4f); Bloc(mb, BE, new Vector3(s * 1.95f, 0.66f, 0f), new Vector3(0.7f, 0.1f, 5f), Quaternion.Euler(0f, 0f, -s * 12f), 1.4f); } B(mb, VI, 0f, 0.46f, 0f, 3f, 0.02f, 4.5f); Fin("Bassin du lavoir", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); }

        // ============================================================ FERME DES AULNES
        void FermeDesAulnes(Plan q, Transform g)
        {
            Arche(Au(q, 0f, -42f), Lac(q, 180f), "ferme", 7f, g);
            Bat(q, "Ferme", -13f, 7f, 13f, 10f, 6.4f, 2, mPlaster, Usage.Maison, g); Bat(q, "Grange", 12f, 9f, 18f, 12f, 7f, 2, mPlanks, Usage.Entrepot, g); Bat(q, "Étable", 32f, 8f, 16f, 9f, 4.4f, 2, mBrick, Usage.Atelier, g); Bat(q, "Laiterie", -29f, 6f, 9f, 8f, 3.3f, 2, mBrick, Usage.Atelier, g); Hangar(Au(q, 14f, -20f), Lac(q, 180f), 13f, 15f, 6f, 1f, 0, g, RI);
            foreach (var (x, h) in new[] { (24f, 12f), (29.5f, 14f), (35f, 11f) }) Silo(Au(q, x, 22f), 2.4f, h, g); Eolienne(Au(q, -2f, 20f), Lac(q, 30f), 9f, g); Serre(Au(q, -40f, 9f), Lac(q, 0f), 6f, 15f, g); Serre(Au(q, -32f, 22f), Lac(q, 90f), 6f, 15f, g); Puits(Au(q, -4f, 2f), g);
            Champ(Au(q, -25f, -24f), Lac(q, 0f), 34f, 26f, false, g); Champ(Au(q, 33f, -25f), Lac(q, 90f), 26f, 20f, true, g); Champ(Au(q, 6f, 34f), Lac(q, 90f), 14f, 52f, true, g); for (int i = 0; i < 6; i++) BotteRonde(Au(q, 6f + (i * 5.3f) % 17f, 20f + (i % 2) * 3f), i * 47f, g); Tracteur(Au(q, 14f, -21f), Lac(q, 0f), g); Objet(q, "sf_epave_pickup", 4.8f, -12f, 20f, g); TasDeBois(Au(q, -21.4f, 8f), Lac(q, 0f), g);
            Cloturer(new List<Vector3> { q.V(-46f, -40f), q.V(-46f, 41f), q.V(46f, 41f), q.V(46f, -40f), q.V(-46f, -40f) }, g); Epouvantail(Au(q, -25f, -24f), Lac(q, 200f), g);
        }

        void Cloturer(List<Vector3> pts, Transform g)
        {
            var mb = Dessin(); Vector3 o = pts[0]; o.y = 0f; for (int e = 0; e + 1 < pts.Count; e++) { Vector3 a = pts[e], b = pts[e + 1]; a.y = b.y = 0f; int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.6f)); Vector3 av = default; bool ok = false; for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); p.y = HeightAt(p.x, p.z); bool bon = p.y > 0.6f && RoadDistAt(p.x, p.z) > 4.4f; if (bon) { Tube(mb, BO, p - o + Vector3.down * 0.4f, p - o + Vector3.up * 1.25f, 0.08f, 0.065f, 7, 2f, true); footprints.Add(new Rect(p.x - 0.6f, p.z - 0.6f, 1.2f, 1.2f)); } if (bon && ok) foreach (float h in new[] { 0.45f, 0.8f, 1.12f }) Planche(mb, BO, (p + av) / 2f - o + Vector3.up * h, new Vector3(0.045f, 0.13f, (p - av).magnitude + 0.1f), Quaternion.LookRotation(p - av)); av = p; ok = bon; } } Fin("Clôture", mb, g, o, Quaternion.identity);
        }

        void Silo(Vector3 p, float R, float H, Transform g) { var mb = Dessin(); Tube(mb, BE, Vector3.down * 0.5f, Vector3.up * 0.3f, R + 0.25f, R + 0.25f, 26, 2f, true); Tube(mb, TO, Vector3.up * 0.2f, Vector3.up * H, R, R, 30); for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 12f, b = (k + 1) * Mathf.PI / 12f; Tube(mb, AC, Vector3.up * (H + Mathf.Sin(a) * R * 0.75f), Vector3.up * (H + Mathf.Sin(b) * R * 0.75f), Mathf.Cos(a) * R, Mathf.Cos(b) * R, 30); } for (float y = 1.4f; y < H; y += 1.4f) Tube(mb, AC, Vector3.up * y, Vector3.up * (y + 0.06f), R + 0.025f, R + 0.025f, 30); for (float y = 0.4f; y < H; y += 0.32f) B(mb, AC, 0f, y, R + 0.16f, 0.45f, 0.03f, 0.03f); foreach (float s in new[] { -0.23f, 0.23f }) B(mb, AC, s, H / 2f, R + 0.16f, 0.04f, H, 0.04f); Tube(mb, AC, new Vector3(R + 0.3f, 0f, 0f), new Vector3(R + 0.3f, H + 1f, 0f), 0.12f, 0.12f, 10); Tube(mb, AC, new Vector3(R + 0.3f, H + 1f, 0f), new Vector3(0f, H + R * 0.8f, 0f), 0.12f, 0.12f, 10); Fin("Silo à grain", mb, g, p, Quaternion.identity); footprints.Add(new Rect(p.x - R - 0.4f, p.z - R - 0.4f, R * 2f + 0.8f, R * 2f + 0.8f)); }

        void Tracteur(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); void Roue(float x, float z, float r, float l) { Tube(mb, NO, new Vector3(x - l / 2f, r, z), new Vector3(x + l / 2f, r, z), r, r, 26, 2f, true); Tube(mb, JA, new Vector3(x - l / 2f - 0.02f, r, z), new Vector3(x + l / 2f + 0.02f, r, z), r * 0.52f, r * 0.52f, 20, 2f, true); for (int k = 0; k < 18; k++) { Quaternion q = Quaternion.Euler(k * 20f, 0f, 0f); foreach (float s in new[] { -1f, 1f }) Bloc(mb, NO, new Vector3(x + s * l * 0.22f, r, z) + q * Vector3.up * (r + 0.02f), new Vector3(l * 0.5f, 0.07f, 0.09f), q * Quaternion.Euler(0f, s * 28f, 0f)); } }
            foreach (float s in new[] { -1f, 1f }) { Roue(s * 0.86f, -0.75f, 0.78f, 0.44f); Roue(s * 0.72f, 1.45f, 0.44f, 0.26f); Bloc(mb, RO, new Vector3(s * 0.86f, 1.62f, -0.75f), new Vector3(0.52f, 0.05f, 1.25f), Quaternion.identity); } B(mb, RO, 0f, 1.2f, 1f, 0.72f, 0.72f, 1.7f); B(mb, NO, 0f, 1.2f, 1.87f, 0.6f, 0.6f, 0.04f); B(mb, AC, 0f, 0.78f, 0.6f, 0.5f, 0.4f, 2.6f); B(mb, RO, 0f, 0.95f, -0.8f, 1.2f, 0.5f, 1f); Tube(mb, RI, new Vector3(0.24f, 1.5f, 1.3f), new Vector3(0.24f, 2.4f, 1.3f), 0.045f, 0.045f, 10); B(mb, NO, 0f, 1.4f, -0.85f, 0.5f, 0.12f, 0.5f); Bloc(mb, NO, new Vector3(0f, 1.68f, -1.1f), new Vector3(0.5f, 0.5f, 0.08f), Quaternion.Euler(-10f, 0f, 0f)); Barre(mb, AC, new Vector3(0f, 1.5f, 0.15f), new Vector3(0f, 1.86f, -0.25f), 0.05f); for (int k = 0; k < 14; k++) { float a = k * Mathf.PI / 7f, b = (k + 1) * Mathf.PI / 7f; Quaternion t = Quaternion.Euler(-48f, 0f, 0f); Barre(mb, NO, new Vector3(0f, 1.87f, -0.26f) + t * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.21f, new Vector3(0f, 1.87f, -0.26f) + t * new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.21f, 0.03f); } foreach (float s in new[] { -0.6f, 0.6f }) { Barre(mb, RO, new Vector3(s, 1.2f, -1.25f), new Vector3(s, 2.6f, -1.3f), 0.07f); Barre(mb, RO, new Vector3(s, 1.4f, 0.05f), new Vector3(s, 2.6f, -0.1f), 0.06f); } B(mb, RO, 0f, 2.63f, -0.68f, 1.5f, 0.07f, 1.6f);
            Fin("Tracteur", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Emprise(p, Quaternion.Euler(0f, lacet, 0f), 2.4f, 4f);
        }

        void Epouvantail(Vector3 p, float lacet, Transform g) { var mb = Dessin(); Tube(mb, BO, Vector3.down * 0.4f, Vector3.up * 1.95f, 0.045f, 0.04f, 7); Poutre(mb, BO, new Vector3(-0.85f, 1.45f, 0f), new Vector3(0.85f, 1.4f, 0f), 0.05f); Corps(mb, PA, Boule(Vector3.up * 1.92f, 0.17f), 12); Tube(mb, TL, Vector3.up * 0.75f, Vector3.up * 1.62f, 0.34f, 0.16f, 12); foreach (float s in new[] { -1f, 1f }) { Tube(mb, TL, new Vector3(s * 0.1f, 1.5f, 0f), new Vector3(s * 0.7f, 1.38f, 0f), 0.12f, 0.15f, 10); for (int k = 0; k < 6; k++) Fil(mb, PA, new Vector3(s * 0.7f, 1.38f, 0f), new Vector3(s * 0.95f, 1.2f + 0.05f * k, 0.08f * Mathf.Sin(k * 2f)), 0.03f); } Tube(mb, NO, Vector3.up * 2.02f, Vector3.up * 2.05f, 0.34f, 0.32f, 16, 2f, true); Tube(mb, NO, Vector3.up * 2.04f, Vector3.up * 2.26f, 0.17f, 0.13f, 14, 2f, true); Fin("Épouvantail", mb, g, p, Quaternion.Euler(3f, lacet, 5f), false); }

        // ============================================================ RANCH DES TROIS-CHÊNES
        void RanchTroisChenes(Plan q, Transform g)
        {
            Arche(Au(q, 0f, -41f), Lac(q, 180f), "ranch", 8.4f, g); Cloturer(new List<Vector3> { q.V(-46f, -40f), q.V(-46f, 41f), q.V(46f, 41f), q.V(46f, -40f), q.V(-46f, -40f) }, g);
            Bat(q, "Maison du ranch", -14f, 14f, 15f, 10f, 6.4f, 2, mPlanks, Usage.Maison, g); Veranda(Au(q, -14f, 9f), Lac(q, 180f), 14f, g); Bat(q, "Grande grange", 26f, 15f, 20f, 13f, 7.6f, 2, mPlanks, Usage.Entrepot, g); Bat(q, "Dortoir", -34f, 13f, 13f, 7.5f, 3.3f, 2, mPlanks, Usage.Maison, g); Bat(q, "Sellerie", 34f, -21f, 10f, 7f, 3.4f, 0, mPlanks, Usage.Atelier, g); Bat(q, "Forge", -34f, -20f, 9f, 7f, 3.6f, 0, mBrick, Usage.Atelier, g);
            Ecuries(Au(q, 14f, -23f), Lac(q, 0f), 7, g); Cloturer(new List<Vector3> { q.V(-26f, -36f), q.V(-26f, -18f), q.V(-6f, -18f), q.V(-6f, -36f), q.V(-26f, -36f) }, g); Cloturer(new List<Vector3> { q.V(-42f, 23f), q.V(-42f, 38f), q.V(8f, 38f), q.V(8f, 23f), q.V(-42f, 23f) }, g);
            Eolienne(Au(q, 4f, 14f), Lac(q, 200f), 10f, g); ChateauDEau(Au(q, 40f, 1f), 6.5f, BO, g, true); for (int i = 0; i < 9; i++) BotteRonde(Au(q, 14f + (i % 5) * 2f, 29f + (i / 5) * 2.4f), 90f * q.quart + (i % 3) * 5f, g); foreach (float x in new[] { -16f, -30f }) Abreuvoir(Au(q, x, x < -20f ? 30f : -27f), Lac(q, 90f), g); TasDeBois(Au(q, -23.4f, 14f), Lac(q, 0f), g);
            Halle(Au(q, 0f, 1.5f), Lac(q, 90f), 5f, 8f, 2.8f, BA, g); Installe("comptoir", q, 0f, 1.5f, 180f); Installe("recycleur", q, -8f, -2f, 90f); Objet(q, "sf_epave_pickup2", 18f, 0f, 70f, g); Objet(q, "wooden_picnic_table", -6f, 4f, 20f, g);
        }

        void Veranda(Vector3 p, float lacet, float l, Transform g) { var mb = Dessin(); BP(mb, BO, 0f, 0.05f, 1.3f, l, 0.3f, 2.6f, 1.7f); int n = Mathf.RoundToInt(l / 2.8f); for (int k = 0; k <= n; k++) { float x = l * (k / (float)n - 0.5f) * 0.98f; BP(mb, BO, x, 1.45f, 2.5f, 0.15f, 2.6f, 0.15f); if (k < n && k != n / 2) { float w = l / n; BP(mb, BO, x + w / 2f, 0.95f, 2.5f, w, 0.08f, 0.08f); for (int i = 1; i < 9; i++) BP(mb, BO, x + w * i / 9f, 0.55f, 2.5f, 0.04f, 0.75f, 0.04f); } } Bloc(mb, BA, new Vector3(0f, 2.95f, 1.35f), new Vector3(l + 0.6f, 0.08f, 3.1f), Quaternion.Euler(12f, 0f, 0f)); Fin("Véranda", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Emprise(p + Quaternion.Euler(0f, lacet, 0f) * Vector3.forward * 1.3f, Quaternion.Euler(0f, lacet, 0f), l, 2.6f); PropLibrary.SpawnNative("Rockingchair_01", p + Quaternion.Euler(0f, lacet, 0f) * new Vector3(l * 0.3f, 0.2f, 1.2f), lacet, g, true, Hide); }

        void Ecuries(Vector3 p, float lacet, int n, Transform g) { var mb = Dessin(); const float B_ = 3.2f, D = 4.2f; float L = n * B_; B(mb, BE, 0f, -0.1f, 0f, L + 0.2f, 0.36f, D + 0.2f); BP(mb, BO, 0f, 1.5f, -D / 2f, L, 3f, 0.12f); for (int k = 0; k <= n; k++) { float x = -L / 2f + k * B_; BP(mb, BO, x, 1.4f, 0f, 0.12f, 2.8f, D); if (k == n) break; float c = x + B_ / 2f; foreach (float s in new[] { -1f, 1f }) BP(mb, BO, c + s * (B_ / 2f - 0.45f), 1.4f, D / 2f, 0.8f, 2.8f, 0.1f); Bloc(mb, k % 3 == 1 ? VE : RO, k % 2 == 0 ? new Vector3(c, 0.68f, D / 2f + 0.02f) : new Vector3(c - 0.72f, 0.68f, D / 2f + 0.62f), new Vector3(1.45f, 1.15f, 0.07f), Quaternion.Euler(0f, k % 2 == 0 ? 0f : 80f, 0f)); BP(mb, BO, c, 2.6f, D / 2f, 1.6f, 0.4f, 0.1f); B(mb, PA, c, 0.14f, -0.3f, B_ - 0.3f, 0.12f, D - 0.8f); BP(mb, BO, c, 0.75f, -D / 2f + 0.35f, 1.6f, 0.3f, 0.5f); } Bloc(mb, BA, new Vector3(0f, 3.18f, 0.35f), new Vector3(L + 0.9f, 0.12f, D + 2.1f), Quaternion.Euler(9f, 0f, 0f)); Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Écuries", mb, g, p, r); Emprise(p, r, L, D + 1.5f); }

        void Abreuvoir(Vector3 p, float lacet, Transform g) { var mb = Dessin(); foreach (float s in new[] { -1f, 1f }) { BP(mb, BO, s * 0.36f, 0.4f, 0f, 0.07f, 0.55f, 2.2f); BP(mb, BO, 0f, 0.4f, s * 1.08f, 0.7f, 0.55f, 0.07f); BP(mb, BO, 0f, 0.1f, s * 0.8f, 0.9f, 0.2f, 0.12f); } B(mb, VI, 0f, 0.55f, 0f, 0.66f, 0.02f, 2.1f); Fin("Abreuvoir", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); }

        /// Construit le lieu d'après son plan ; faux si le lieu garde son ancien dessin.
        bool Redessiner(string id)
        {
            if (!plans.TryGetValue(id, out Plan q)) return false;
            Palette_(); Transform g = Group(q.p.displayName);
            partRuines = id == "harlow" ? 0.2f : id == "village" || id == "port" || id == "terminal" || id == "aerodrome" ? 0.15f : id == "ferme" ? 0.12f : 0f;
            switch (id)
            {
                case "garde": BaseDeLaGarde(q, g); break;
                case "aerodrome": Aerodrome(q, g); break;
                case "avant_poste_n": case "avant_poste_s": AvantPoste(q, g); break;
                case "bunker": FortDeVauclair(q, g); break;
                case "harlow": Harlow(q, g); break;
                case "village": HameauDeMorvan(q, g); break;
                case "ferme": FermeDesAulnes(q, g); break;
                case "ranch": RanchTroisChenes(q, g); break;
                case "pecheurs": VillagePecheurs(q, g); break;
                case "port": PortDePeche(q, g); break;
                case "terminal": TerminalMaritime(q, g); break;
                default: partRuines = 0.45f; return false;
            }
            partRuines = 0.45f; Physics.SyncTransforms();
            return true;
        }
    }
}
