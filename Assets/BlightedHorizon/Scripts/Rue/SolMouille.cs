using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Chaussée mouillée : une nappe mince posée sur le goudron du terrain, avec la même texture au même endroit.
    /// Sèche, elle est identique au sol du jeu et n'est pas dessinée ; mouillée, le bitume fonce et les flaques montent
    /// (shader BlightedHorizon/RueMouillee, carte Rue/SolMouille/flaques_lin).
    /// </summary>
    public sealed class SolMouille : IElementRue
    {
        // ------------------------------------------------------------ réglages
        /// Hauteur au-dessus du terrain au bord et dans l'axe. Les plaques d'égout du jeu sont posées à 2 cm.
        const float HauteurBord = 0.010f, HauteurAxe = 0.019f;
        /// Axes des rues transversales, longueur de leur amorce, bord des angles sans trottoir.
        const float Croisement = 31f, FinAmorce = 15f, Angle = 5.5f;
        const float Pas = 0.6f;
        /// En dessous, la nappe disparaît.
        const float Sec = 0.004f;
        /// Emprise de la carte des flaques (x, z), en mètres.
        static readonly Vector4 TailleFlaques = new Vector4(160f, 32f, 0f, 0f);
        /// Repli sans le shader : lissé et assombrissement du bitume trempé.
        const float RepliLisse = 0.62f, RepliSombre = 0.55f;

        static readonly int IdEau = Shader.PropertyToID("_RueEau"), IdMur = Shader.PropertyToID("_RueMur"), IdRepere = Shader.PropertyToID("_RueRepere"),
            IdFlaques = Shader.PropertyToID("_RueFlaques"), IdTaille = Shader.PropertyToID("_RueFlaquesTaille"),
            IdCouleur = Shader.PropertyToID("_BaseColor"), IdLisseMin = Shader.PropertyToID("_SmoothnessRemapMin"), IdLisse = Shader.PropertyToID("_Smoothness");

        MeshRenderer rendu;
        Material matiere;
        bool repli;
        float eau = -1f, lisseSec;

        // goudron du terrain
        Texture goudron, relief, masque;
        Vector2 tuile = new Vector2(3.75f, 3.75f), decalage, origine;
        float forceRelief = 1f, lisseMax = 0.45f;

        readonly List<Vector3> points = new List<Vector3>(6000), normales = new List<Vector3>(6000);
        readonly List<Vector4> tangentes = new List<Vector4>(6000);
        readonly List<Vector2> uvs = new List<Vector2>(6000);
        readonly List<int> triangles = new List<int>(34000);

        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            LireGoudron(c);
            if (goudron == null) return;
            matiere = Matiere(c);
            if (matiere == null) return;

            GameObject o = c.Vide("Chaussée mouillée", Vector3.zero);
            o.AddComponent<MeshFilter>().sharedMesh = Nappe(c);
            rendu = o.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = matiere;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.enabled = false;
        }

        public void Animer(RueContexte c)
        {
            if (rendu == null || matiere == null) return;
            float m = Mathf.Clamp01(c.Mouille);
            bool visible = c.Force > 0f && m > Sec;
            if (rendu.enabled != visible) rendu.enabled = visible;
            if (!visible || Mathf.Abs(m - eau) < 0.001f) return;
            Mouiller(m);
        }

        public void Eteindre(RueContexte c)
        {
            if (rendu != null) rendu.enabled = false;
        }

        void Mouiller(float m)
        {
            eau = m;
            if (!repli) { matiere.SetFloat(IdEau, m); return; }
            float g = Mathf.Lerp(1f, RepliSombre, m), s = Mathf.Lerp(lisseSec, RepliLisse, m);
            matiere.SetColor(IdCouleur, new Color(g, g, g, 1f));
            if (masque != null) matiere.SetFloat(IdLisseMin, Mathf.Lerp(0f, RepliLisse, m)); else matiere.SetFloat(IdLisse, s);
        }

        // ------------------------------------------------------------ matière
        /// Reprend la couche de goudron du terrain : mêmes images, même échelle, même calage.
        void LireGoudron(RueContexte c)
        {
            Terrain t = c.monde.Terrain != null ? c.monde.Terrain : Terrain.activeTerrain;
            TerrainLayer couche = null;
            if (t != null && t.terrainData != null)
            {
                TerrainLayer[] l = t.terrainData.terrainLayers;
                if (l != null)
                {
                    foreach (TerrainLayer k in l) if (k != null && k.diffuseTexture != null && k.diffuseTexture.name.Contains("asphalt")) { couche = k; break; }
                    // terrain dessiné par calcul : la couche n'a pas de nom, mais garde son rang
                    if (couche == null && l.Length > 6) couche = l[6];
                }
                Vector3 p = t.transform.position; origine = new Vector2(p.x, p.z);
            }
            if (couche != null && couche.diffuseTexture != null)
            {
                goudron = couche.diffuseTexture; relief = couche.normalMapTexture; masque = couche.maskMapTexture;
                tuile = couche.tileSize; decalage = couche.tileOffset; forceRelief = couche.normalScale; lisseSec = couche.smoothness;
                if (masque != null) lisseMax = couche.maskMapRemapMax.w;
                if (tuile.x < 0.01f || tuile.y < 0.01f) tuile = new Vector2(3.75f, 3.75f);
                return;
            }
            goudron = Resources.Load<Texture2D>("Textures/T_asphalt"); relief = Resources.Load<Texture2D>("Textures/T_asphalt_nor"); masque = Resources.Load<Texture2D>("Textures/T_asphalt_mask"); lisseSec = 0.1f;
        }

        Material Matiere(RueContexte c)
        {
            Material modele = Resources.Load<Material>("Materiaux/RueMouillee"), m;
            Shader s = modele != null ? modele.shader : Shader.Find("BlightedHorizon/RueMouillee");
            if (s != null && (!s.isSupported || s.name != "BlightedHorizon/RueMouillee")) s = null;
            repli = s == null;
            if (!repli && modele != null) m = new Material(modele);
            else
            {
                m = Mats.Lit(Color.white, 0.1f);
                // le contour granuleux de la zone mouillée est une découpe
                if (!repli) Mats.Cutout(m, 0.4f, doubleSided: false);
            }
            m.name = "Chaussée mouillée";
            m.SetColor(IdCouleur, Color.white);
            Mats.Albedo(m, goudron);
            Mats.Normal(m, relief, forceRelief);
            if (masque != null) Mats.Mask(m, masque, lisseMax); else { m.DisableKeyword("_MASKMAP"); m.SetFloat(IdLisse, lisseSec); }
            if (repli) return m;

            int file = m.renderQueue;
            m.shader = s;
            m.renderQueue = file;
            Texture2D flaques = Resources.Load<Texture2D>("Rue/SolMouille/flaques_lin");
            if (flaques != null)
            {
                flaques.wrapMode = TextureWrapMode.Clamp; flaques.filterMode = FilterMode.Trilinear; flaques.anisoLevel = 8;
                m.SetTexture(IdFlaques, flaques);
            }
            float a = c.racine.eulerAngles.y * Mathf.Deg2Rad; Vector3 p = c.racine.position;
            m.SetVector(IdRepere, new Vector4(p.x, p.z, Mathf.Cos(a), Mathf.Sin(a)));
            m.SetVector(IdTaille, TailleFlaques);
            m.SetFloat(IdMur, 0f);
            m.SetFloat(IdEau, 0f);
            return m;
        }

        // ------------------------------------------------------------ maillage
        /// Bombement vers l'axe de la rue où l'on se trouve ; nul au bord, donc sans marche entre la rue et les amorces.
        static float Hauteur(float x, float z)
        {
            const float d = RueContexte.DemiChaussee;
            float a = Mathf.Abs(z) / d, b = Mathf.Min(Mathf.Abs(x - Croisement), Mathf.Abs(x + Croisement)) / d;
            float k = a < 1f ? 1f - a * a : b < 1f ? (1f - b * b) * Mathf.Clamp01((a - 1f) * 1.5f) : 0f;
            return Mathf.Lerp(HauteurBord, HauteurAxe, k);
        }

        Mesh Nappe(RueContexte c)
        {
            const float d = RueContexte.DemiChaussee;
            // directions fixes du monde vues depuis la racine : la texture du terrain est calée sur le monde
            Vector3 t = c.racine.InverseTransformDirection(Vector3.right);
            // sens de la seconde tangente : cross(haut, est) = sud, la texture monte vers le nord
            Vector4 tangente = new Vector4(t.x, t.y, t.z, -1f);

            Bande(c, tangente, -RueContexte.DemiLongueur, RueContexte.DemiLongueur, -d, d);
            foreach (float axe in new[] { -Croisement, Croisement })
                foreach (float s in new[] { -1f, 1f })
                {
                    float z0 = s > 0f ? d : -FinAmorce, z1 = s > 0f ? FinAmorce : -d;
                    Bande(c, tangente, axe - d, axe + d, z0, z1);
                    float a0 = s > 0f ? d : -Angle, a1 = s > 0f ? Angle : -d;
                    Bande(c, tangente, axe - Angle, axe - d, a0, a1);
                    Bande(c, tangente, axe + d, axe + Angle, a0, a1);
                }

            var m = new Mesh { name = "Chaussée mouillée" };
            m.SetVertices(points); m.SetNormals(normales); m.SetTangents(tangentes); m.SetUVs(0, uvs); m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            m.UploadMeshData(true);
            points.Clear(); normales.Clear(); tangentes.Clear(); uvs.Clear(); triangles.Clear();
            return m;
        }

        void Bande(RueContexte c, Vector4 tangente, float x0, float x1, float z0, float z1)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / Pas)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / Pas)), debut = points.Count;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)i / nx), z = Mathf.Lerp(z0, z1, (float)j / nz);
                    Vector3 p = new Vector3(x, c.Sol(x, z) + Hauteur(x, z), z), w = c.racine.TransformPoint(p);
                    points.Add(p);
                    // terrain à plat : la normale verticale garde le même éclairage que le sol sec
                    normales.Add(Vector3.up); tangentes.Add(tangente);
                    uvs.Add(new Vector2((w.x - origine.x + decalage.x) / tuile.x, (w.z - origine.y + decalage.y) / tuile.y));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = debut + j * (nx + 1) + i, b = a + nx + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
        }
    }
}
