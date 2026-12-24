using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Trouve un passage autour des murs pour les infectés : recherche A* sur une grille locale, cases testées à la demande.
    /// Un seul calcul par image pour toute l'île.
    /// </summary>
    public static class Chemin
    {
        const float Pas = 0.4f;
        const int R = 34, L = R * 2 + 1, Max = 1500;    // environ 13,6 m autour de l'infecté

        static readonly float[] cout = new float[L * L];
        static readonly int[] venu = new int[L * L];
        static readonly byte[] etat = new byte[L * L];  // 0 inconnu, 1 libre, 2 mur, 3 à défoncer, +8 fermé
        static readonly List<(float f, int c)> tas = new List<(float, int)>(2048);
        static readonly Collider[] touches = new Collider[12];
        static int image = -1;

        /// Vrai si le calcul a eu lieu. « points » reçoit le trajet, vide quand rien ne rapproche du but.
        public static bool Chercher(WorldGenerator w, Vector3 de, Vector3 vers, float rayon, List<Vector3> points)
        {
            if (image == Time.frameCount) return false;
            image = Time.frameCount;
            points.Clear();
            System.Array.Clear(etat, 0, etat.Length);
            tas.Clear();
            Vector3 d = vers - de; d.y = 0f;
            float portee = (R - 1) * Pas;
            if (d.magnitude > portee) d = d.normalized * portee;
            int bx = R + Mathf.RoundToInt(d.x / Pas), bz = R + Mathf.RoundToInt(d.z / Pas), but = bz * L + bx, dep = R * L + R;
            float haut = Mathf.Max(0f, de.y - w.HeightAt(de.x, de.z));
            etat[dep] = 1; cout[dep] = 0f; venu[dep] = -1;
            Empiler(H(R, R, bx, bz), dep);
            int mieux = dep, vus = 0;
            float hm = H(R, R, bx, bz);
            while (tas.Count > 0 && vus < Max)
            {
                int c = Depiler();
                if ((etat[c] & 8) != 0) continue;
                etat[c] |= 8; vus++;
                int x = c % L, z = c / L;
                float h = H(x, z, bx, bz);
                if (h < hm) { hm = h; mieux = c; }
                if (c == but) break;
                for (int i = 0; i < 8; i++)
                {
                    int ax = i < 4 ? (i == 0 ? 1 : i == 1 ? -1 : 0) : (i & 1) * 2 - 1, az = i < 4 ? (i == 2 ? 1 : i == 3 ? -1 : 0) : (i > 5 ? 1 : -1);
                    int nx = x + ax, nz = z + az;
                    if (nx < 0 || nz < 0 || nx >= L || nz >= L) continue;
                    int n = nz * L + nx;
                    if ((etat[n] & 8) != 0) continue;
                    bool neuf = etat[n] == 0;
                    if (neuf) etat[n] = n == but ? (byte)1 : Case(w, de, nx, nz, haut, rayon);
                    if (etat[n] == 2) continue;
                    if (ax != 0 && az != 0 && (Mur(w, de, x + ax, z, haut, rayon) || Mur(w, de, x, z + az, haut, rayon))) continue;
                    float k = cout[c] + (ax != 0 && az != 0 ? 1.414f : 1f) + (etat[n] == 3 ? 12f : 0f);
                    if (!neuf && k >= cout[n]) continue;
                    cout[n] = k; venu[n] = c;
                    Empiler(k + H(nx, nz, bx, bz), n);
                }
            }
            for (int c = mieux; c != dep && c >= 0; c = venu[c]) points.Add(new Vector3(de.x + (c % L - R) * Pas, de.y, de.z + (c / L - R) * Pas));
            points.Reverse();
            return true;
        }

        static float H(int x, int z, int bx, int bz)
        {
            int a = Mathf.Abs(x - bx), b = Mathf.Abs(z - bz);
            return Mathf.Max(a, b) + 0.414f * Mathf.Min(a, b);
        }

        static bool Mur(WorldGenerator w, Vector3 de, int x, int z, float haut, float rayon)
        {
            int n = z * L + x;
            if (etat[n] == 0)
            {
                byte e = Case(w, de, x, z, haut, rayon);
                if (e != 2) return false;   // laissée inconnue : elle n'a pas encore de coût
                etat[n] = 2;
            }
            return (etat[n] & 7) == 2;
        }

        static byte Case(WorldGenerator w, Vector3 de, int x, int z, float haut, float rayon)
        {
            Vector3 p = new Vector3(de.x + (x - R) * Pas, 0f, de.z + (z - R) * Pas);
            float t = w.HeightAt(p.x, p.z);
            if (t < -0.8f) return 2;
            // au sol on suit le terrain ; à l'étage ou sur une dalle haute on garde sa hauteur
            p.y = haut > 1.2f ? de.y : t;
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (0.62f + rayon), p + Vector3.up * 1.5f, rayon, touches, ~0, QueryTriggerInteraction.Ignore);
            byte r = 1;
            for (int i = 0; i < n; i++)
            {
                Collider c = touches[i];
                if (c is CharacterController || c.GetComponentInParent<Infected>() != null || c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<Barricade>() != null || c.GetComponentInParent<BuildingBlock>() != null || c.GetComponentInParent<Deployable>() != null) { r = 3; continue; }
                return 2;
            }
            return r;
        }

        static void Empiler(float f, int c)
        {
            tas.Add((f, c));
            int i = tas.Count - 1;
            while (i > 0) { int p = (i - 1) / 2; if (tas[p].f <= tas[i].f) break; (tas[p], tas[i]) = (tas[i], tas[p]); i = p; }
        }

        static int Depiler()
        {
            int c = tas[0].c, n = tas.Count - 1;
            tas[0] = tas[n]; tas.RemoveAt(n);
            for (int i = 0; ;)
            {
                int a = i * 2 + 1; if (a >= n) break;
                if (a + 1 < n && tas[a + 1].f < tas[a].f) a++;
                if (tas[i].f <= tas[a].f) break;
                (tas[a], tas[i]) = (tas[i], tas[a]); i = a;
            }
            return c;
        }
    }
}
