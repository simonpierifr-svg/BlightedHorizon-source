using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Bâtiments ajoutés aux lieux qui gardent leur plan d'origine : chacun reçoit ce que son nom annonce.</summary>
    public partial class WorldGenerator
    {
        static readonly string[] completes = { "hopital", "usine", "gare", "centrale", "epuration", "carriere", "excavatrice", "lancement", "helix", "radio", "antenne", "decharge", "phare", "station_n", "station_s", "supermarche", "nomades" };

        void Completer()
        {
            if (monde < 2 || !Reel) return;
            Palette_(); partRuines = 0.2f;
            foreach (Poi p in Pois)
            {
                if (plans.ContainsKey(p.id)) continue;
                int bit = System.Array.IndexOf(completes, p.id); if (bit < 0) continue;
                // le joueur a bâti ici dans une ancienne partie : le lieu reste comme il l'a connu (bits 20 à 30 du numéro de règles)
                bit = 20 + bit % 11;
                if (ProtegerGraine == seed) foreach (Vector3 v in Proteger) if (new Vector2(v.x - p.position.x, v.z - p.position.z).magnitude < p.radius * 1.25f + 30f) monde |= 1 << bit;
                if ((monde >> bit & 1) != 0) continue;
                Transform g = null; Transform G() => g != null ? g : g = Group(p.displayName);
                Vector3 S(float x, float z) => new Vector3(x, SolAt(x, z), z);
                // bâtiment tourné vers le centre du lieu
                void B1(string nom, float w, float d, float h, Material m, Usage u, string cle = null) => TryPlace(p, Mathf.Max(w, d) + 1f, Mathf.Max(w, d) + 1f, (x, z) =>
                {
                    Plan q = new Plan { p = p }; Vector3 v = p.position - new Vector3(x, 0f, z); int face = Mathf.Abs(v.x) > Mathf.Abs(v.z) ? (v.x > 0f ? 1 : 3) : (v.z > 0f ? 0 : 2);
                    Bat(q, nom, x - p.position.x, z - p.position.z, w, d, h, face, m, u, G());
                    if (cle != null) Facade(q, cle, x - p.position.x, z - p.position.z, d, face, 3.65f, Mathf.Min(6f, w * 0.7f), G());
                }, 60, p.radius + 8f);
                void H1(float l, float pr, float h, int num, int tole, float loin = 0f) => TryPlace(p, l + 1f, pr + 1f, (x, z) => Hangar(S(x, z), z > p.position.z ? 0f : 180f, l, pr, h, 0.2f + 0.7f * Hach(x, z), num, G(), VE, tole), 60, loin > 0f ? p.radius * loin : p.radius + 10f);
                void Pose(float w, System.Action<Vector3, float> f) => TryPlace(p, w, w, (x, z) => f(S(x, z), 360f * Hach(z, x)), 50, p.radius + 4f);
                void Mur(Mur_ genre, float h, float r) { Vector3 c = p.position; Rempart(new List<Vector3> { c + new Vector3(-r, 0f, r), c + new Vector3(r, 0f, r), c + new Vector3(r, 0f, -r), c + new Vector3(-r, 0f, -r), c + new Vector3(-r, 0f, r) }, genre, h, G()); }
                switch (p.id)
                {
                    case "hopital":
                        B1("Pavillon", 16f, 10f, 6.6f, mPlaster, Usage.Hopital); B1("Pharmacie", 11f, 9f, 6.6f, mBrick, Usage.Hopital, "pharmacie"); B1("Morgue", 10f, 8f, 3.4f, mConcrete, Usage.Hopital); Pose(16f, (v, a) => { Helisurface(v, 0f, G()); Helicoptere(v + Vector3.up * 0.1f, a, G()); }); break;
                    case "usine":
                        H1(15f, 20f, 7.5f, 1, TG); H1(15f, 20f, 7.5f, 2, TO); B1("Atelier", 16f, 11f, 6f, mMetal, Usage.Atelier); B1("Vestiaires", 12f, 8f, 3.4f, mBrick, Usage.Bureau); Pose(9f, (v, a) => Cuve(v, 3.4f, 6.4f, TG, G())); Pose(9f, (v, a) => Cuve(v, 3.4f, 6.4f, RI, G())); Pose(8f, (v, a) => ChateauDEau(v, 14f, BL, G())); break;
                    case "gare":
                        B1("Gare", 20f, 10f, 6.8f, mBrick, Usage.Bureau, "triage"); B1("Maison du chef de gare", 9f, 8f, 6.4f, mPlaster, Usage.Maison); H1(14f, 22f, 7.5f, 1, TO); Pose(13f, (v, a) => Halle(v, 90f * Mathf.Round(a / 90f), 6f, 10f, 3.4f, TG, G())); Pose(7f, (v, a) => ChateauDEau(v, 8f, BO, G(), true)); break;
                    case "centrale":
                        B1("Salle des transformateurs", 18f, 12f, 8f, mConcrete, Usage.Atelier); B1("Bureaux", 14f, 10f, 9.8f, mConcrete, Usage.Bureau); Pose(10f, (v, a) => Cuve(v, 4f, 7f, BL, G())); Pose(10f, (v, a) => Cuve(v, 4f, 7f, BL, G())); H1(14f, 18f, 7f, 0, TG); break;
                    case "epuration":
                        B1("Station de pompage", 13f, 9f, 5f, mBrick, Usage.Atelier); B1("Laboratoire d'analyses", 10f, 8f, 3.4f, mPlaster, Usage.Hopital); Pose(8f, (v, a) => Cuve(v, 3f, 5.6f, TG, G())); Pose(8f, (v, a) => Cuve(v, 3f, 5.6f, TG, G())); break;
                    case "carriere":
                        B1("Bureau du carrier", 9f, 7f, 3.3f, mPlanks, Usage.Bureau); B1("Atelier des engins", 14f, 10f, 5.4f, mMetal, Usage.Atelier); Pose(7f, (v, a) => Citerne(v, a, JA, G(), 5f)); break;
                    case "excavatrice":
                        B1("Atelier d'entretien", 14f, 10f, 5.4f, mMetal, Usage.Atelier); B1("Baraque de chantier", 9f, 6f, 3.3f, mMetal, Usage.Bureau); Pose(8f, (v, a) => Citerne(v, a, JA, G())); break;
                    case "lancement":
                        H1(20f, 26f, 11f, 1, TG, 0.72f); H1(20f, 26f, 11f, 2, TG, 0.72f); B1("Centre de contrôle", 20f, 12f, 6.8f, mConcrete, Usage.Bureau); Pose(12f, (v, a) => Radar(v, a, G())); Pose(9f, (v, a) => Cuve(v, 3.6f, 7f, BL, G())); Pose(9f, (v, a) => Cuve(v, 3.6f, 7f, BL, G())); break;
                    case "helix":
                        B1("Annexe Helix", 16f, 11f, 9.8f, mConcrete, Usage.Hopital); B1("Entrepôt Helix", 18f, 12f, 7f, mMetal, Usage.Entrepot); Pose(8f, (v, a) => Cuve(v, 2.8f, 5.6f, BL, G())); break;
                    case "radio":
                        B1("Local technique", 8f, 6f, 3.3f, mConcrete, Usage.Atelier); Pose(12f, (v, a) => Radar(v, a, G())); break;
                    case "antenne":
                        B1("Local technique", 8f, 6f, 3.3f, mBunker, Usage.Atelier); Pose(4f, (v, a) => Pylone(v, 20f, G())); break;
                    case "decharge":
                        Mur(Mur_.Tole, 2.6f, p.radius * 1.05f); for (int i = 0; i < 7; i++) { int n = i; Pose(5.4f, (v, a) => PileDAutos(v, a, n, G())); } for (int i = 0; i < 6; i++) { int n = i; Pose(6f, (v, a) => TasFerraille(v, n, G())); } B1("Baraque du ferrailleur", 9f, 7f, 3.3f, mMetal, Usage.Atelier); break;
                    case "phare":
                        partRuines = 0f; B1("Maison du gardien", 9.5f, 7.5f, 6.4f, mPlaster, Usage.Maison); partRuines = 0.2f; break;
                    case "station_n": case "station_s":
                        B1("Garage", 12f, 9f, 5f, mMetal, Usage.Atelier, "garage"); break;
                    case "supermarche":
                        B1("Maison", 9f, 8f, 6.4f, mBrick, Usage.Maison); B1("Café", 10f, 9f, 6.6f, mPlaster, Usage.Maison, "cafe"); break;
                    case "nomades":
                        partRuines = 0f; Mur(Mur_.Rondins, 3f, p.radius * 1.18f); foreach (float s in new[] { -1f, 1f }) Mirador(S(p.position.x + s * p.radius * 1.05f, p.position.z - s * p.radius * 1.05f), s > 0f ? 135f : 315f, false, "nomades", G());
                        for (int i = 0; i < 4; i++) { int c = new[] { RO, JA, VE, RO }[i]; Pose(4f, (v, a) => Etal(v, a, c, G())); } Pose(5f, (v, a) => Puits(v, G())); Pose(5f, (v, a) => Eolienne(v, a, 8f, G())); B1("Atelier du recycleur", 9f, 7f, 3.4f, mMetal, Usage.Atelier); B1("Auberge", 11f, 9f, 6.4f, mPlanks, Usage.Maison, "cafe"); partRuines = 0.2f; break;
                }
            }
            partRuines = 0.45f; Physics.SyncTransforms();
        }

        /// Fusée à deux étages et quatre propulseurs sur sa table, tour de service en treillis avec ses bras.
        void Fusee(Vector3 p, float lacet, Transform g)
        {
            Palette_(); var mb = Dessin(); const int N = 28;
            void T(int m, float y0, float y1, float a, float b) => Tube(mb, m, new Vector3(0f, y0, 0f), new Vector3(0f, y1, 0f), a, b, N, 4f);
            for (int k = 0; k < 4; k++) { Quaternion q = Quaternion.Euler(0f, 45f + k * 90f, 0f); Barre(mb, AC, q * new Vector3(0f, 0f, 3.4f), q * new Vector3(0f, 3f, 1.9f), 0.45f); }
            Tube(mb, NO, new Vector3(0f, 1f, 0f), new Vector3(0f, 2.6f, 0f), 1.15f, 0.5f, 20);
            T(NO, 2.6f, 3.4f, 1.9f, 2f); T(BL, 3.4f, 13f, 2f, 2f); T(NO, 13f, 14.2f, 2.01f, 2.01f); T(BL, 14.2f, 23f, 2f, 2f); T(RO, 23f, 23.6f, 2.02f, 2.02f); T(NO, 23.6f, 25.4f, 2f, 1.6f);
            T(BL, 25.4f, 32f, 1.6f, 1.6f); T(NO, 32f, 32.5f, 1.62f, 1.62f); T(BL, 32.5f, 33.6f, 1.6f, 1.95f); T(BL, 33.6f, 37f, 1.95f, 1.95f);
            float[] og = { 1.95f, 1.86f, 1.62f, 1.22f, 0.66f, 0.06f }; for (int k = 0; k < 5; k++) T(BL, 37f + k * 1.05f, 38.05f + k * 1.05f, og[k], og[k + 1]);
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, k * 90f + 20f, 0f); Vector3 o = q * new Vector3(0f, 0f, 2.75f);
                Tube(mb, NO, o + Vector3.up * 1.3f, o + Vector3.up * 2.4f, 0.62f, 0.34f, 16); Tube(mb, BL, o + Vector3.up * 2.4f, o + Vector3.up * 14f, 0.72f, 0.72f, 18, 4f);
                Tube(mb, RO, o + Vector3.up * 11.6f, o + Vector3.up * 12.1f, 0.735f, 0.735f, 18); Tube(mb, BL, o + Vector3.up * 14f, o + Vector3.up * 16.2f, 0.72f, 0.05f, 18);
                Quaternion r = Quaternion.Euler(0f, k * 90f + 65f, 0f); Bloc(mb, NO, r * new Vector3(0f, 4.6f, 2.9f), new Vector3(0.12f, 2.6f, 1.9f), r);
            }
            // tour de service, dans l'axe +x : quatre montants, ceintures, croisillons, paliers et bras
            const float cx = 6f, c = 1.7f, H = 44f, pas = 3.6f; Vector3[] coin = { new Vector3(cx - c, 0f, -c), new Vector3(cx + c, 0f, -c), new Vector3(cx + c, 0f, c), new Vector3(cx - c, 0f, c) };
            foreach (Vector3 k in coin) Barre(mb, RO, k, k + Vector3.up * H, 0.3f);
            int etage = 0;
            for (float y = 0f; y < H - 1f; y += pas, etage++)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 a = coin[k], b = coin[(k + 1) % 4]; int m = etage % 2 == 0 ? RO : BL;
                    Barre(mb, m, a + Vector3.up * (y + pas), b + Vector3.up * (y + pas), 0.18f); Barre(mb, m, (etage % 2 == 0 ? a : b) + Vector3.up * y, (etage % 2 == 0 ? b : a) + Vector3.up * (y + pas), 0.13f);
                    if (k == 0) B(mb, AC, cx, y + pas - 0.1f, 0f, 2f * c, 0.06f, 2f * c);
                }
            foreach (float y in new[] { 14.4f, 25.2f, 32.4f }) { float x1 = y > 25f ? 1.75f : 2.15f; foreach (float z in new[] { -0.6f, 0.6f }) { Barre(mb, RO, new Vector3(cx - c, y, z), new Vector3(x1, y, z), 0.14f); Barre(mb, RO, new Vector3(cx - c, y + 1.8f, z), new Vector3(x1, y + 0.9f, z), 0.1f); } B(mb, AC, (cx - c + x1) / 2f, y, 0f, cx - c - x1, 0.05f, 1.2f); Fil(mb, NO, new Vector3(cx - c, y - 0.5f, 0f), new Vector3(x1, y - 1.4f, 0f), 0.12f); }
            Tube(mb, AC, new Vector3(cx, H, 0f), new Vector3(cx, H + 9f, 0f), 0.09f, 0.03f, 8);
            Fin("Fusée Orion", mb, g, p, Quaternion.Euler(0f, lacet, 0f), false); Eclairer(p + Vector3.up * 9f + Quaternion.Euler(0f, lacet, 0f) * new Vector3(0f, 0f, 9f), 6000f, 34f, g);
        }

        /// Habillage d'une bouche de métro : carreaux de faïence, corniche, marquise vitrée sur poteaux et enseigne éclairée.
        void BoucheMetro(Vector3 p, Vector3 porte, Transform g)
        {
            Palette_(); Material carreau = Res("M_metro") != null ? Photo("M_metro", null, 0.45f) : mConcrete; float lacet = Quaternion.LookRotation(porte).eulerAngles.y; Quaternion q = Quaternion.Euler(0f, lacet, 0f);
            Vector3 L(float x, float y, float z) => p + q * new Vector3(x, y, z);
            Box("Faïence", L(0f, 1.5f, -4.53f), new Vector3(9.1f, 3.4f, 0.07f), carreau, g, lacet, false); foreach (float s in new[] { -1f, 1f }) { Box("Faïence", L(s * 4.53f, 1.5f, 0f), new Vector3(0.07f, 3.4f, 9.1f), carreau, g, lacet, false); Box("Faïence", L(s * 2.98f, 1.5f, 4.53f), new Vector3(3.15f, 3.4f, 0.07f), carreau, g, lacet, false); }
            Box("Faïence", L(0f, 2.8f, 4.53f), new Vector3(2.82f, 0.8f, 0.07f), carreau, g, lacet, false);
            var mb = Dessin();
            foreach (float s in new[] { -1f, 1f }) { B(mb, VE, 0f, 3.25f, s * 4.6f, 9.5f, 0.35f, 0.3f); B(mb, VE, s * 4.6f, 3.25f, 0f, 0.3f, 0.35f, 9.5f); B(mb, BE, s * 1.52f, 1.2f, 4.62f, 0.24f, 2.5f, 0.2f); }
            // marquise : quatre poteaux de fonte, longerons, traverses et tôle
            foreach (float x in new[] { -2.5f, 2.5f }) foreach (float z in new[] { 5.2f, 7.8f }) { Tube(mb, VE, new Vector3(x, -0.6f, z), new Vector3(x, 0.35f, z), 0.14f, 0.1f, 12); Tube(mb, VE, new Vector3(x, 0.35f, z), new Vector3(x, 2.85f, z), 0.065f, 0.065f, 12); Tube(mb, VE, new Vector3(x, 2.65f, z), new Vector3(x, 2.85f, z), 0.07f, 0.15f, 12); }
            foreach (float x in new[] { -2.5f, 2.5f }) Barre(mb, VE, new Vector3(x, 2.92f, 4.5f), new Vector3(x, 2.92f, 8.3f), 0.14f);
            for (int k = 0; k < 5; k++) Barre(mb, VE, new Vector3(-2.7f, 3f, 4.7f + k * 0.88f), new Vector3(2.7f, 3f, 4.7f + k * 0.88f), 0.08f);
            B(mb, TG, 0f, 3.08f, 6.5f, 5.8f, 0.05f, 4f);
            foreach (float s in new[] { -1f, 1f }) { for (float z = 5.2f; z < 7.9f; z += 0.26f) Barre(mb, VE, new Vector3(s * 2.5f, 0f, z), new Vector3(s * 2.5f, 1f, z), 0.028f); Barre(mb, VE, new Vector3(s * 2.5f, 1.02f, 5.2f), new Vector3(s * 2.5f, 1.02f, 7.8f), 0.05f); }
            Fin("Bouche de métro", mb, g, p, q); Enseigne("metro", L(0f, 3.45f, 8.4f), lacet, 4.4f, g); Eclairer(L(0f, 2.7f, 6.5f), 1500f, 11f, g);
            Reserver(L(0f, 0f, 6.5f).x, L(0f, 0f, 6.5f).z, 4f);
        }

        /// Tour de refroidissement : coque de béton en hyperboloïde posée sur ses poteaux en V.
        void TourRefroidissement(Vector3 p, float r, float h, Transform g)
        {
            Palette_(); var mb = Dessin(); const int N = 40, E = 12; float bas = 3.6f;
            float R(float t) { float u = (t - 0.72f) / 0.72f; return r * 0.62f * Mathf.Sqrt(1f + 1.6f * u * u); }
            for (int i = 0; i < E; i++) { float a = i / (float)E, b = (i + 1) / (float)E; Tube(mb, BE, Vector3.up * Mathf.Lerp(bas, h, a), Vector3.up * Mathf.Lerp(bas, h, b), R(a), R(b), N, 6f); }
            Tube(mb, BE, Vector3.up * (h - 0.5f), Vector3.up * (h + 0.1f), R(1f) + 0.25f, R(1f) + 0.25f, N, 6f, true); Tube(mb, NO, Vector3.up * h, Vector3.up * (h + 0.14f), R(1f) - 0.3f, R(1f) - 0.3f, N, 2f, true);
            Tube(mb, BE, Vector3.down * 1f, Vector3.up * 0.5f, R(0f) + 0.9f, R(0f) + 0.9f, N, 4f, true); Tube(mb, NO, Vector3.up * 0.4f, Vector3.up * bas, R(0f) - 1.6f, R(0f) - 1.6f, N, 2f);
            for (int k = 0; k < 20; k++) { Vector3 V(float a, float ray, float y) => Quaternion.Euler(0f, a * 18f, 0f) * Vector3.forward * ray + Vector3.up * y; Barre(mb, BE, V(k, R(0f) + 0.5f, 0.3f), V(k + 0.5f, R(0f) - 0.05f, bas + 0.2f), 0.42f); Barre(mb, BE, V(k + 1, R(0f) + 0.5f, 0.3f), V(k + 0.5f, R(0f) - 0.05f, bas + 0.2f), 0.42f); }
            Fin("Tour de refroidissement", mb, g, p, Quaternion.identity, false);
        }

        /// Épaves empilées, comme chez un ferrailleur.
        void PileDAutos(Vector3 v, float lacet, int n, Transform g)
        {
            string[] ids = { "sf_epave_berline", "sf_epave_suv", "sf_epave_berline2", "sf_epave_pickup", "covered_car" };
            float y = 0f;
            for (int k = 0; k < 2 + n % 2; k++)
            {
                string id = ids[(n * 2 + k * 3) % (k == 0 ? 5 : 4)]; if (!PropLibrary.Has(id)) continue;
                GameObject o = PropLibrary.Spawn(id, v + Vector3.up * y, lacet + (Hach(n, k) - 0.5f) * 24f + k * 180f, id.Contains("pickup") ? 5.3f : 4.6f, g, true, false, Hide); if (o == null) continue;
                o.transform.rotation = Quaternion.Euler((Hach(k, n) - 0.5f) * 6f, 0f, (Hach(n + 3, k) - 0.5f) * 6f) * o.transform.rotation; y += 1.18f;
            }
        }

        /// Monticule de tôles, de tubes et de pneus emmêlés.
        void TasFerraille(Vector3 v, int n, Transform g)
        {
            var mb = Dessin(); int[] m = { RI, TG, RI, TO, VE, RI, AC, BL, JA };
            for (int i = 0; i < 70; i++)
            {
                float a = Hach(i, n) * 6.283f, d = Mathf.Sqrt(Hach(n + 1, i)) * 2.7f, y = Mathf.Max(0.1f, (2.9f - d) * 0.62f * Mathf.Sqrt(Hach(i, n + 7))); Vector3 c = new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
                Quaternion q = Quaternion.Euler(Hach(i, 3f) * 90f - 45f, Hach(i, 5f) * 360f, Hach(i, 9f) * 70f - 35f);
                if (i % 7 == 0) { Tube(mb, NO, c - q * Vector3.up * 0.1f, c + q * Vector3.up * 0.1f, 0.33f, 0.33f, 16, 1f, true); Tube(mb, RI, c - q * Vector3.up * 0.105f, c + q * Vector3.up * 0.105f, 0.17f, 0.17f, 12, 1f, true); }
                else if (i % 4 == 1) Tube(mb, m[i % m.Length], c - q * Vector3.right * (0.5f + Hach(i, 1f)), c + q * Vector3.right * (0.5f + Hach(i, 2f)), 0.05f, 0.05f, 8);
                else Bloc(mb, m[i % m.Length], c, new Vector3(0.5f + 1.1f * Hach(i, 11f), 0.03f + (i % 5 == 0 ? 0.35f : 0f), 0.4f + 0.8f * Hach(i, 13f)), q);
            }
            Fin("Monticule de ferraille", mb, g, v, Quaternion.identity);
        }

        static float Hach(float a, float b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }
    }
}
