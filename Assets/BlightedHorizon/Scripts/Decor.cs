using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Décor d'extérieur en modèles scannés : poteaux et câbles, grillages, affaires contre les murs, cours et trottoirs.
    /// Posé en dernier avec son propre tirage : ni les arbres, ni les caisses, ni les minerais ne changent de place.
    /// </summary>
    public partial class WorldGenerator
    {
        sealed class Bati
        {
            public Rect r;
            public float y, haut;
            public Usage use;
            public List<Vector4>[] murs;   // ouvertures par mur : centre, largeur, bas, haut
        }

        readonly List<Bati> batis = new List<Bati>();
        static readonly Collider[] touches = new Collider[24];

        void Garnir()
        {
            if (Kenney.On || !PropLibrary.Has("poteau_elec_b")) return;
            var h = new System.Random(seed * 48271 + 11);
            Transform g = Group("Décors scannés");
            Physics.SyncTransforms();
            HabillerHelix();
            Physics.SyncTransforms();
            foreach (Bati b in batis) { ContreLesMurs(b, h, g); Cour(b, h, g); }
            foreach (Poi p in Pois)
                if (p.id == "usine" || p.id == "centrale" || p.id == "epuration" || (p.id == "garde" && !plans.ContainsKey("garde"))) Enceinte(p, h, g);
            foreach (List<Vector3> route in Roads) { Ligne(route, h, g); BordDeRoute(route, h, g); }
            Chantiers(new System.Random(seed * 6151 + 29));
            Souches(h, g);
        }

        static float Al(System.Random h) => (float)h.NextDouble();
        static string Un(System.Random h, params string[] ids) => ids[h.Next(ids.Length)];

        /// Vrai si rien de solide (hors terrain) n'occupe la place.
        static bool Vide(Vector3 pied, Vector3 taille, float lacet)
        {
            Vector3 demi = new Vector3(Mathf.Max(0.05f, taille.x / 2f - 0.02f), Mathf.Max(0.05f, taille.y / 2f - 0.12f), Mathf.Max(0.05f, taille.z / 2f - 0.02f));
            int n = Physics.OverlapBoxNonAlloc(pied + Vector3.up * (demi.y + 0.2f), demi, touches, Quaternion.Euler(0f, lacet, 0f), ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++) if (!(touches[i] is TerrainCollider)) return false;
            return true;
        }

        /// Pose un modèle au sol, l'avant vers `lacet`, légèrement enfoncé pour suivre la pente. Rien si la place est prise.
        GameObject AuTerrain(string id, float x, float z, float lacet, Transform g, bool penche = false)
        {
            if (!PropLibrary.Has(id)) return null;
            Vector3 v = Encombrement(id);
            if (RoadDistAt(x, z) < 2.6f + Mathf.Max(v.x, v.y) / 2f) return null;
            float y = Pied(x, z, v.x, v.y, lacet, out float ecart);
            if (y < 0.7f || ecart > 0.16f + v.z * 0.12f) return null;
            Vector3 p = new Vector3(x, y, z);
            if (!Vide(p, new Vector3(v.x, v.z, v.y), lacet)) return null;
            GameObject go = PropLibrary.SpawnNative(id, p, lacet + Avant(id), g, true, Hide);
            if (go == null) return null;
            if (penche)
            {
                Vector3 n = NormaleSol(x, z);
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, n) * go.transform.rotation;
            }
            Physics.SyncTransforms();
            return go;
        }

        Vector3 NormaleSol(float x, float z) => new Vector3(HeightAt(x - 0.5f, z) - HeightAt(x + 0.5f, z), 1f, HeightAt(x, z - 0.5f) - HeightAt(x, z + 0.5f)).normalized;

        float Pied(float x, float z, float l, float p, float lacet, out float ecart)
        {
            Quaternion q = Quaternion.Euler(0f, lacet, 0f);
            float bas = HeightAt(x, z), haut = bas;
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = q * new Vector3((i % 2 == 0 ? -1f : 1f) * l / 2f, 0f, (i < 2 ? -1f : 1f) * p / 2f);
                float y = HeightAt(x + c.x, z + c.z);
                bas = Mathf.Min(bas, y); haut = Mathf.Max(haut, y);
            }
            ecart = haut - bas;
            return bas + 0.01f;
        }

        // cote : 0 = z min, 1 = z max, 2 = x min, 3 = x max (comme dans Hollow)
        static void Mur(Bati b, int cote, out Vector2 depart, out Vector2 dir, out Vector2 dehors, out float longueur)
        {
            bool enX = cote < 2;
            depart = new Vector2(cote == 3 ? b.r.xMax : b.r.xMin, cote == 1 ? b.r.yMax : b.r.yMin);
            dir = enX ? Vector2.right : Vector2.up;
            dehors = cote == 0 ? Vector2.down : cote == 1 ? Vector2.up : cote == 2 ? Vector2.left : Vector2.right;
            longueur = enX ? b.r.width : b.r.height;
        }

        static bool Degage(Bati b, int cote, float t, float l, bool aussiFenetres)
        {
            foreach (Vector4 o in b.murs[cote])
                if ((aussiFenetres || o.z < 0.5f) && Mathf.Abs(t - o.x) < (l + o.y) / 2f + (o.z < 0.5f ? 0.55f : 0.12f)) return false;
            return true;
        }

        void ContreLesMurs(Bati b, System.Random h, Transform g)
        {
            bool maison = b.use == Usage.Maison, industrie = b.use == Usage.Atelier || b.use == Usage.Entrepot;
            for (int c = 0; c < 4; c++)
            {
                Mur(b, c, out Vector2 d, out Vector2 u, out Vector2 n, out float l);
                float lacet = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg;
                // au sol, contre le mur
                int essais = Mathf.RoundToInt(l / (maison ? 5f : 4f));
                for (int i = 0; i < essais; i++)
                {
                    if (Al(h) < 0.3f) { Al(h); continue; }
                    string id = maison ? Un(h, "wine_barrel_01", "wooden_barrels_01__a", "propane_tank", "compost_bags", "wooden_ladder", "painted_wooden_bench", "wooden_crate_01", "plastic_crate_01", "potted_plant_02", "Barrel_02", "wooden_bucket_01", "exterior_aircon_unit__b")
                        : industrie ? Un(h, "Barrel_01", "Barrel_02", "portable_generator", "hand_truck", "old_military_crate__a", "old_military_crate__b", "industrial_pastic_container", "utility_box_02", "propane_tank", "wooden_ladder", "old_military_compressor")
                        : Un(h, "utility_box_01", "utility_box_02", "exterior_aircon_unit__a", "exterior_aircon_unit__b", "plastic_crate_02", "propane_tank", "industrial_pastic_container", "wheelchair_01", "Barrel_02");
                    Vector3 v = Encombrement(id);
                    float t = Mathf.Lerp(v.x / 2f + 0.25f, l - v.x / 2f - 0.25f, Al(h));
                    if (v.x + 0.5f > l || !Degage(b, c, t, v.x, v.z > 1f)) continue;
                    Vector2 p = d + u * t + n * (0.24f + v.y / 2f);
                    GameObject go = AuTerrain(id, p.x, p.y, lacet + (Al(h) - 0.5f) * 10f, g);
                    // les fûts et les bouteilles vont par deux ou trois
                    if (go != null && (id.StartsWith("Barrel") || id == "propane_tank" || id == "wine_barrel_01"))
                        for (int k = 0; k < h.Next(3); k++)
                        {
                            Vector2 q = p + u * ((k == 0 ? 1f : -1f) * (v.x + 0.05f)) + n * (Al(h) * 0.1f);
                            float tq = t + (k == 0 ? 1f : -1f) * (v.x + 0.05f);
                            if (Degage(b, c, tq, v.x, false)) AuTerrain(id, q.x, q.y, Al(h) * 360f, g);
                        }
                }
                // accroché au mur : unité de climatisation, coffret, lampe au-dessus de la porte
                if (!maison || Al(h) < 0.45f)
                {
                    string id = Un(h, "exterior_aircon_unit__a", "exterior_aircon_unit__b", "power_box_01");
                    Vector3 v = Encombrement(id);
                    float t = Mathf.Lerp(0.8f, l - 0.8f, Al(h));
                    if (l > 3f && b.haut > 2.7f && Degage(b, c, t, v.x, true)) AccrocherAuMur(id, d + u * t + n * (0.135f + v.y / 2f), b.y + (id == "power_box_01" ? 1.25f : 1.75f), lacet, g);
                }
                foreach (Vector4 o in b.murs[c])
                    if (o.z < 0.5f && b.haut > 2.75f)
                        AccrocherAuMur("industrial_wall_lamp", d + u * o.x + n * (0.135f + Encombrement("industrial_wall_lamp").y / 2f), b.y + 2.36f, lacet, g);
            }
        }

        void AccrocherAuMur(string id, Vector2 p, float y, float lacet, Transform g)
        {
            if (!PropLibrary.Has(id)) return;
            Vector3 v = Encombrement(id);
            if (!Vide(new Vector3(p.x, y, p.y), new Vector3(v.x, v.z, v.y - 0.06f), lacet)) return;
            PropLibrary.SpawnNative(id, new Vector3(p.x, y, p.y), lacet + Avant(id), g, false, Hide);
        }

        /// Une ou deux petites scènes de vie autour de chaque bâtiment, à quelques mètres.
        void Cour(Bati b, System.Random h, Transform g)
        {
            int n = b.use == Usage.Maison ? 3 : 4;
            for (int i = 0; i < n * 3 && n > 0; i++)
            {
                float a = Al(h) * Mathf.PI * 2f, e = 2f + Al(h) * 5f;
                Vector2 c = b.r.center + new Vector2(Mathf.Cos(a) * (b.r.width / 2f + e), Mathf.Sin(a) * (b.r.height / 2f + e));
                float lacet = Al(h) * 360f;
                string[] scene;
                if (b.use == Usage.Maison)
                    scene = h.Next(6) switch
                    {
                        0 => new[] { "wooden_picnic_table", "plastic_crate_02", "wooden_lantern_01" },
                        1 => new[] { "outdoor_table_chair_set_01", "potted_plant_01" },
                        2 => new[] { "wooden_barrels_01__c", "wooden_barrels_01__b", "wooden_barrels_01__d", "wooden_bucket_01" },
                        3 => new[] { "compost_bags", "watering_can_metal_01", "wooden_bucket_01" },
                        4 => new[] { "vintage_suitcase__a", "vintage_suitcase__b", "boombox" },
                        _ => new[] { "electric_stove", "television_02", "sofa_03" },
                    };
                else if (b.use == Usage.Hopital)
                    scene = h.Next(3) switch
                    {
                        0 => new[] { "wheelchair_01", "vintage_suitcase__a" },
                        1 => new[] { "old_military_crate__a", "old_military_crate__b", "plastic_jerrycan" },
                        _ => new[] { "portable_generator", "metal_jerrycan_green", "metal_tool_chest" },
                    };
                else
                    scene = h.Next(5) switch
                    {
                        0 => new[] { "portable_generator", "metal_jerrycan_green", "plastic_jerrycan" },
                        1 => new[] { "Barrel_01", "Barrel_01", "Barrel_02", "can_rusted" },
                        2 => new[] { "industrial_storage_cart", "metal_tool_chest", "hand_truck" },
                        3 => new[] { "old_military_crate__a", "old_military_crate__b", "metal_jerrycan_green" },
                        _ => new[] { "concrete_road_barrier_02", "concrete_road_barrier_02", "rusted_wheel_rim_01" },
                    };
                bool pose = false;
                Vector2 p = c;
                float r = 0f;
                for (int k = 0; k < scene.Length; k++)
                {
                    if (!PropLibrary.Has(scene[k])) continue;
                    Vector3 v = Encombrement(scene[k]);
                    float rk = Mathf.Max(v.x, v.y) / 2f;
                    if (k > 0)
                    {
                        float b2 = a + 2.1f * k + Al(h) * 0.8f;
                        p = c + new Vector2(Mathf.Cos(b2), Mathf.Sin(b2)) * (r + rk + 0.1f + Al(h) * 0.35f);
                    }
                    else r = rk;
                    if (AuTerrain(scene[k], p.x, p.y, lacet + (Al(h) - 0.5f) * 70f, g, true) != null) pose = true;
                    else if (k == 0) break;
                }
                if (pose) n--;
            }
        }

        /// Grillage autour des sites industriels, ouvert sur les routes, avec des pans arrachés.
        void Enceinte(Poi poi, System.Random h, Transform g)
        {
            const float pas = 1.93f;
            float r = poi.radius * 0.98f;
            int n = Mathf.RoundToInt(2f * Mathf.PI * r / pas);
            int trou = 0;
            Vector3 Point(int i)
            {
                // plan carré aux angles arrondis : on lit une enceinte, pas un cercle
                float a = i * Mathf.PI * 2f / n, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float k = r * Mathf.Min(1.18f, 0.93f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(s)));
                float x = poi.position.x + c * k, z = poi.position.z + s * k;
                return new Vector3(x, HeightAt(x, z), z);
            }
            bool Bon(Vector3 q) => q.y > 0.9f && RoadDistAt(q.x, q.z) > 5f;
            // points régulièrement espacés le long du tracé
            var pts = new List<Vector3> { Point(0) };
            for (int i = 1; i <= n * 4; i++)
            {
                float a = i / (n * 4f) * n;
                Vector3 q = Vector3.Lerp(Point(Mathf.FloorToInt(a)), Point(Mathf.FloorToInt(a) + 1), a - Mathf.Floor(a));
                Vector3 e = q - pts[pts.Count - 1]; e.y = 0f;
                if (e.magnitude >= pas) { q.y = HeightAt(q.x, q.z); pts.Add(q); }
            }
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 p = pts[i], q = pts[i + 1], e = q - p;
                if (!Bon(p)) continue;
                float lacet = Mathf.Atan2(e.x, e.z) * Mathf.Rad2Deg - 90f;
                if (!Vide(p, new Vector3(0.3f, 2.2f, 0.3f), lacet)) continue;
                PropLibrary.SpawnNative("modular_chainlink_fence__poteau", p - Vector3.up * 0.12f, lacet, g, true, Hide);
                if (trou > 0) { trou--; continue; }
                if (Al(h) < 0.045f) { trou = h.Next(3); continue; }
                Vector3 m = (p + q) / 2f;
                m.y = Mathf.Min(p.y, q.y);
                if (!Bon(q) || Mathf.Abs(e.y) > 0.9f || !Vide(m, new Vector3(1.7f, 2f, 0.2f), lacet)) continue;
                GameObject pan = PropLibrary.SpawnNative("modular_chainlink_fence__pan", m - Vector3.up * 0.06f, lacet, g, true, Hide);
                if (pan != null && Al(h) < 0.12f) pan.transform.rotation *= Quaternion.Euler((Al(h) - 0.5f) * 16f, 0f, 0f);
            }
        }

        /// Poteaux électriques d'un côté de la route, trois câbles tendus de l'un à l'autre.
        void Ligne(List<Vector3> route, System.Random h, Transform g)
        {
            float cote = Al(h) < 0.5f ? 1f : -1f, parcouru = 30f, seuil = 34f;
            Vector3[] avant = null;
            Material fil = Mats.Lit(new Color(0.03f, 0.03f, 0.035f), 0.25f);
            for (int i = 1; i + 1 < route.Count; i++)
            {
                parcouru += Vector3.Distance(route[i], route[i - 1]);
                if (parcouru < seuil) continue;
                Vector3 f = route[i + 1] - route[i - 1]; f.y = 0f; f.Normalize();
                Vector3 p = route[i] + new Vector3(-f.z, 0f, f.x) * (cote * 4.9f);
                p.y = HeightAt(p.x, p.z);
                // jamais dans l'enceinte ni devant la porte d'un avant-poste : le câble passe au-dessus
                Poi lieu = PoiAt(p, 10f);
                if (lieu != null && lieu.id.StartsWith("avant_poste")) { if (parcouru > 74f) avant = null; continue; }
                // place prise ou eau : on essaie un peu plus loin, et la ligne s'interrompt si l'écart devient trop grand
                if (p.y < 0.9f || RoadDistAt(p.x, p.z) < 3.4f || !Vide(p, new Vector3(0.6f, 5f, 0.6f), 0f)) { if (parcouru > 62f) { avant = null; } continue; }
                float lacet = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                GameObject go = PropLibrary.SpawnNative(avant == null ? "poteau_elec_a" : "poteau_elec_b", p - Vector3.up * 0.15f, lacet, g, false, Hide);
                if (go == null) return;
                Quaternion pli = Quaternion.Euler((Al(h) - 0.5f) * 5f, 0f, (Al(h) - 0.5f) * 5f);
                go.transform.rotation = pli * go.transform.rotation;
                var fut = go.AddComponent<CapsuleCollider>();
                fut.radius = 0.09f; fut.height = 6f; fut.center = new Vector3(0f, 3f, 0f);
                Quaternion rot = pli * Quaternion.Euler(0f, lacet, 0f);
                var points = new Vector3[3];
                for (int k = 0; k < 3; k++) points[k] = go.transform.position + rot * new Vector3((k - 1) * 0.5f, 5.82f, 0f);
                if (avant != null && Vector3.Distance(avant[1], points[1]) < 75f && Al(h) > 0.06f) Cables(avant, points, fil, g);
                avant = points;
                parcouru = 0f;
                seuil = 32f + Al(h) * 7f;
            }
        }

        static void Cables(Vector3[] a, Vector3[] b, Material m, Transform g)
        {
            const int N = 14; const float R = 0.014f;
            var v = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>();
            for (int k = 0; k < a.Length; k++)
            {
                Vector3 d = b[k] - a[k];
                Vector3 lat = Vector3.Cross(Vector3.up, d).normalized, haut = Vector3.Cross(d, lat).normalized;
                float fleche = d.magnitude * (0.022f + 0.006f * k);
                int o = v.Count;
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N;
                    Vector3 c = a[k] + d * u - Vector3.up * (4f * fleche * u * (1f - u));
                    for (int j = 0; j < 3; j++)
                    {
                        float w = j * Mathf.PI * 2f / 3f;
                        Vector3 n = lat * Mathf.Cos(w) + haut * Mathf.Sin(w);
                        v.Add(c + n * R); no.Add(n);
                    }
                }
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        int p = o + i * 3 + j, q = o + i * 3 + (j + 1) % 3;
                        t.Add(p); t.Add(q); t.Add(p + 3); t.Add(q); t.Add(q + 3); t.Add(p + 3);
                    }
            }
            var mesh = new Mesh { name = "Câbles", hideFlags = Hide };
            mesh.SetVertices(v); mesh.SetNormals(no); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Câbles") { hideFlags = Hide };
            go.transform.SetParent(g, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// Ce qu'on a abandonné en fuyant, sur les bas-côtés.
        void BordDeRoute(List<Vector3> route, System.Random h, Transform g)
        {
            float parcouru = 0f, seuil = 25f;
            for (int i = 1; i + 1 < route.Count; i++)
            {
                parcouru += Vector3.Distance(route[i], route[i - 1]);
                if (parcouru < seuil) continue;
                parcouru = 0f; seuil = 22f + Al(h) * 45f;
                Vector3 f = route[i + 1] - route[i - 1]; f.y = 0f; f.Normalize();
                bool ville = false;
                foreach (Poi p in Pois) if (IsUrban(p.id) && (new Vector2(p.position.x, p.position.z) - new Vector2(route[i].x, route[i].z)).magnitude < p.radius) ville = true;
                string id = ville ? Un(h, "utility_box_01", "utility_box_02", "vintage_suitcase__a", "vintage_suitcase__b", "concrete_road_barrier_02", "plastic_crate_02", "wheelchair_01", "hand_truck")
                    : Un(h, "vintage_suitcase__a", "vintage_suitcase__b", "concrete_road_barrier_02", "rusted_wheel_rim_01", "plastic_jerrycan", "can_rusted", "dead_tree_trunk_02", "Barrel_01", "television_02");
                Vector3 q = route[i] + new Vector3(-f.z, 0f, f.x) * ((Al(h) < 0.5f ? 1f : -1f) * (4.2f + Al(h) * 2.5f));
                AuTerrain(id, q.x, q.z, Al(h) * 360f, g, true);
            }
        }

        /// Troncs morts scannés dans les bois.
        void Souches(System.Random h, Transform g)
        {
            int poses = 0;
            for (int i = 0; i < 1500 * Area && poses < 45 * Area; i++)
            {
                float x = (Al(h) - 0.5f) * (size - 40f), z = (Al(h) - 0.5f) * (size - 40f), l = Al(h) * 360f;
                Biome b = BiomeAt(x, z);
                if (b != Biome.Forest && b != Biome.Marsh && b != Biome.Prairie || SlopeAt(x, z) > 0.45f || RoadDistAt(x, z) < 6f || PoiNear(x, z, 0f) != null) continue;
                GameObject go = AuTerrain("dead_tree_trunk_02", x, z, l, g, true);
                if (go == null) continue;
                go.transform.position += Vector3.down * 0.12f;
                poses++;
            }
        }
    }
}
