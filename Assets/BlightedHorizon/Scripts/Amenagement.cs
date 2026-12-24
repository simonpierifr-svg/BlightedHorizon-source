using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Aménagement des pièces : chaque meuble est posé dos au mur à sa vraie profondeur, l'avant vers la pièce,
    /// sans boucher une porte ni une fenêtre. Tout est tiré avec le hasard local du bâtiment : le reste de l'île ne bouge pas.
    /// </summary>
    public partial class WorldGenerator
    {
        /// Ouverture dans un mur de la pièce. cote : 0 = mur z min, 1 = z max, 2 = x min, 3 = x max.
        struct Baie { public int cote; public float a, b; public bool porte; }

        sealed class Salle
        {
            public Transform root;
            public Rect r;              // intérieur, du nu d'un mur à l'autre
            public float y0, haut;
            public System.Random h;
            public Usage use;
            public readonly List<Rect> pris = new List<Rect>();
            public List<Baie> baies;
            public float Aire => r.width * r.height;
            public float R() => (float)h.NextDouble();
            public string Un(params string[] ids) => ids[h.Next(ids.Length)];
        }

        /// Lacet qui amène l'avant du modèle vers +Z. Les modèles convertis ont leur avant vers -Z ; le lit a sa tête vers -X.
        static float Avant(string id)
        {
            switch (id)
            {
                case "old_bed_frame": return -90f;
                case "ArmChair_01": case "Rockingchair_01": case "SchoolChair_01": case "wooden_bookshelf_worn": case "vintage_wooden_drawer_01": case "drawer_cabinet": case "round_wooden_table_01": case "wicker_basket_01":
                    return AvantFbx;
                default: return PropLibrary.Scanne(id) ? AvantFbx : 180f;
            }
        }
        const float AvantFbx = 0f;

        static readonly float[] LacetMur = { 0f, 180f, 90f, 270f };

        /// Largeur le long du mur, profondeur, hauteur.
        static Vector3 Encombrement(string id)
        {
            Vector3 v = PropLibrary.NativeDims(id);
            return Mathf.Abs(Avant(id)) == 90f ? new Vector3(v.z, v.x, v.y) : new Vector3(v.x, v.z, v.y);
        }

        static Rect Emprise(Salle s, int cote, float t, float l, float p, float jeu)
        {
            switch (cote)
            {
                case 0: return new Rect(t - l / 2f, s.r.yMin + jeu, l, p);
                case 1: return new Rect(t - l / 2f, s.r.yMax - jeu - p, l, p);
                case 2: return new Rect(s.r.xMin + jeu, t - l / 2f, p, l);
                default: return new Rect(s.r.xMax - jeu - p, t - l / 2f, p, l);
            }
        }

        static bool Libre(Salle s, Rect e, float marge)
        {
            if (e.xMin < s.r.xMin - 0.001f || e.xMax > s.r.xMax + 0.001f || e.yMin < s.r.yMin - 0.001f || e.yMax > s.r.yMax + 0.001f) return false;
            Rect g = new Rect(e.x - marge, e.y - marge, e.width + 2f * marge, e.height + 2f * marge);
            foreach (Rect q in s.pris) if (q.Overlaps(g)) return false;
            return true;
        }

        /// Pose un modèle centré sur un point : certains modèles n'ont pas leur origine au milieu.
        GameObject Poser(Salle s, string id, Vector2 c, float lacet, float y, bool solide = true)
        {
            GameObject go = PropLibrary.SpawnNative(id, new Vector3(c.x, y, c.y), lacet + Avant(id), s.root, solide, Hide);
            if (go == null) return null;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            go.transform.position += new Vector3(c.x - b.center.x, y - b.min.y, c.y - b.center.z);
            return go;
        }

        bool AuMur(Salle s, string id, out Rect e, out int cote, int voulu = -1, float pres = float.NaN, float marge = 0.05f)
        {
            e = default; cote = -1;
            if (!PropLibrary.Has(id)) return false;
            Vector3 v = Encombrement(id);
            float jeu = 0.03f;
            for (int i = 0; i < 40; i++)
            {
                int c = voulu >= 0 ? voulu : s.h.Next(4);
                float min = (c < 2 ? s.r.xMin : s.r.yMin) + v.x / 2f + jeu, max = (c < 2 ? s.r.xMax : s.r.yMax) - v.x / 2f - jeu;
                if (min > max) { if (voulu >= 0) return false; continue; }
                // les gros meubles se rangent plutôt dans les coins ou au milieu d'un mur qu'au hasard
                float u = s.R(), t;
                if (!float.IsNaN(pres)) t = Mathf.Clamp(pres + (s.R() - 0.5f) * i * 0.12f, min, max);
                else if (u < 0.3f) t = min;
                else if (u < 0.6f) t = max;
                else t = Mathf.Lerp(min, max, s.R());
                bool bouche = false;
                foreach (Baie b in s.baies)
                    if (b.cote == c && (b.porte || v.z > 0.95f) && t + v.x / 2f > b.a - 0.08f && t - v.x / 2f < b.b + 0.08f) { bouche = true; break; }
                if (bouche) continue;
                Rect q = Emprise(s, c, t, v.x, v.y, jeu);
                if (!Libre(s, q, marge)) continue;
                e = q; cote = c;
                return true;
            }
            return false;
        }

        GameObject Ranger(Salle s, string id, int voulu = -1, float pres = float.NaN)
        {
            if (!AuMur(s, id, out Rect e, out int c, voulu, pres)) return null;
            s.pris.Add(e);
            return Poser(s, id, e.center, LacetMur[c], s.y0);
        }

        static Vector2 Devant(int cote) => cote == 0 ? Vector2.up : cote == 1 ? Vector2.down : cote == 2 ? Vector2.right : Vector2.left;

        /// Pose un petit objet sur un meuble, à la bonne hauteur.
        void Dessus(Salle s, GameObject support, string id, Vector2 decale, float lacet)
        {
            if (support == null || !PropLibrary.Has(id)) return;
            Renderer[] rs = support.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            Poser(s, id, new Vector2(b.center.x, b.center.z) + decale, lacet, b.max.y - 0.004f, solide: false);
        }

        /// Chaise tournée vers un point, parfois renversée.
        void Chaise(Salle s, string id, Vector2 p, Vector2 vers, float marge = 0.02f)
        {
            if (!PropLibrary.Has(id)) return;
            Vector3 v = Encombrement(id);
            float cote = Mathf.Max(v.x, v.y);
            Rect e = new Rect(p.x - cote / 2f, p.y - cote / 2f, cote, cote);
            if (!Libre(s, e, marge)) return;
            Vector2 d = (vers - p).normalized;
            float lacet = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + (s.R() - 0.5f) * 24f;
            GameObject go = Poser(s, id, p, lacet, s.y0);
            s.pris.Add(e);
            if (go != null && s.R() < 0.18f && Libre(s, new Rect(p.x - v.z / 2f, p.y - v.z / 2f, v.z, v.z), -0.45f))
            {
                // renversée sur le côté, reposée au sol
                go.transform.rotation = Quaternion.Euler(0f, s.R() * 360f, 0f) * Quaternion.Euler(0f, 0f, 90f) * PropLibrary.BaseRot(id);
                Bounds b = go.GetComponentInChildren<Renderer>().bounds;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                go.transform.position += new Vector3(p.x - b.center.x, s.y0 - b.min.y, p.y - b.center.z);
            }
        }

        /// Table au milieu de la pièce et chaises autour, tournées vers elle.
        bool Table(Salle s, string id, string[] chaises, int max)
        {
            if (!PropLibrary.Has(id)) return false;
            Vector3 v = Encombrement(id);
            bool long_x = v.x >= v.y;
            for (int i = 0; i < 40; i++)
            {
                bool tourne = i % 2 == 0 ? s.r.width >= s.r.height != long_x : s.R() < 0.5f;
                float lx = tourne ? v.y : v.x, lz = tourne ? v.x : v.y;
                float ecart = i < 20 ? 0.75f : 0.5f;
                if (s.r.width < lx + ecart * 2f || s.r.height < lz + ecart * 2f) continue;
                float f = i < 12 ? 0.25f : 1f;
                Vector2 c = s.r.center + new Vector2((s.R() - 0.5f) * (s.r.width - lx - ecart * 2f) * f, (s.R() - 0.5f) * (s.r.height - lz - ecart * 2f) * f);
                Rect e = new Rect(c.x - lx / 2f, c.y - lz / 2f, lx, lz);
                if (!Libre(s, e, ecart)) continue;
                GameObject t = Poser(s, id, c, tourne ? 90f : 0f, s.y0);
                s.pris.Add(e);
                bool grandX = lx >= lz;
                float grand = Mathf.Max(lx, lz), petit = Mathf.Min(lx, lz);
                int parCote = grand > 1.7f ? 2 : 1, n = 0;
                for (int k = 0; k < parCote * 2 && n < max; k++)
                {
                    if (s.R() < 0.2f) continue;
                    float u = parCote == 1 ? 0f : (k / 2 == 0 ? -0.24f : 0.24f) * grand;
                    float w = (k % 2 == 0 ? -1f : 1f) * (petit / 2f + 0.3f + s.R() * 0.12f);
                    Vector2 p = c + (grandX ? new Vector2(u, w) : new Vector2(w, u));
                    Chaise(s, chaises[s.h.Next(chaises.Length)], p, p - (grandX ? new Vector2(0f, w) : new Vector2(w, 0f)), -0.2f);
                    n++;
                }
                if (s.R() < 0.7f) Dessus(s, t, s.Un("vintage_oil_lamp", "russian_food_cans_01", "plastic_bottle_gallon", "Lantern_01", "potted_plant_04", "pot_enamel_01"), new Vector2((s.R() - 0.5f) * lx * 0.5f, (s.R() - 0.5f) * lz * 0.4f), s.R() * 360f);
                return true;
            }
            return false;
        }

        void Salon(Salle s)
        {
            string canape = s.Un("Sofa_01", "sofa_02", "sofa_03");
            if (AuMur(s, canape, out Rect e, out int c))
            {
                s.pris.Add(e);
                Poser(s, canape, e.center, LacetMur[c], s.y0);
                Vector2 dv = Devant(c);
                float prof = c < 2 ? e.height : e.width;
                Vector3 tb = Encombrement("coffee_table_round_01");
                Vector2 pt = e.center + dv * (prof / 2f + 0.42f + tb.y / 2f);
                Rect et = new Rect(pt.x - tb.x / 2f, pt.y - tb.x / 2f, tb.x, tb.x);
                if (PropLibrary.Has("coffee_table_round_01") && Libre(s, et, 0.02f))
                {
                    GameObject t = Poser(s, "coffee_table_round_01", pt, s.R() * 360f, s.y0);
                    s.pris.Add(et);
                    if (s.R() < 0.6f) Dessus(s, t, s.Un("russian_food_cans_01", "plastic_bottle_gallon"), new Vector2(s.R() - 0.5f, s.R() - 0.5f) * 0.3f, s.R() * 360f);
                    // un ou deux fauteuils tournés vers la table basse
                    Vector2 lat = new Vector2(dv.y, -dv.x);
                    for (int i = 0; i < 2; i++)
                        if (s.R() < 0.65f) Chaise(s, s.Un("GreenChair_01", "ArmChair_01", "Ottoman_01", "modern_arm_chair_01"), pt + lat * ((i == 0 ? -1f : 1f) * (tb.x / 2f + 0.75f)) + dv * 0.25f, pt);
                }
                // la télévision sur un petit meuble, en face du canapé
                int face = c ^ 1;
                GameObject m = Ranger(s, "side_table_01", face, c < 2 ? e.center.x : e.center.y);
                if (m != null) Dessus(s, m, s.Un("Television_01", "television_02", "boombox"), Vector2.zero, LacetMur[face]);
                // guéridon et lampe à côté du canapé
                Vector3 vc = Encombrement(canape);
                GameObject g = s.R() < 0.6f ? Ranger(s, "painted_wooden_nightstand", c, (c < 2 ? e.center.x : e.center.y) + (s.R() < 0.5f ? -1f : 1f) * (vc.x / 2f + 0.4f)) : null;
                if (g != null) Dessus(s, g, "vintage_oil_lamp", Vector2.zero, s.R() * 360f);
            }
            Ranger(s, s.Un("wooden_display_shelves_01", "wooden_bookshelf_worn", "Shelf_01", "steel_frame_shelves_03", "chinese_cabinet", "vintage_cabinet_01"));
            if (s.R() < 0.5f) Ranger(s, s.Un("potted_plant_01", "potted_plant_02"));
            if (s.Aire > 22f) Ranger(s, s.Un("wooden_bookshelf_worn", "vintage_wooden_drawer_01", "Rockingchair_01"));
            if (s.Aire > 30f) Table(s, "round_wooden_table_01", ChaisesMaison, 3);
        }

        static readonly string[] ChaisesMaison = { "painted_wooden_chair_01", "painted_wooden_chair_02" };
        static readonly string[] ChaisesCuisine = { "painted_wooden_chair_01", "painted_wooden_chair_02", "plastic_monobloc_chair_01" };

        void Repas(Salle s)
        {
            Table(s, s.Un("dining_table", "painted_wooden_table", "WoodenTable_01"), ChaisesCuisine, 4);
            GameObject four = Ranger(s, "electric_stove");
            if (four != null && s.R() < 0.6f) Dessus(s, four, s.Un("brass_pot_01", "pot_enamel_01"), new Vector2(0.08f, 0.05f), s.R() * 360f);
            GameObject buffet = Ranger(s, s.Un("side_table_01", "WoodenTable_01"));
            if (buffet != null) Dessus(s, buffet, "vintage_microwave", Vector2.zero, buffet.transform.eulerAngles.y - Avant(buffet.name));
            Ranger(s, s.Un("wooden_display_shelves_01", "Shelf_01", "vintage_cabinet_01"));
            if (s.R() < 0.4f) Ranger(s, "wooden_broom");
            GameObject m = Ranger(s, s.Un("vintage_wooden_drawer_01", "drawer_cabinet"));
            if (m != null && s.R() < 0.6f) Dessus(s, m, s.Un("russian_food_cans_01", "vintage_oil_lamp", "potted_plant_04", "book_encyclopedia_set_01"), Vector2.zero, s.R() * 360f);
            if (s.Aire > 24f) Salon(s);
        }

        void Chambre(Salle s)
        {
            int lits = s.Aire > 26f ? 2 : 1;
            for (int i = 0; i < lits; i++)
            {
                string lit = s.R() < 0.55f ? "old_bed_frame" : s.Un("vintage_day_bed", "GothicBed_01");
                if (!AuMur(s, lit, out Rect e, out int c)) continue;
                s.pris.Add(e);
                Poser(s, lit, e.center, LacetMur[c], s.y0);
                Vector3 v = Encombrement(lit), n = Encombrement("painted_wooden_nightstand");
                float centre = c < 2 ? e.center.x : e.center.y;
                string chevet = s.Un("painted_wooden_nightstand", "ClassicNightstand_01");
                GameObject g = Ranger(s, chevet, c, centre + (s.R() < 0.5f ? -1f : 1f) * (v.x / 2f + n.x / 2f + 0.12f));
                if (g != null && s.R() < 0.7f) Dessus(s, g, "vintage_oil_lamp", Vector2.zero, s.R() * 360f);
            }
            Ranger(s, s.Un("vintage_wooden_drawer_01", "wooden_bookshelf_worn", "drawer_cabinet"));
            if (s.R() < 0.6f) { if (AuMur(s, "painted_wooden_chair_02", out Rect e, out int c)) { s.pris.Add(e); Poser(s, "painted_wooden_chair_02", e.center, LacetMur[c], s.y0); } }
            if (s.R() < 0.5f) Ranger(s, "wicker_basket_01");
            if (s.R() < 0.5f) Ranger(s, s.Un("vintage_suitcase__a", "vintage_suitcase__b", "treasure_chest"));
        }

        void Bureaux(Salle s)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(s.Aire / 9f), 1, 8), poses = 0;
            // rangées de bureaux tournées dans le même sens, chaise derrière chacun
            Vector3 v = Encombrement("SchoolDesk_01"), ch = Encombrement("SchoolChair_01");
            bool surX = s.r.width >= s.r.height;
            float pasL = v.x + 0.9f, pasP = v.y + ch.y + 1.1f;
            for (float a = 1f; a < (surX ? s.r.width : s.r.height) - 1f && poses < n; a += pasP)
                for (float b = 0.9f; b < (surX ? s.r.height : s.r.width) - 0.9f && poses < n; b += pasL)
                {
                    if (s.R() < 0.25f) continue;
                    Vector2 p = surX ? new Vector2(s.r.xMin + a, s.r.yMin + b) : new Vector2(s.r.xMin + b, s.r.yMin + a);
                    float lx = surX ? v.y : v.x, lz = surX ? v.x : v.y;
                    Rect e = new Rect(p.x - lx / 2f, p.y - lz / 2f, lx, lz);
                    if (!Libre(s, e, 0.3f)) continue;
                    GameObject d = Poser(s, "SchoolDesk_01", p, (surX ? 90f : 0f) + (s.R() - 0.5f) * 6f, s.y0);
                    s.pris.Add(e);
                    Vector2 av = surX ? Vector2.right : Vector2.up;
                    Chaise(s, s.Un("SchoolChair_01", "SchoolChair_01", "plastic_monobloc_chair_01"), p + av * ((surX ? lx : lz) / 2f + ch.y / 2f + 0.12f), p, 0f);
                    if (s.R() < 0.25f) Dessus(s, d, "Television_01", Vector2.zero, (surX ? 90f : 0f) + 180f);
                    poses++;
                }
            int m = 1 + Mathf.RoundToInt(s.Aire / 16f);
            for (int i = 0; i < Mathf.Min(m, 6); i++) Ranger(s, s.Un("steel_frame_shelves_02", "drawer_cabinet", "drawer_cabinet", "wooden_bookshelf_worn"));
        }

        void Soins(Salle s)
        {
            // lits en ligne, tête contre le même mur, un chevet entre deux
            int c = s.r.width >= s.r.height ? s.h.Next(2) : 2 + s.h.Next(2);
            Vector3 v = Encombrement("old_bed_frame"), n = Encombrement("painted_wooden_nightstand");
            float min = (c < 2 ? s.r.xMin : s.r.yMin) + v.x / 2f + 0.1f, max = (c < 2 ? s.r.xMax : s.r.yMax) - v.x / 2f - 0.1f;
            float pas = v.x + n.x + 0.5f;
            int k = 0;
            for (float t = min; t <= max && k < 8; t += pas)
            {
                bool porte = false;
                foreach (Baie b in s.baies) if (b.cote == c && b.porte && t + v.x / 2f > b.a - 0.1f && t - v.x / 2f < b.b + 0.1f) porte = true;
                Rect e = Emprise(s, c, t, v.x, v.y, 0.04f);
                if (porte || !Libre(s, e, 0.05f)) continue;
                Poser(s, "old_bed_frame", e.center, LacetMur[c] + (s.R() < 0.2f ? (s.R() - 0.5f) * 14f : 0f), s.y0);
                s.pris.Add(e);
                k++;
                if (t + pas / 2f + n.x / 2f < max + v.x / 2f && s.R() < 0.75f)
                {
                    GameObject g = Ranger(s, "painted_wooden_nightstand", c, t + pas / 2f);
                    if (g != null && s.R() < 0.4f) Dessus(s, g, "medical_box", Vector2.zero, LacetMur[c]);
                }
            }
            for (int i = 0; i < 1 + Mathf.Min(3, (int)(s.Aire / 18f)); i++) Ranger(s, s.Un("steel_frame_shelves_02", "steel_frame_shelves_01", "drawer_cabinet"));
            Ranger(s, "plastic_monobloc_chair_01");
            for (int i = 0; i < 1 + s.h.Next(2); i++) AuSol(s, "wheelchair_01", 0.1f);
            if (s.R() < 0.5f) AuSol(s, "WetFloorSign_01", 0.35f);
        }

        void Travaux(Salle s, bool depot)
        {
            if (!depot)
            {
                // établi contre un mur, avec de quoi travailler dessus
                GameObject t = Ranger(s, "WoodenTable_01");
                if (t != null)
                {
                    Dessus(s, t, "oil_tin", new Vector2(0.15f, 0.1f), s.R() * 360f);
                    if (s.R() < 0.6f) Dessus(s, t, "metal_jerrycan", new Vector2(-0.2f, -0.1f), s.R() * 360f);
                }
                if (s.R() < 0.7f) Ranger(s, s.Un("tool_cart", "industrial_storage_cart"));
                GameObject e2 = Ranger(s, "WoodenTable_01");
                if (e2 != null)
                {
                    Dessus(s, e2, "drill_press_01", new Vector2(0f, 0f), e2.transform.eulerAngles.y - Avant("WoodenTable_01"));
                    Dessus(s, e2, s.Un("handsaw_wood", "pipe_wrench", "spray_paint_bottles"), new Vector2(0.35f, 0.05f), s.R() * 360f);
                }
                if (s.R() < 0.8f) Ranger(s, "metal_tool_chest");
                if (s.R() < 0.4f) Ranger(s, "old_military_compressor");
                if (s.R() < 0.4f) Ranger(s, "metal_stool_01");
                if (s.R() < 0.35f) Ranger(s, "portable_welding_cart");
            }
            if (depot && s.r.width > 7f && s.r.height > 7f)
            {
                // allées de rayonnages dos à dos
                Vector3 v = Encombrement("steel_frame_shelves_01");
                bool surX = s.r.width >= s.r.height;
                float fin = surX ? s.r.xMax : s.r.yMax;
                for (float a = (surX ? s.r.xMin : s.r.yMin) + 2.4f; a < fin - 2.4f; a += 2f * v.y + 2.1f)
                    for (float b = 1.9f; b < (surX ? s.r.height : s.r.width) - 1.9f; b += v.x + 0.02f)
                        for (int k = 0; k < 2; k++)
                        {
                            if (s.R() < 0.14f) continue;
                            float u = a + (k == 0 ? -1f : 1f) * (v.y / 2f + 0.02f), w = (surX ? s.r.yMin : s.r.xMin) + b;
                            Vector2 p = surX ? new Vector2(u, w) : new Vector2(w, u);
                            float lx = surX ? v.y : v.x, lz = surX ? v.x : v.y;
                            Rect e = new Rect(p.x - lx / 2f, p.y - lz / 2f, lx, lz);
                            if (!Libre(s, e, 0f)) continue;
                            Poser(s, "steel_frame_shelves_01", p, surX ? (k == 0 ? 270f : 90f) : (k == 0 ? 180f : 0f), s.y0);
                            s.pris.Add(e);
                        }
            }
            int n = Mathf.Clamp(Mathf.RoundToInt(s.Aire / 12f), 1, 5);
            for (int i = 0; i < n; i++) Ranger(s, s.Un("steel_frame_shelves_01", "steel_frame_shelves_02", "steel_frame_shelves_01"));
            // fûts groupés dans un coin
            if (AuMur(s, "barrel_03", out Rect f, out int c))
            {
                s.pris.Add(f);
                Poser(s, "barrel_03", f.center, s.R() * 360f, s.y0);
                float d = Mathf.Max(f.width, f.height) + 0.05f;
                Vector2 lat = c < 2 ? Vector2.right : Vector2.up;
                for (int i = 1; i < 1 + s.h.Next(4); i++)
                {
                    Vector2 p = f.center + (i < 3 ? lat * (d * (i == 1 ? 1f : -1f)) : Devant(c) * d);
                    Rect e = new Rect(p.x - d / 2f + 0.03f, p.y - d / 2f + 0.03f, d - 0.06f, d - 0.06f);
                    if (!Libre(s, e, 0f)) continue;
                    s.pris.Add(e);
                    Poser(s, "barrel_03", p, s.R() * 360f, s.y0);
                }
            }
            if (s.R() < 0.55f) Ranger(s, "portable_generator");
            if (s.R() < 0.6f) Ranger(s, "hand_truck");
            if (s.R() < 0.6f) Pile(s, s.Un("plastic_crate_01", "plastic_crate_02", "industrial_pastic_container"), 1 + s.h.Next(4));
            if (s.R() < 0.4f) Ranger(s, s.Un("wooden_ladder", "propane_tank", "old_military_crate__a", "old_military_crate__b"));
            if (s.R() < 0.7f) Pile(s, "old_tyre", 2 + s.h.Next(3));
            if (s.R() < 0.6f) Pile(s, "cement_bag", 2 + s.h.Next(3));
        }

        /// Pile d'objets identiques contre un mur.
        void Pile(Salle s, string id, int n)
        {
            if (!AuMur(s, id, out Rect e, out int c)) return;
            s.pris.Add(e);
            float y = s.y0;
            float h = Encombrement(id).z;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = e.center + new Vector2(s.R() - 0.5f, s.R() - 0.5f) * 0.05f + Devant(c) * 0.02f;
                Poser(s, id, p, LacetMur[c] + (s.R() - 0.5f) * 14f, y, i == 0);
                y += h * 0.96f;
            }
        }

        /// Petit objet au sol, hors du passage.
        void AuSol(Salle s, string id, float marge)
        {
            if (!PropLibrary.Has(id)) return;
            Vector3 v = Encombrement(id);
            float l = Mathf.Max(v.x, v.y);
            for (int i = 0; i < 20; i++)
            {
                if (s.r.width < l + 0.2f || s.r.height < l + 0.2f) return;
                Vector2 p = new Vector2(Mathf.Lerp(s.r.xMin + l / 2f, s.r.xMax - l / 2f, s.R()), Mathf.Lerp(s.r.yMin + l / 2f, s.r.yMax - l / 2f, s.R()));
                // le désordre s'accumule le long des murs, pas au milieu
                if (s.R() < 0.75f)
                {
                    int c = s.h.Next(4);
                    if (c == 0) p.y = s.r.yMin + l / 2f + 0.05f; else if (c == 1) p.y = s.r.yMax - l / 2f - 0.05f; else if (c == 2) p.x = s.r.xMin + l / 2f + 0.05f; else p.x = s.r.xMax - l / 2f - 0.05f;
                }
                Rect e = new Rect(p.x - l / 2f, p.y - l / 2f, l, l);
                if (!Libre(s, e, marge)) continue;
                s.pris.Add(e);
                Poser(s, id, p, s.R() * 360f, s.y0, v.z > 0.25f);
                return;
            }
        }

        void Amenager(Transform root, Rect piece, float y0, float haut, Usage use, int index, List<Baie> baies, List<Rect> gravats, bool butin, System.Random h)
        {
            var s = new Salle { root = root, r = Rect.MinMaxRect(piece.xMin + 0.155f, piece.yMin + 0.155f, piece.xMax - 0.155f, piece.yMax - 0.155f), y0 = y0, haut = haut, h = h, use = use, baies = baies };
            if (s.r.width < 1.2f || s.r.height < 1.2f) return;
            // devant chaque porte : un passage libre
            foreach (Baie b in baies)
                if (b.porte)
                {
                    float m = (b.a + b.b) / 2f, l = b.b - b.a + 0.3f;
                    s.pris.Add(Emprise(s, b.cote, m, l, 1.15f, 0f));
                }
            foreach (Rect g in gravats) s.pris.Add(g);
            if (butin) Butin(s, use);
            switch (use)
            {
                case Usage.Bureau: Bureaux(s); break;
                case Usage.Hopital: Soins(s); break;
                case Usage.Atelier: Travaux(s, false); break;
                case Usage.Entrepot: Travaux(s, true); break;
                default:
                    if (index != 0) { if (s.R() < 0.65f) Chambre(s); else Salon(s); }
                    else if (s.R() < 0.5f) Salon(s); else Repas(s);
                    break;
            }
            int n = 2 + h.Next(3);
            for (int i = 0; i < n; i++) AuSol(s, s.Un("cardboard_box_01", "cardboard_box_01", "plastic_container", "trashbag", "russian_food_cans_01", "can_rusted", "bleach_bottle", "plastic_crate_02"), 0.05f);
        }

        /// Le meuble à fouiller : même nombre et même ordre qu'avant, pour que les sauvegardes retrouvent leurs caisses.
        void Butin(Salle s, Usage use)
        {
            bool atelier = use == Usage.Entrepot || use == Usage.Atelier;
            string id = atelier ? "wooden_crate_02" : s.Un("painted_wooden_cabinet", "GothicCommode_01");
            Rect e; int c;
            if (!AuMur(s, id, out e, out c) && !AuMur(s, id, out e, out c, marge: 0f))
            {
                Vector3 v = Encombrement(id);
                e = Emprise(s, 1, s.r.center.x, v.x, v.y, 0.03f); c = 1;
            }
            s.pris.Add(e);
            GameObject go = Poser(s, id, e.center, LacetMur[c], s.y0);
            if (go == null) return;
            go.name = atelier ? "Caisse" : "Commode";
            LootCrate l = go.AddComponent<LootCrate>();
            l.table = (LootTable)(atelier ? 4 : use == Usage.Hopital ? 2 : 0);
            Crates.Add(go.transform);
        }
    }
}
