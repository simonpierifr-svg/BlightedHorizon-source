using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Vapeur de deux plaques d'égout et fumée des feux de la rue (barils et carcasse de MobilierRue).
    /// Bouffées simulées ici, sans ParticleSystem : nombre fixe, aucun tirage dans l'aléatoire du jeu, aucune allocation par image.
    /// </summary>
    public sealed class VapeurRue : IElementRue
    {
        // ---- réglages ----
        const float VapeurOpacite = 0.20f, BarilOpacite = 0.26f, CarcasseOpacite = 0.34f;
        const int VapeurNombre = 18, BarilNombre = 26, CarcasseNombre = 64;      // 2 x 18 + 3 x 26 + 64 = 178
        /// Lumière diffusée par la bouffée : part renvoyée, multipliée pour la diffusion multiple.
        const float VapeurClarte = 0.9f, FumeeClarte = 0.34f, Diffusion = 4.5f / (4f * Mathf.PI);
        /// Intensité (candelas) prêtée au feu si aucune lumière de MobilierRue n'est trouvée à moins de 2 m.
        const float FeuBaril = 140f, FeuCarcasse = 900f;
        const float EclatMax = 0.55f;
        const float RelectureLumieres = 15f, RythmeTeinte = 0.2f;
        static readonly Color CouleurFeu = new Color(1f, 0.50f, 0.17f);
        static readonly Color AmbianceNuit = new Color(0.010f, 0.012f, 0.016f), AmbianceJour = new Color(0.30f, 0.32f, 0.34f);
        /// Feux de MobilierRue, coordonnées du plan (x, z).
        /// Places des plaques si la rue n'en a pas.
        static readonly Vector2[] PlaquesSecours = { new Vector2(-9f, 0.4f), new Vector2(23f, -0.6f) };

        const int Etages = 3;
        static readonly float[] Paliers = { 0.4f, 2.6f, 7f };   // hauteurs (m au-dessus de la bouche) où la lumière est relevée

        sealed class Bouche
        {
            public Vector3 pos;
            public bool fumee;
            public float feu;                                   // candelas du feu, 0 = vapeur
            public float rayon, tailleA, tailleB, vieA, vieB, monteeA, monteeB, opacite, fondu, phase;
            public SolideRue objet;                             // baril ou épave qui fume, null = plaque d'égout
            public readonly Vector3[] teinte = new Vector3[Etages], sens = new Vector3[Etages];
        }

        struct Bouffee
        {
            public Vector3 p, v;
            public float age, vie, rot, tour, taille, image, vitesse, miroir, alpha, phase;
            public int bouche;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Sommet { public Vector3 centre; public Vector4 forme, lumiere, sens, divers; }

        /// Un appel de dessin : ouest, centre-est, bout est.
        sealed class Groupe
        {
            public Mesh mesh; public MeshRenderer rendu; public Bouffee[] b; public int[] ordre; public float[] loin; public Sommet[] s; public Bounds zone;
        }

        static readonly VertexAttributeDescriptor[] Format =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4)
        };
        const MeshUpdateFlags SansControle = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        static readonly int IdForce = Shader.PropertyToID("_Force"), IdAmbiance = Shader.PropertyToID("_Ambiance");

        readonly List<Bouche> bouches = new List<Bouche>();
        readonly List<Light> lumieres = new List<Light>(64);
        readonly Groupe[] groupes = new Groupe[3];
        System.Random alea;
        Material matiere;
        GameObject objet;
        float prochaineLecture, prochaineTeinte;
        int tourTeinte;
        bool eveille;

        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            Shader sh = Resources.Load<Shader>("Shaders/RueVapeur");
            if (sh == null) sh = Shader.Find("BlightedHorizon/RueVapeur");
            Texture2D planche = Resources.Load<Texture2D>("Rue/VapeurRue/volutes_lin");
            if (sh == null || !sh.isSupported || planche == null) return;    // rien plutôt que des carrés
            alea = new System.Random(4114);
            matiere = new Material(sh) { name = "Vapeur de la rue" };
            matiere.SetTexture("_Planche", planche);
            matiere.SetFloat("_Eclat", EclatMax);
            objet = c.Vide("Vapeur et fumée", Vector3.zero);

            Plaques(c);
            // les feux tels que MobilierRue les a posés, à la hauteur de leur lumière
            foreach (MobilierRue.Feu f in MobilierRue.Feux)
                if (!f.epave) bouches.Add(new Bouche { pos = f.place, objet = f.objet, fumee = true, feu = FeuBaril, rayon = 0.16f, tailleA = 0.6f, tailleB = 3.4f, vieA = 5f, vieB = 7.5f, monteeA = 1.5f, monteeB = 0.65f, opacite = BarilOpacite, fondu = 0.35f, phase = f.place.x });
                else bouches.Add(new Bouche { pos = f.place + Vector3.up * 0.1f, objet = f.objet, fumee = true, feu = FeuCarcasse, rayon = 0.75f, tailleA = 1.7f, tailleB = 7.5f, vieA = 9f, vieB = 13f, monteeA = 2.1f, monteeB = 1f, opacite = CarcasseOpacite, fondu = 0.8f, phase = 9f });

            for (int g = 0; g < groupes.Length; g++) groupes[g] = Assembler(g);
            objet.SetActive(false);
        }

        static int GroupeDe(Bouche b) => b.fumee && b.feu >= FeuCarcasse ? 2 : (b.pos.x < 0f ? 0 : 1);
        static int NombreDe(Bouche b) => !b.fumee ? VapeurNombre : (b.feu >= FeuCarcasse ? CarcasseNombre : BarilNombre);

        /// Plaques posées par le générateur (un point de route sur 27) ; à défaut, on en pose une.
        void Plaques(RueContexte c)
        {
            var lieux = new List<Vector2>(); Transform plaques = c.Vide("Plaques d'égout", Vector3.zero).transform;
            if (PropLibrary.Has("water_manhole_cover"))
            {
                foreach (List<Vector3> route in c.monde.Roads)
                    for (int i = 2; i < route.Count - 2; i += 27)
                    {
                        Vector3 p = c.racine.InverseTransformPoint(route[i]);
                        if (Mathf.Abs(p.z) < 2.6f && Mathf.Abs(p.x) < 58f) Ajouter(lieux, new Vector2(p.x, p.z));
                    }
                foreach (Vector2 s in PlaquesSecours)
                {
                    if (lieux.Count >= 2 || !Ajouter(lieux, s)) continue;
                    Vector3 m = c.racine.TransformPoint(new Vector3(s.x, c.Sol(s.x, s.y) + 0.025f, s.y));
                    PropLibrary.Spawn("water_manhole_cover", m, 40f + s.x * 7f, 0.75f, plaques, collider: false);
                }
            }
            if (plaques.childCount > 0) SolideRue.Creer(plaques);
            foreach (Vector2 p in lieux)
                bouches.Add(new Bouche { pos = new Vector3(p.x, c.Sol(p.x, p.y) + 0.12f, p.y), rayon = 0.26f, tailleA = 0.55f, tailleB = 2.7f, vieA = 3f, vieB = 5f, monteeA = 0.95f, monteeB = 0.4f, opacite = VapeurOpacite, fondu = 0.3f, phase = p.x * 1.7f });
        }

        static bool Ajouter(List<Vector2> lieux, Vector2 p)
        {
            if (lieux.Count >= 2) return false;
            foreach (Vector2 q in lieux) if ((q - p).sqrMagnitude < 18f * 18f) return false;
            lieux.Add(p);
            return true;
        }

        Groupe Assembler(int g)
        {
            int n = 0;
            foreach (Bouche b in bouches) if (GroupeDe(b) == g) n += NombreDe(b);
            if (n == 0) return null;
            var r = new Groupe { b = new Bouffee[n], ordre = new int[n], loin = new float[n], s = new Sommet[n * 4] };
            int k = 0;
            bool vide = true;
            for (int e = 0; e < bouches.Count; e++)
            {
                Bouche b = bouches[e];
                if (GroupeDe(b) != g) continue;
                float haut = b.vieB * b.monteeA, large = haut * 0.9f + b.tailleB;
                var zone = new Bounds(b.pos + Vector3.up * haut * 0.5f + RueContexte.Vent * b.vieB * 0.4f, new Vector3(large * 2f, haut + b.tailleB * 2f, large * 2f));
                if (vide) { r.zone = zone; vide = false; } else r.zone.Encapsulate(zone);
                for (int i = 0, m = NombreDe(b); i < m; i++, k++) { r.b[k].bouche = e; r.ordre[k] = k; }
            }
            var index = new ushort[n * 6];
            for (int i = 0; i < n; i++)
            {
                int q = i * 6, v = i * 4;
                index[q] = (ushort)v; index[q + 1] = (ushort)(v + 1); index[q + 2] = (ushort)(v + 2);
                index[q + 3] = (ushort)v; index[q + 4] = (ushort)(v + 2); index[q + 5] = (ushort)(v + 3);
            }
            r.mesh = new Mesh { name = "Volutes " + g };
            r.mesh.MarkDynamic();
            r.mesh.SetVertexBufferParams(n * 4, Format);
            r.mesh.SetVertexBufferData(r.s, 0, 0, n * 4, 0, SansControle);
            r.mesh.SetIndexBufferParams(n * 6, IndexFormat.UInt16);
            r.mesh.SetIndexBufferData(index, 0, 0, n * 6, SansControle);
            r.mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), SansControle);
            r.mesh.bounds = r.zone;
            var o = new GameObject("Volutes " + g);
            o.transform.SetParent(objet.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = r.mesh;
            r.rendu = o.AddComponent<MeshRenderer>();
            r.rendu.sharedMaterial = matiere;
            r.rendu.shadowCastingMode = ShadowCastingMode.Off;
            r.rendu.receiveShadows = false;
            r.rendu.lightProbeUsage = LightProbeUsage.Off;
            r.rendu.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.rendu.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        float Tirage(float a, float b) => a + (b - a) * (float)alea.NextDouble();

        void Naitre(ref Bouffee f)
        {
            Bouche b = bouches[f.bouche];
            float a = Tirage(0f, 6.2832f), r = b.rayon * Mathf.Sqrt(Tirage(0f, 1f));
            f.p = b.pos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            f.v = new Vector3(Mathf.Cos(a) * 0.12f, b.monteeA * Tirage(0.8f, 1.15f), Mathf.Sin(a) * 0.12f);
            f.vie = Tirage(b.vieA, b.vieB);
            f.age = 0f;
            f.rot = Tirage(0f, 6.2832f);
            f.tour = Tirage(-0.22f, 0.22f);
            f.taille = Tirage(0.8f, 1.2f);
            f.image = Tirage(9f, 20f);
            f.vitesse = Tirage(34f, 43f);
            f.miroir = alea.Next(2) == 0 ? -1f : 1f;
            f.phase = Tirage(0f, 6.2832f);
            f.alpha = Tirage(0.7f, 1.1f);
        }

        void Avancer(ref Bouffee f, float dt, float temps)
        {
            Bouche b = bouches[f.bouche];
            f.age += dt;
            if (f.age >= f.vie)
            {
                float reste = f.age - f.vie;
                Naitre(ref f);
                f.age = Mathf.Min(reste, 0.1f);
                // la bouche respire : souffle plus ou moins fort par vagues lentes
                f.alpha *= 0.72f + 0.28f * Mathf.Sin(temps * 0.55f + b.phase) * Mathf.Cos(temps * 0.23f + b.phase * 2f);
            }
            float h = Mathf.Max(0f, f.p.y - b.pos.y);
            float vent = h / (h + (b.fumee ? 2.2f : 1.4f));      // presque nul au ras du sol
            float t = f.age / f.vie, tourne = 0.12f + 0.22f * t, ecart = (b.fumee ? 0.42f : 0.26f) * vent;
            Vector3 but = RueContexte.Vent * vent;
            but.x += tourne * Mathf.Sin(temps * 1.1f + f.phase + h * 1.3f) + ecart * Mathf.Cos(f.phase * 5f);
            but.z += tourne * Mathf.Cos(temps * 0.9f + f.phase * 1.7f + h * 1.1f) + ecart * Mathf.Sin(f.phase * 5f);
            but.y = Mathf.Lerp(b.monteeA, b.monteeB, Mathf.Sqrt(t));
            f.v += (but - f.v) * Mathf.Min(1f, dt * 1.6f);
            f.p += f.v * dt;
            f.rot += f.tour * dt * (1f - 0.5f * t);
        }

        public void Animer(RueContexte c)
        {
            if (objet == null || c == null) return;
            float presence = c.Force * Mathf.Clamp01(Mathf.Max(c.Nuit, c.Pluie * 1.6f));
            if (presence <= 0.002f) { if (eveille) Eteindre(c); return; }
            if (!eveille) Eveiller(c);

            float temps = Time.time;
            if (temps >= prochaineLecture) { prochaineLecture = temps + RelectureLumieres; LireLumieres(c); }
            if (temps >= prochaineTeinte && bouches.Count > 0)
            {
                prochaineTeinte = temps + RythmeTeinte;
                tourTeinte = (tourTeinte + 1) % bouches.Count;
                Teinter(bouches[tourTeinte], 0.6f);
            }
            matiere.SetFloat(IdForce, presence);
            matiere.SetColor(IdAmbiance, Color.Lerp(AmbianceJour, AmbianceNuit, c.Nuit));

            float dt = Mathf.Clamp(c.Dt, 0f, 0.06f);
            foreach (Groupe g in groupes)
            {
                if (g == null) continue;
                for (int i = 0; i < g.b.Length; i++) Avancer(ref g.b[i], dt, temps);
                if (g.rendu.isVisible || Time.frameCount % 8 == 0) Remplir(g, c.Camera, temps);
            }
        }

        void Eveiller(RueContexte c)
        {
            eveille = true;
            objet.SetActive(true);
            LireLumieres(c);
            prochaineLecture = Time.time + 2f;                  // les autres éléments s'allument juste après nous
            foreach (Bouche b in bouches) Teinter(b, 1f);
            // panaches déjà formés : âges répartis puis quelques secondes jouées d'avance
            foreach (Groupe g in groupes)
            {
                if (g == null) continue;
                for (int i = 0; i < g.b.Length; i++)
                {
                    Naitre(ref g.b[i]);
                    float age = Tirage(0f, g.b[i].vie * 0.99f);
                    for (float t = 0f; t < age; t += 0.12f) Avancer(ref g.b[i], Mathf.Min(0.12f, age - t), Time.time - age + t);
                }
                Remplir(g, c.Camera, Time.time);
            }
        }

        void LireLumieres(RueContexte c)
        {
            c.racine.GetComponentsInChildren(true, lumieres);
        }

        /// Relève la lumière reçue à trois hauteurs du panache. Light.intensity est en candelas pour les points et projecteurs (HDRP 17).
        void Teinter(Bouche b, float part)
        {
            Transform racine = objet.transform;
            Matrix4x4 versPlan = racine.worldToLocalMatrix;
            for (int e = 0; e < Etages; e++)
            {
                Vector3 p = b.pos + Vector3.up * Paliers[e] + RueContexte.Vent * (Paliers[e] * 0.35f);
                Vector3 somme = Vector3.zero, sens = Vector3.zero;
                float total = 0f, feuTrouve = 0f;
                for (int i = 0; i < lumieres.Count; i++)
                {
                    Light l = lumieres[i];
                    if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f || (l.type != LightType.Point && l.type != LightType.Spot)) continue;
                    Vector3 lp = versPlan.MultiplyPoint3x4(l.transform.position), d = lp - p;
                    float d2 = d.sqrMagnitude, portee = l.range;
                    if (d2 > portee * portee) continue;
                    if (b.feu > 0f && (lp - b.pos).sqrMagnitude < 4f) feuTrouve += l.intensity;
                    float fin = d2 / (portee * portee);
                    fin = 1f - fin * fin;
                    float ecl = l.intensity * fin * fin / Mathf.Max(d2, 0.6f);
                    float dist = Mathf.Sqrt(Mathf.Max(d2, 1e-4f));
                    if (l.type == LightType.Spot)
                    {
                        float cos = Vector3.Dot(versPlan.MultiplyVector(l.transform.forward), -d / dist);
                        ecl *= Mathf.Clamp01((cos - Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad)) / 0.12f);
                    }
                    Recevoir(ref somme, ref sens, ref total, l.color.linear, ecl, d / dist);
                }
                if (b.feu > feuTrouve && (b.objet == null || b.objet.Presence > 0.5f))
                {
                    Vector3 d = b.pos + Vector3.down * 0.3f - p;
                    Recevoir(ref somme, ref sens, ref total, CouleurFeu.linear, (b.feu - feuTrouve) / Mathf.Max(d.sqrMagnitude, 0.6f), d.normalized);
                }
                somme *= (b.fumee ? FumeeClarte : VapeurClarte) * Diffusion;
                if (total > 1e-5f) sens /= total;
                b.teinte[e] = Vector3.Lerp(b.teinte[e], somme, part);
                b.sens[e] = Vector3.Lerp(b.sens[e], sens, part);
            }
        }

        static void Recevoir(ref Vector3 somme, ref Vector3 sens, ref float total, Color k, float ecl, Vector3 vers)
        {
            var e = new Vector3(k.r, k.g, k.b) * ecl;
            float y = 0.2126f * e.x + 0.7152f * e.y + 0.0722f * e.z;
            somme += e; sens += vers * y; total += y;
        }

        void Remplir(Groupe g, Vector3 camera, float temps)
        {
            int n = g.b.Length;
            for (int i = 0; i < n; i++) g.loin[i] = (g.b[i].p - camera).sqrMagnitude;
            // tri du plus loin au plus près : presque déjà trié d'une image à l'autre
            for (int i = 1; i < n; i++)
            {
                int o = g.ordre[i];
                float d = g.loin[o];
                int j = i - 1;
                while (j >= 0 && g.loin[g.ordre[j]] < d) { g.ordre[j + 1] = g.ordre[j]; j--; }
                g.ordre[j + 1] = o;
            }
            for (int i = 0; i < n; i++)
            {
                ref Bouffee f = ref g.b[g.ordre[i]];
                Bouche b = bouches[f.bouche];
                float t = f.age / f.vie, h = f.p.y - b.pos.y;
                float taille = Mathf.Lerp(b.tailleA, b.tailleB, Mathf.Pow(t, 0.75f)) * f.taille;
                float alpha = b.opacite * f.alpha * Mathf.Clamp01(t / 0.10f) * Mathf.Clamp01((1f - t) / 0.55f) * (1.25f - 0.45f * t) * (b.objet != null ? b.objet.Presence : 1f);

                int e = h < Paliers[1] ? 0 : 1;
                float q = Mathf.Clamp01((h - Paliers[e]) / (Paliers[e + 1] - Paliers[e]));
                Vector3 lum = Vector3.Lerp(b.teinte[e], b.teinte[e + 1], q), sens = Vector3.Lerp(b.sens[e], b.sens[e + 1], q);
                if (b.feu > 0f)
                {
                    // le pied de la fumée vacille avec le feu
                    float vac = 1f + 0.22f * Mathf.Sin(temps * 9.1f + b.phase) * Mathf.Sin(temps * 5.3f + b.phase * 3f) + 0.10f * Mathf.Sin(temps * 17f + b.phase);
                    lum *= Mathf.Lerp(vac, 1f, Mathf.Clamp01(h / 5f));
                }
                Sommet s;
                s.centre = f.p;
                s.forme = new Vector4(-1f, -1f, f.rot, taille);
                s.lumiere = new Vector4(lum.x, lum.y, lum.z, alpha);
                s.sens = new Vector4(sens.x, sens.y, sens.z, Mathf.Min(f.image + f.vitesse * t, 62.99f));
                s.divers = new Vector4(0.04f + 0.30f * t * t, f.miroir, b.fondu, b.fumee ? 0.45f : 1f);
                int v = i * 4;
                g.s[v] = s;
                s.forme.y = 1f; g.s[v + 1] = s;
                s.forme.x = 1f; g.s[v + 2] = s;
                s.forme.y = -1f; g.s[v + 3] = s;
            }
            g.mesh.SetVertexBufferData(g.s, 0, 0, n * 4, 0, SansControle);
        }

        public void Eteindre(RueContexte c)
        {
            eveille = false;
            if (objet != null) objet.SetActive(false);
            lumieres.Clear();
        }
    }
}
