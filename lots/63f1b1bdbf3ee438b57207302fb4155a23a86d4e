using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Le joueur sous la pluie de la rue : quelques gouttes sur l'image quand il lève les yeux ou court, et l'arme et les mains
    /// qui se mouillent peu à peu. Rien ne se mouille sous abri ; tout sèche et revient à l'état d'origine.
    /// </summary>
    public sealed class GouttesObjectif : IElementRue
    {
        // --- réglages
        /// Gouttes sur l'image : à relier au menu graphique. Faux : la passe est coupée, coût nul.
        public static bool Actif = true;
        /// Force des gouttes sur l'image, 0 à 1 (nombre, taille, opacité).
        public static float Intensite = 0.35f;
        /// Arme et mains mouillées.
        public static bool MainsMouillees = true;

        const int Max = GouttesObjectifPasse.Max;
        /// Rayon du centre toujours net (1 = bord de l'écran), puis rayon où les gouttes sont entières.
        const float CentreNet = 0.42f, CentreFin = 0.72f;
        /// Hauteur du regard (sinus) où les gouttes commencent, puis où elles sont au plus fort.
        const float RegardMin = 0.12f, RegardMax = 0.6f;
        /// Vitesse de la caméra (m/s) : on marche à 3,4 et on court à 6,2. Au-delà de VitesseSaut, c'est une téléportation.
        const float CourseMin = 4.2f, CourseMax = 6f, VitesseSaut = 40f;
        const float PartCourse = 0.55f;
        /// Au-delà de cette distance de la rue (m), plus de pluie de la rue sur le joueur.
        const float Portee = 6f;
        /// Durées (s) pour se tremper, puis pour sécher.
        const float DureeTrempe = 14f, DureeSeche = 40f, DureeSecheLoin = 6f;
        /// Lissé d'une surface mouillée, pour un départ mat (0) puis lisse (1).
        const float ObjetMat = 0.5f, ObjetLisse = 0.93f, MainMat = 0.34f, MainLisse = 0.8f;
        /// Couleur gardée une fois trempé : métal, matière poreuse, peau.
        const float TeinteMetal = 0.9f, TeintePoreux = 0.7f, TeintePeau = 0.92f;

        struct Goutte
        {
            public Vector2 p, v;
            public float rayon, age, vie, attente, alea, trace;
            public bool glisse;
        }

        /// Une matière d'un objet tenu ou des bras, avec ses valeurs d'origine.
        struct Partie
        {
            public Renderer rendu;
            public int indice;
            public bool main, masque;
            public Color couleur;
            public float teinte, lisseMin, lisseMax;
        }

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor"), IdLisse = Shader.PropertyToID("_Smoothness"),
            IdLisseMin = Shader.PropertyToID("_SmoothnessRemapMin"), IdLisseMax = Shader.PropertyToID("_SmoothnessRemapMax"),
            IdMetal = Shader.PropertyToID("_Metallic"), IdMetalMax = Shader.PropertyToID("_MetallicRemapMax"), IdType = Shader.PropertyToID("_MaterialID");

        // gouttes sur l'image
        readonly Goutte[] gouttes = new Goutte[Max];
        readonly System.Random hasard = new System.Random(1717);
        int nb;
        float visible, aNaitre, vitesse;
        Vector3 camAvant;
        bool camConnue;
        Camera cam;
        GameObject volumeObjet;
        CustomPassVolume volume;
        GouttesObjectifPasse passe;
        Material matiere;

        // arme et mains
        readonly List<Partie> parties = new List<Partie>(24);
        readonly List<Renderer> rendus = new List<Renderer>(24);
        readonly List<Material> matieres = new List<Material>(8);
        MaterialPropertyBlock bloc;
        ViewModel vue;
        Transform bras, main, objet;
        int empreinte = -1;
        float prochaineRecherche, eauMain, eauObjet, poseMain, poseObjet;

        public void Construire(RueContexte c)
        {
            bloc = new MaterialPropertyBlock();
            Shader shader = Resources.Load<Shader>("Shaders/RueGouttes");
            if (shader == null || !shader.isSupported) return;   // pas d'effet d'image, l'arme se mouille quand même
            matiere = new Material(shader) { name = "Gouttes sur l'image", hideFlags = HideFlags.DontSave };
            passe = new GouttesObjectifPasse
            {
                name = "Gouttes sur l'image",
                material = matiere,
                enabled = false,
                targetColorBuffer = CustomPass.TargetBuffer.Camera,
                targetDepthBuffer = CustomPass.TargetBuffer.None
            };
            volumeObjet = c.Vide("Gouttes sur l'image", Vector3.zero);
            volumeObjet.SetActive(false);
            volume = volumeObjet.AddComponent<CustomPassVolume>();
            volume.isGlobal = true;
            // après le post-traitement : ni traînées de l'anticrénelage temporel, ni flou de mouvement sur les gouttes
            volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
            volume.customPasses.Add(passe);
        }

        public void Animer(RueContexte c)
        {
            float dt = Mathf.Min(c.Dt, 0.1f);
            if (dt <= 0f) return;
            // pluie qui tombe vraiment sur le joueur
            float pluie = c.Abri ? 0f : Mathf.Clamp01(c.Pluie) * Mathf.Clamp01(c.Force) * Mathf.Clamp01(1f - c.Distance / Portee);
            AnimerImage(c, pluie, dt);
            AnimerMains(c, pluie, dt);
        }

        public void Eteindre(RueContexte c)
        {
            CouperImage();
            if (volumeObjet != null) volumeObjet.SetActive(false);   // libère aussi les deux petites copies de l'image
            camConnue = false;
            eauMain = eauObjet = 0f;
            Rendre();
            vue = null;
            objet = null;
            empreinte = -1;
            prochaineRecherche = 0f;
        }

        // ---------------------------------------------------------------- gouttes sur l'image

        void CouperImage()
        {
            nb = 0;
            visible = 0f;
            aNaitre = 0f;
            if (passe != null) passe.enabled = false;
        }

        void AnimerImage(RueContexte c, float pluie, float dt)
        {
            if (passe == null || volume == null) return;
            float force = Mathf.Clamp01(Intensite);
            if (!Actif || force <= 0f || c.Qualite <= 0) { CouperImage(); camConnue = false; return; }
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) { CouperImage(); return; }

            Transform t = cam.transform;
            Vector3 ici = t.position;
            float v = camConnue ? (ici - camAvant).magnitude / dt : 0f;
            camAvant = ici;
            camConnue = true;
            if (v > VitesseSaut) { v = 0f; CouperImage(); }
            vitesse = Mathf.Lerp(vitesse, v, 1f - Mathf.Exp(-6f * dt));

            // sous un toit, l'image redevient nette en une demi-seconde
            visible = Mathf.MoveTowards(visible, pluie > 0.02f ? 1f : 0f, dt * 2f);
            if (visible <= 0f) { CouperImage(); return; }

            float regard = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RegardMin, RegardMax, t.forward.y));
            float course = Mathf.InverseLerp(CourseMin, CourseMax, vitesse) * PartCourse;
            float recu = pluie * Mathf.Max(regard, course);
            float aspect = Mathf.Max(0.5f, cam.aspect);
            int plafond = Mathf.Min(Max, Mathf.RoundToInt(4f + 28f * force));
            aNaitre = Mathf.Min(aNaitre + recu * (1f + 9f * force) * dt, 2f);
            while (aNaitre >= 1f)
            {
                aNaitre -= 1f;
                if (nb < plafond) Naitre(aspect, force);
            }

            // pesanteur vue par l'objectif : nulle quand on regarde droit en l'air
            Vector2 bas = new Vector2(-t.right.y, -t.up.y);
            for (int i = nb - 1; i >= 0; i--)
            {
                ref Goutte g = ref gouttes[i];
                g.age += dt;
                if (g.glisse && g.age > g.attente)
                {
                    // elle avance par à-coups, accroche, repart
                    float elan = 0.35f + 0.65f * Mathf.PerlinNoise(g.age * 1.7f, g.alea * 50f);
                    float cote = (Mathf.PerlinNoise(g.alea * 80f, g.age * 1.3f) - 0.5f) * 0.5f;
                    Vector2 but = (bas + new Vector2(bas.y, -bas.x) * cote) * (g.rayon * 13f * elan);
                    g.v = Vector2.Lerp(g.v, but, 1f - Mathf.Exp(-5f * dt));
                    float pas = g.v.magnitude * dt;
                    g.p += g.v * dt;
                    g.rayon -= pas * 0.012f;
                    g.trace += pas;
                    if (g.trace > g.rayon * 3.2f && nb < plafond)
                    {
                        // petite perle laissée derrière
                        g.trace = 0f;
                        Vector2 derriere = g.p - g.v.normalized * (g.rayon * 1.6f);
                        gouttes[nb++] = new Goutte { p = derriere, rayon = g.rayon * Entre(0.3f, 0.45f), vie = Entre(0.8f, 1.8f), alea = Entre(0f, 1f) };
                    }
                }
                if (g.age >= g.vie || g.rayon < 0.0025f || g.p.y < -0.05f || g.p.y > 1.05f || Bord(g.p, aspect) <= 0f)
                    gouttes[i] = gouttes[--nb];
            }

            if (nb == 0) { passe.enabled = false; return; }
            float opacite = visible * Mathf.Clamp01(0.4f + force);
            for (int i = 0; i < nb; i++)
            {
                ref Goutte g = ref gouttes[i];
                float reste = Mathf.Clamp01((g.vie - g.age) / (g.vie * 0.45f));
                float a = opacite * Mathf.Clamp01(g.age / 0.06f) * Mathf.SmoothStep(0f, 1f, reste) * Bord(g.p, aspect);
                float allure = g.v.magnitude;
                Vector2 axe = allure > 0.002f ? g.v / allure : Vector2.down;
                passe.gouttes[i] = new Vector4(g.p.x, g.p.y, g.rayon * (0.75f + 0.25f * reste), a);
                passe.formes[i] = new Vector4(axe.x, axe.y, 1f + Mathf.Min(0.7f, allure * 4f), g.alea);
            }
            passe.nb = nb;
            passe.aspect = aspect;
            if (volume.targetCamera != cam) volume.targetCamera = cam;   // seulement l'œil du joueur : ni sondes, ni icônes
            if (!volumeObjet.activeSelf) volumeObjet.SetActive(true);
            passe.enabled = true;
        }

        void Naitre(float aspect, float force)
        {
            for (int essai = 0; essai < 6; essai++)
            {
                Vector2 p = new Vector2(Entre(0.02f, 0.98f) * aspect, Entre(0.03f, 0.99f));
                if (Bord(p, aspect) < Entre(0.25f, 1f)) continue;
                // beaucoup de petites, peu de grosses
                float h = Entre(0f, 1f);
                float r = Mathf.Lerp(0.006f, 0.017f + 0.01f * force, h * h * h);
                bool grosse = r > 0.0105f;
                gouttes[nb++] = new Goutte
                {
                    p = p, rayon = r, glisse = grosse, alea = Entre(0f, 1f),
                    attente = Entre(0.2f, 1.2f), vie = grosse ? Entre(3f, 5.5f) : Entre(1.6f, 3.6f)
                };
                return;
            }
        }

        /// 0 au centre de l'image, 1 vers les bords.
        static float Bord(Vector2 p, float aspect)
        {
            float x = p.x / aspect * 2f - 1f, y = p.y * 2f - 1f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CentreNet, CentreFin, Mathf.Sqrt(x * x + y * y)));
        }

        float Entre(float a, float b) => a + (b - a) * (float)hasard.NextDouble();

        // ---------------------------------------------------------------- arme et mains mouillées

        void AnimerMains(RueContexte c, float pluie, float dt)
        {
            if (!MainsMouillees)
            {
                eauMain = eauObjet = 0f;
                if (poseMain > 0f || poseObjet > 0f) Rendre();
                return;
            }
            float pasSec = dt / (c.Distance > Portee ? DureeSecheLoin : DureeSeche);
            float pas = pluie > 0.02f ? dt / DureeTrempe * Mathf.Lerp(0.4f, 1f, pluie) : -pasSec;
            eauMain = Mathf.Clamp01(eauMain + pas);
            eauObjet = Mathf.Clamp01(eauObjet + pas);
            if (eauMain <= 0f && eauObjet <= 0f)
            {
                if (poseMain > 0f || poseObjet > 0f) Rendre();
                return;
            }

            if (!Suivre()) return;
            // la rue s'endort en douceur : pas de saut quand Force retombe à 0
            float fondu = Mathf.Clamp01(c.Force * 4f);
            float m = Mathf.SmoothStep(0f, 1f, eauMain) * fondu, o = Mathf.SmoothStep(0f, 1f, eauObjet) * fondu;
            if (Change(m, poseMain) || Change(o, poseObjet)) Poser(m, o);
        }

        static bool Change(float voulu, float pose) => Mathf.Abs(voulu - pose) > 0.012f || (voulu <= 0f) != (pose <= 0f) || (voulu >= 1f && pose < 1f);

        /// Garde la liste des matières à jour. Ne parcourt les enfants que si l'objet tenu a changé.
        bool Suivre()
        {
            if (vue == null)
            {
                if (Time.unscaledTime < prochaineRecherche) return false;
                prochaineRecherche = Time.unscaledTime + 1f;
                PlayerController pc = GameManager.I != null ? GameManager.I.LocalPlayer : null;
                vue = pc != null && pc.cam != null ? pc.cam.GetComponentInChildren<ViewModel>(true) : null;
                if (vue == null) return false;
                empreinte = -1;
                objet = null;
            }
            // l'ancien objet est détruit, ou le nombre d'enfants change (objet sorti, flèche encochée, cartouche présentée)
            bool perdu = !ReferenceEquals(objet, null) && objet == null;
            if (empreinte >= 0 && !perdu && Compter() == empreinte) return true;
            Relever();
            return true;
        }

        int Compter() => (bras != null ? bras.childCount : 0) + (main != null ? main.childCount * 64 : 0) + (objet != null ? objet.childCount * 4096 : 0);

        void Relever()
        {
            Rendre();
            Transform avant = objet;
            objet = null;
            main = null;
            parties.Clear();
            Transform racine = vue.transform;
            bras = racine.childCount > 0 ? racine.GetChild(0) : null;
            vue.GetComponentsInChildren(true, rendus);
            for (int i = 0; i < rendus.Count; i++)
            {
                Renderer r = rendus[i];
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                Transform tenu = null;
                for (Transform t = r.transform; t != null && t != racine; t = t.parent)
                    if (t.name.StartsWith("En main", System.StringComparison.Ordinal)) { tenu = t; break; }
                if (tenu != null) objet = tenu;
                r.GetSharedMaterials(matieres);
                for (int k = 0; k < matieres.Count; k++) Ajouter(r, k, matieres[k], tenu == null);
            }
            rendus.Clear();
            matieres.Clear();
            main = objet != null && objet.parent != bras ? objet.parent : TrouverMain(racine);
            // un autre objet sort sec de la poche ; les mains, elles, restent mouillées
            if (!ReferenceEquals(avant, objet)) eauObjet = 0f;
            empreinte = Compter();
        }

        static Transform TrouverMain(Transform t)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform e = t.GetChild(i);
                if (e.name == "Main") return e;
                e = TrouverMain(e);
                if (e != null) return e;
            }
            return null;
        }

        void Ajouter(Renderer r, int indice, Material m, bool estMain)
        {
            // ni flammes, ni verre, ni shader sans lissé
            if (m == null || m.renderQueue >= (int)RenderQueue.Transparent || !m.HasProperty(IdCouleur) || !m.HasProperty(IdLisse)) return;
            bool masque = m.HasProperty(IdLisseMin) && m.HasProperty(IdLisseMax) && m.IsKeywordEnabled("_MASKMAP");
            float metal = masque && m.HasProperty(IdMetalMax) ? m.GetFloat(IdMetalMax) : (m.HasProperty(IdMetal) ? m.GetFloat(IdMetal) : 0f);
            bool peau = estMain && m.HasProperty(IdType) && Mathf.Approximately(m.GetFloat(IdType), 0f);
            // les bras ont un masque dont le métal ne sert qu'à la montre : on les traite comme du tissu
            float teinte = peau ? TeintePeau : (estMain ? TeintePoreux : Mathf.Lerp(TeintePoreux, TeinteMetal, metal));
            parties.Add(new Partie
            {
                rendu = r, indice = indice, main = estMain, masque = masque, couleur = m.GetColor(IdCouleur), teinte = teinte,
                lisseMin = masque ? m.GetFloat(IdLisseMin) : m.GetFloat(IdLisse), lisseMax = masque ? m.GetFloat(IdLisseMax) : 0f
            });
        }

        /// Pose l'eau par-dessus les matières, sans jamais toucher aux matériaux eux-mêmes.
        void Poser(float eauM, float eauO)
        {
            for (int i = 0; i < parties.Count; i++)
            {
                Partie p = parties[i];
                if (p.rendu == null) continue;
                float eau = p.main ? eauM : eauO;
                if (eau <= 0f) { p.rendu.SetPropertyBlock(null, p.indice); continue; }
                bloc.Clear();
                float k = Mathf.Lerp(1f, p.teinte, eau);
                bloc.SetColor(IdCouleur, new Color(p.couleur.r * k, p.couleur.g * k, p.couleur.b * k, p.couleur.a));
                if (p.masque)
                {
                    // le lissé vient du masque : lissé = min + (max - min) x masque ; on relève les deux bouts
                    bloc.SetFloat(IdLisseMin, Mouiller(p.lisseMin, p.main, eau));
                    bloc.SetFloat(IdLisseMax, Mouiller(p.lisseMax, p.main, eau));
                }
                else bloc.SetFloat(IdLisse, Mouiller(p.lisseMin, p.main, eau));
                p.rendu.SetPropertyBlock(bloc, p.indice);
            }
            poseMain = eauM;
            poseObjet = eauO;
        }

        static float Mouiller(float lisse, bool main, float eau)
        {
            float trempe = main ? Mathf.Lerp(MainMat, MainLisse, lisse) : Mathf.Lerp(ObjetMat, ObjetLisse, lisse);
            return Mathf.Lerp(lisse, Mathf.Max(lisse, trempe), eau);
        }

        /// Rend l'état d'origine de tout ce qui a été mouillé.
        void Rendre()
        {
            if (poseMain > 0f || poseObjet > 0f)
                for (int i = 0; i < parties.Count; i++)
                    if (parties[i].rendu != null) parties[i].rendu.SetPropertyBlock(null, parties[i].indice);
            poseMain = poseObjet = 0f;
        }
    }

    /// <summary>
    /// Passe des gouttes : réduit l'image finale au seizième (deux fois par 4), puis dessine un carré par goutte qui lit cette copie.
    /// Coupée (enabled = false), elle ne coûte rien et HDRP écrit directement à l'écran.
    /// </summary>
    public sealed class GouttesObjectifPasse : CustomPass
    {
        public const int Max = 32;   // comme RUE_GOUTTES_MAX dans le shader
        public Material material;
        [System.NonSerialized] public int nb;
        [System.NonSerialized] public float aspect = 1.78f;
        [System.NonSerialized] public readonly Vector4[] gouttes = new Vector4[Max];
        [System.NonSerialized] public readonly Vector4[] formes = new Vector4[Max];
        RTHandle quart, seizieme;

        static readonly int IdSource = Shader.PropertyToID("_RueSource"), IdTexel = Shader.PropertyToID("_RueSourceTexel"), IdCible = Shader.PropertyToID("_RueCible"),
            IdGoutte = Shader.PropertyToID("_RueGoutte"), IdForme = Shader.PropertyToID("_RueForme"), IdAspect = Shader.PropertyToID("_RueAspect");

        protected override bool executeInSceneView => false;

        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            quart = Copie(1f / 4f, "Gouttes 1/4");
            seizieme = Copie(1f / 16f, "Gouttes 1/16");
        }

        // après le post-traitement l'image est à la taille finale : pas de mise à l'échelle matérielle, comme le tampon de HDRP
        static RTHandle Copie(float echelle, string nom) => RTHandles.Alloc(Vector2.one * echelle, TextureXR.slices, dimension: TextureXR.dimension,
            colorFormat: GraphicsFormat.B10G11R11_UFloatPack32, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, useDynamicScale: false, name: nom);

        protected override void Execute(CustomPassContext ctx)
        {
            if (material == null || quart == null || seizieme == null || nb <= 0) return;
            Reduire(ctx, ctx.cameraColorBuffer, quart);
            Reduire(ctx, quart, seizieme);
            MaterialPropertyBlock b = ctx.propertyBlock;
            Source(b, seizieme);
            b.SetVectorArray(IdGoutte, gouttes);
            b.SetVectorArray(IdForme, formes);
            b.SetFloat(IdAspect, aspect);
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, material, 1, MeshTopology.Triangles, 6 * Mathf.Min(nb, Max), 1, b);
        }

        void Reduire(CustomPassContext ctx, RTHandle de, RTHandle vers)
        {
            Source(ctx.propertyBlock, de);
            Vector2Int t = Zone(vers);
            ctx.propertyBlock.SetVector(IdCible, new Vector4(1f / t.x, 1f / t.y, 0f, 0f));
            CoreUtils.SetRenderTarget(ctx.cmd, vers, ClearFlag.None);   // règle aussi la zone écrite
            CoreUtils.DrawFullScreen(ctx.cmd, material, ctx.propertyBlock, 0);
        }

        // la part remplie est calculée ici : après le post-traitement, _RTHandleScale du shader ne correspond plus aux tampons
        static void Source(MaterialPropertyBlock b, RTHandle h)
        {
            Vector2Int z = Zone(h);
            float l = h.rt.width, m = h.rt.height;
            b.SetTexture(IdSource, h);
            b.SetVector(IdTexel, new Vector4(1f / l, 1f / m, Mathf.Min(1f, z.x / l), Mathf.Min(1f, z.y / m)));
        }

        static Vector2Int Zone(RTHandle h)
        {
            Vector2Int z = h.GetScaledSize(h.rtHandleProperties.currentViewportSize);
            return new Vector2Int(Mathf.Max(1, z.x), Mathf.Max(1, z.y));
        }

        protected override void Cleanup()
        {
            quart?.Release();
            seizieme?.Release();
            quart = seizieme = null;
        }
    }
}
