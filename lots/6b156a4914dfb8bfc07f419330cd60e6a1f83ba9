using UnityEngine;

namespace BlightedHorizon
{
    // Pièces de bois : le fil suit toujours la longueur, et une planche étroite ne montre qu'une seule planche de la photo.
    public partial class WorldGenerator
    {
        // tôle ondulée galvanisée et tôle peinte en vert : même relief que la rouge
        Material mToleGrise, mToleVerte;

        void Toles()
        {
            Material T(string n)
            {
                Texture2D t = Res(n); if (t == null) return null;
                var m = new Material(mMetal) { name = n };
                if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", t); else m.mainTexture = t;
                return m;
            }
            mToleGrise = T("M_tole_grise"); mToleVerte = T("M_tole_verte");
        }

        bool EstTole(Material m) => m == mMetal || (m != null && (m == mToleGrise || m == mToleVerte));

        const float planchesPhoto = 7f;

        static void Planche(MeshBuilder mb, int sub, Vector3 c, Vector3 s, Quaternion r, float carreau = 2f)
        {
            Vector3 x = r * Vector3.right * s.x / 2f, y = r * Vector3.up * s.y / 2f, z = r * Vector3.forward * s.z / 2f;
            int h = Mathf.Abs(Mathf.RoundToInt(c.x * 37f) * 73 + Mathf.RoundToInt(c.y * 41f) * 151 + Mathf.RoundToInt(c.z * 43f) * 199);
            float k = h % 7, dec = h % 13 / 13f;
            void F(Vector3 n, Vector3 a, Vector3 b)
            {
                float la = a.magnitude * 2f, lb = b.magnitude * 2f;
                if (la > lb) { (a, b) = (b, a); (la, lb) = (lb, la); }
                float u0 = la < 0.34f ? (k + 0.1f) / planchesPhoto : 0f, u1 = la < 0.34f ? (k + Mathf.Min(0.9f, 0.1f + la * 3.6f)) / planchesPhoto : la / carreau, v = lb / carreau;
                mb.Quad(sub, c + n - a - b, c + n + a - b, c + n + a + b, c + n - a + b, n.normalized, new Vector2(u0, dec), new Vector2(u1, dec), new Vector2(u1, dec + v), new Vector2(u0, dec + v));
            }
            F(z, x, y); F(-z, x, y); F(x, z, y); F(-x, z, y); F(y, x, z); F(-y, x, z);
        }

        static void BP(MeshBuilder mb, int sub, float x, float y, float z, float l, float h, float p, float carreau = 2f) =>
            Planche(mb, sub, new Vector3(x, y, z), new Vector3(l, h, p), Quaternion.identity, carreau);

        static void Poutre(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float w)
        {
            Vector3 d = b - a; if (d.sqrMagnitude < 1e-8f) return;
            Planche(mb, sub, (a + b) / 2f, new Vector3(w, w, d.magnitude), Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up));
        }
    }
}
