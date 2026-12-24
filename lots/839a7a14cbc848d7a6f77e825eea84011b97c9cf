using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Complexe Helix : les volumes de béton posés par BuildPlaces reçoivent un vrai habillage (bardage, bandeaux vitrés,
    /// entrée, enseigne, toiture technique, enceinte barbelée). Rien n'est tiré dans rng : l'île ne change pas.
    /// </summary>
    public partial class WorldGenerator
    {
        Material mEnseigneHelix;

        void HabillerHelix()
        {
            Poi p = Get("helix");
            if (p == null || !Reel) return;
            Transform g = _root.Find(p.displayName);
            if (g == null) return;
            Peintures();
            mEnseigneHelix = Photo("M_enseigne_helix", null, 0.2f, 0f);
            var h = new System.Random(seed * 7919 + 3);
            var blocs = new List<Transform>();
            foreach (Transform t in g) blocs.Add(t);
            foreach (Transform t in blocs)
            {
                if (!t.TryGetComponent(out MeshRenderer r)) continue;
                Bounds b = r.bounds;
                if (t.name == "Bunker") Labo(b, h, g, true, 0.8f);
                else if (t.name == "Étage") Labo(b, h, g, false, 0f);
                else if (t.name == "Bloc") Annexe(b, h, g);
                else if (t.name == "Mur d'enceinte") MurBarbele(b, g);
            }
        }

        // les quatre faces d'un volume : milieu du bas, direction le long du mur, normale, longueur
        static IEnumerable<(Vector3 bas, Vector3 le, Vector3 n, float l)> Faces(Bounds b, float y)
        {
            Vector3 c = new Vector3(b.center.x, y, b.center.z);
            yield return (c + Vector3.back * b.extents.z, Vector3.right, Vector3.back, b.size.x);
            yield return (c + Vector3.forward * b.extents.z, Vector3.left, Vector3.forward, b.size.x);
            yield return (c + Vector3.left * b.extents.x, Vector3.back, Vector3.left, b.size.z);
            yield return (c + Vector3.right * b.extents.x, Vector3.forward, Vector3.right, b.size.z);
        }

        // sous-matières : 0 bardage blanc, 1 vitre, 2 métal, 3 béton, 4 enseigne, 5 rouille
        Material[] MatLabo() => new[] { mPeintBlanc, mVitreSombre, mTole, mBunker, mEnseigneHelix, Photo("M_rouille", null, 0.15f, 0.2f) };

        // soubassement : sur une pente, le béton descend jusque dans le sol au lieu de flotter
        static void Semelle(MeshBuilder mb, Bounds b, float y, float prof) =>
            Bloc(mb, 3, new Vector3(b.center.x, y - prof / 2f, b.center.z), new Vector3(b.size.x + 0.5f, prof, b.size.z + 0.5f), Quaternion.identity, 4f);

        void Labo(Bounds b, System.Random h, Transform g, bool entree, float enterre)
        {
            var mb = new MeshBuilder(6);
            float y0 = b.min.y + enterre, haut = b.max.y - y0;
            float bas = haut > 5f ? 2.0f : 1.1f, sommet = bas + (haut > 5f ? 1.9f : 1.5f);
            if (entree) Semelle(mb, b, y0 + 0.15f, 7f);
            int face = 0;
            foreach (var (c, le, n, l) in Faces(b, y0))
            {
                Quaternion q = Quaternion.LookRotation(n);
                bool facade = entree && face == 0;
                if (entree) Bloc(mb, 3, c + n * 0.06f + Vector3.up * 0.45f, new Vector3(l + 0.24f, 0.6f, 0.14f), q, 3f);
                // bandeau vitré continu, montants, vitres cassées ou condamnées
                Bloc(mb, 1, c + n * 0.02f + Vector3.up * (bas + sommet) / 2f, new Vector3(l - 1.2f, sommet - bas, 0.06f), q);
                Bloc(mb, 2, c + n * 0.09f + Vector3.up * bas, new Vector3(l - 1f, 0.09f, 0.22f), q);
                Bloc(mb, 2, c + n * 0.09f + Vector3.up * sommet, new Vector3(l - 1f, 0.09f, 0.22f), q);
                int nv = Mathf.Max(1, Mathf.RoundToInt((l - 1.2f) / 1.6f));
                for (int i = 0; i <= nv; i++)
                {
                    float x = -(l - 1.2f) / 2f + (l - 1.2f) * i / nv;
                    Bloc(mb, 2, c + le * x + n * 0.07f + Vector3.up * (bas + sommet) / 2f, new Vector3(0.08f, sommet - bas, 0.16f), q);
                    if (i < nv && Al(h) < 0.16f)
                        Bloc(mb, 5, c + le * (x + (l - 1.2f) / nv / 2f) + n * 0.1f + Vector3.up * (bas + sommet) / 2f, new Vector3((l - 1.2f) / nv * 0.98f, (sommet - bas) * 0.96f, 0.04f), q);
                }
                // bardage en panneaux au-dessus du bandeau, joints creux
                int np = Mathf.Max(1, Mathf.RoundToInt(l / 2.5f));
                float hp = haut + 0.55f - sommet - 0.08f;
                for (int i = 0; i < np; i++)
                {
                    float x = -l / 2f + l * (i + 0.5f) / np;
                    if (Al(h) < 0.05f) continue;     // panneau tombé : le béton apparaît
                    Bloc(mb, 0, c + le * x + n * 0.08f + Vector3.up * (sommet + 0.1f + hp / 2f), new Vector3(l / np - 0.035f, hp, 0.12f), q);
                }
                // acrotère et couvertine
                Bloc(mb, 2, c + n * 0.03f + Vector3.up * (haut + 0.6f), new Vector3(l + 0.4f, 0.08f, 0.42f), q);
                Bloc(mb, 3, c - n * 0.12f + Vector3.up * (haut + 0.28f), new Vector3(l, 0.58f, 0.2f), q);
                // descentes d'eau pluviale
                foreach (float s in new[] { -1f, 1f })
                    Tube(mb, 2, c + le * s * (l / 2f - 0.35f) + n * 0.2f + Vector3.up * 0.2f, c + le * s * (l / 2f - 0.35f) + n * 0.2f + Vector3.up * haut, 0.055f, 0.055f, 8);
                if (entree && face < 2)
                {
                    // enseigne
                    float lw = 4.6f, lh = 1.74f; Vector3 e = c + le * (l * 0.24f) + n * 0.2f + Vector3.up * (sommet + 0.1f + hp / 2f);
                    Bloc(mb, 2, e - n * 0.03f, new Vector3(lw + 0.12f, lh + 0.12f, 0.08f), q);
                    mb.Quad(4, e + n * 0.02f - le * lw / 2f - Vector3.up * lh / 2f, e + n * 0.02f + le * lw / 2f - Vector3.up * lh / 2f, e + n * 0.02f + le * lw / 2f + Vector3.up * lh / 2f, e + n * 0.02f - le * lw / 2f + Vector3.up * lh / 2f, n,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                }
                if (facade)
                {
                    // entrée : sas vitré en saillie, auvent sur poteaux, deux marches
                    Vector3 a = c - le * (l * 0.2f);
                    Bloc(mb, 3, a + n * 1.1f + Vector3.up * 0.1f, new Vector3(5.6f, 0.5f, 2.6f), q, 3f);
                    Bloc(mb, 3, a + n * 2.7f - Vector3.up * 0.1f, new Vector3(5.6f, 0.5f, 0.7f), q, 3f);
                    Bloc(mb, 2, a + n * 0.35f + Vector3.up * 1.65f, new Vector3(3.4f, 2.7f, 0.5f), q);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Bloc(mb, 1, a + le * s * 0.8f + n * 0.61f + Vector3.up * 1.55f, new Vector3(1.45f, 2.3f, 0.05f), q);
                        Bloc(mb, 2, a + le * s * 0.18f + n * 0.68f + Vector3.up * 1.45f, new Vector3(0.04f, 0.9f, 0.05f), q);
                        Tube(mb, 2, a + le * s * 2.5f + n * 2.2f, a + le * s * 2.5f + n * 2.2f + Vector3.up * 3.3f, 0.07f, 0.07f, 12);
                    }
                    Bloc(mb, 0, a + n * 1.35f + Vector3.up * 3.4f, new Vector3(5.8f, 0.28f, 2.7f), q);
                }
                face++;
            }
            // toiture technique : gaines, extracteurs, garde-corps, mât
            Vector3 toit = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z);
            if (entree)
            {
                float gx = -b.extents.x + 3f;
                Bloc(mb, 2, toit + new Vector3(gx + 3f, 0.55f, -b.extents.z + 3.2f), new Vector3(7f, 0.6f, 0.8f), Quaternion.identity);
                Bloc(mb, 2, toit + new Vector3(gx + 6.2f, 0.55f, 0f), new Vector3(0.8f, 0.6f, 6.5f), Quaternion.identity);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 e = toit + new Vector3(gx + i * 2.3f, 0f, b.extents.z - 2.6f);
                    Tube(mb, 2, e, e + Vector3.up * 1.1f, 0.42f, 0.42f, 14);
                    Tube(mb, 2, e + Vector3.up * 1.1f, e + Vector3.up * 1.45f, 0.62f, 0.2f, 14, 2f, true);
                }
            }
            else
            {
                Vector3 m = toit + new Vector3(b.extents.x - 1.4f, 0f, b.extents.z - 1.4f);
                Tube(mb, 2, m, m + Vector3.up * 7f, 0.09f, 0.04f, 8);
                for (int i = 1; i < 5; i++) Barre(mb, 2, m + new Vector3(-0.5f + i * 0.08f, 2.4f + i * 0.95f, 0f), m + new Vector3(0.5f - i * 0.08f, 2.4f + i * 0.95f, 0f), 0.03f);
            }
            Forme("Façades Helix", mb, g, Vector3.zero, Quaternion.identity, MatLabo(), true);
            if (entree)
                for (int i = 0; i < 3; i++)
                    PropLibrary.Spawn(i == 1 ? "exterior_aircon_unit__b" : "exterior_aircon_unit__a", toit + new Vector3(-b.extents.x + 2.5f + i * 2.6f, 0f, 0.5f), 90f * i, 1.5f, g, true, byHeight: false, Hide);
        }

        void Annexe(Bounds b, System.Random h, Transform g)
        {
            var mb = new MeshBuilder(6);
            float y0 = b.min.y + 0.8f, haut = b.max.y - y0;
            Semelle(mb, b, y0 + 0.15f, 7f);
            int face = 0;
            foreach (var (c, le, n, l) in Faces(b, y0))
            {
                Quaternion q = Quaternion.LookRotation(n);
                int np = Mathf.Max(1, Mathf.RoundToInt(l / 2f));
                for (int i = 0; i < np; i++)
                    if (Al(h) > 0.06f)
                        Bloc(mb, 0, c + le * (-l / 2f + l * (i + 0.5f) / np) + n * 0.05f + Vector3.up * (haut - 0.45f), new Vector3(l / np - 0.03f, 1.3f, 0.1f), q);
                Bloc(mb, 2, c + n * 0.03f + Vector3.up * (haut + 0.22f), new Vector3(l + 0.3f, 0.08f, 0.36f), q);
                if (face == 0)
                {
                    // rideau métallique : lames horizontales, coffre, rails
                    for (int k = 0; k < 13; k++) Bloc(mb, 2, c + n * (0.07f + (k % 2) * 0.02f) + Vector3.up * (0.12f + k * 0.215f), new Vector3(3.4f, 0.2f, 0.06f), q);
                    foreach (float s in new[] { -1f, 1f }) Bloc(mb, 5, c + le * s * 1.78f + n * 0.12f + Vector3.up * 1.4f, new Vector3(0.12f, 2.85f, 0.2f), q);
                    Bloc(mb, 5, c + n * 0.18f + Vector3.up * 2.95f, new Vector3(3.7f, 0.34f, 0.34f), q);
                }
                else
                {
                    // grille de ventilation
                    for (int k = 0; k < 7; k++) Bloc(mb, 2, c + n * 0.07f + Vector3.up * (1.5f + k * 0.13f), new Vector3(1.7f, 0.05f, 0.12f), q * Quaternion.Euler(28f, 0f, 0f));
                    Bloc(mb, 1, c + n * 0.015f + Vector3.up * 1.9f, new Vector3(1.75f, 1f, 0.04f), q);
                }
                face++;
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 e = new Vector3(b.center.x - 2f + i * 1.5f, b.max.y, b.center.z + 1.5f);
                Tube(mb, 5, e, e + Vector3.up * 2.2f, 0.18f, 0.18f, 12);
                Tube(mb, 5, e + Vector3.up * 2.35f, e + Vector3.up * 2.6f, 0.34f, 0.05f, 12, 2f, true);
            }
            Forme("Façades annexe", mb, g, Vector3.zero, Quaternion.identity, MatLabo(), true);
        }

        void MurBarbele(Bounds b, Transform g)
        {
            var mb = new MeshBuilder(6);
            Semelle(mb, b, b.min.y + 0.9f, 6f);
            bool longX = b.size.x > b.size.z;
            Vector3 le = longX ? Vector3.right : Vector3.forward, n = longX ? Vector3.forward : Vector3.right;
            float l = longX ? b.size.x : b.size.z, ep = longX ? b.size.z : b.size.x;
            Vector3 haut = new Vector3(b.center.x, b.max.y, b.center.z);
            Quaternion q = Quaternion.LookRotation(n);
            Bloc(mb, 3, haut + Vector3.up * 0.05f, new Vector3(l + 0.1f, 0.14f, ep + 0.16f), q, 3f);
            for (int i = 0; i <= 3; i++)     // raidisseurs et potences
            {
                Vector3 c = haut + le * (-l / 2f + 0.15f + (l - 0.3f) * i / 3f);
                Bloc(mb, 3, c - Vector3.up * 1.6f, new Vector3(0.36f, 3.2f, ep + 0.24f), q, 3f);
                Barre(mb, 5, c + Vector3.up * 0.1f, c + Vector3.up * 0.55f, 0.05f);
                Barre(mb, 5, c + Vector3.up * 0.55f, c + Vector3.up * 0.95f + n * 0.4f, 0.05f);
            }
            for (int k = 0; k < 4; k++)
            {
                Vector3 o = haut + (k == 0 ? Vector3.up * 0.4f : Vector3.up * (0.52f + k * 0.13f) + n * (k * 0.13f));
                Barre(mb, 5, o - le * (l / 2f - 0.1f), o + le * (l / 2f - 0.1f), 0.012f);
                for (float x = -l / 2f + 0.3f; x < l / 2f; x += 0.34f)
                    Barre(mb, 5, o + le * x - (Vector3.up + n) * 0.035f, o + le * (x + 0.02f) + (Vector3.up + n) * 0.035f, 0.007f);
            }
            Forme("Enceinte barbelée", mb, g, Vector3.zero, Quaternion.identity, MatLabo());
        }
    }
}
