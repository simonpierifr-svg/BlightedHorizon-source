using System;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Pluie sur toute l'île : le sol, les murs, les toits, les arbres et les véhicules se mouillent, des flaques montent sur le plat, puis tout sèche.
    /// Une seule passe plein écran (shader BlightedHorizon/IlePluie), coupée par temps sec. Une carte des toits garde les intérieurs au sec ;
    /// elle est relevée une fois autour de tous les lieux, puis entretenue autour du joueur (bases construites en jeu).
    /// Essais : -sans-pluie-ile.
    /// </summary>
    [DefaultExecutionOrder(20010)]
    public sealed class PluieIle : MonoBehaviour
    {
        const int Cote = 1024, ParImage = 48;
        const float DureeMouille = 35f, DureeSeche = 240f;
        /// Entretien de la carte près du joueur : demi-côté en cases, délai.
        const int DemiEntretien = 24;
        const float DelaiEntretien = 2.5f;
        const float Haut = 160f;

        public static PluieIle I { get; private set; }
        /// Humidité des surfaces à ciel ouvert, 0 à 1.
        public float Mouille { get; private set; }

        static readonly int IdCarte = Shader.PropertyToID("_Carte"), IdRepere = Shader.PropertyToID("_IleCarte"), IdEau = Shader.PropertyToID("_IleEau"),
            IdRue = Shader.PropertyToID("_IleRue"), IdDemi = Shader.PropertyToID("_IleRueDemi");

        WorldGenerator monde; Material matiere; MeshRenderer rendu; Texture2D carte;
        Color[] cases; float taille, entretien; int ligne; bool demarre, prete;

        public static void Creer(WorldGenerator monde, Transform parent)
        {
            if (!Application.isPlaying || Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || monde.Terrain == null) return;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sans-pluie-ile") >= 0) { Debug.Log("ILE pluie coupée"); return; }
            Shader s = Lot.Charger<Shader>("Shaders/IlePluie");
            if (s == null || !s.isSupported) { Debug.LogError("ILE shader de pluie absent"); return; }
            var o = new GameObject("Pluie sur l'île");
            o.transform.SetParent(parent, false);
            PluieIle p = o.AddComponent<PluieIle>();
            p.Preparer(monde, new Material(s) { name = "Pluie sur l'île" });
            I = p;
        }

        void Preparer(WorldGenerator w, Material m)
        {
            monde = w; matiere = m; taille = w.size;
            cases = new Color[Cote * Cote];
            float[,,] sol = w.Terrain.terrainData.GetAlphamaps(0, 0, w.Terrain.terrainData.alphamapWidth, w.Terrain.terrainData.alphamapHeight);
            int a = sol.GetLength(0);
            for (int j = 0; j < Cote; j++)
                for (int i = 0; i < Cote; i++)
                {
                    int y = j * a / Cote, x = i * a / Cote;
                    // couches : 0 forêt, 1 prairie, 2 sable, 3 roche, 4 neige, 5 boue, 6 goudron, 7 feuilles
                    float dur = sol[y, x, 6] + sol[y, x, 5] * 0.85f + sol[y, x, 3] * 0.5f + sol[y, x, 7] * 0.3f + (sol[y, x, 0] + sol[y, x, 1]) * 0.22f;
                    float h = w.HeightAt(X(i), X(j));
                    cases[j * Cote + i] = new Color(h, h, Mathf.Clamp01(dur), 1f - Mathf.Clamp01(sol[y, x, 4] * 1.3f));
                }
            carte = new Texture2D(Cote, Cote, TextureFormat.RGBAHalf, false, true) { name = "Toits de l'île", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

            var mesh = new Mesh { name = "Plein écran" };
            mesh.SetVertices(new[] { new Vector3(-1f, -1f, 0f), new Vector3(-1f, 3f, 0f), new Vector3(3f, -1f, 0f) });
            mesh.SetTriangles(new[] { 0, 1, 2 }, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8000f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            rendu = gameObject.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = matiere; rendu.shadowCastingMode = ShadowCastingMode.Off; rendu.receiveShadows = false; rendu.lightProbeUsage = LightProbeUsage.Off;
            rendu.reflectionProbeUsage = ReflectionProbeUsage.Off; rendu.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; rendu.enabled = false;
            matiere.SetTexture(IdCarte, carte);
            matiere.SetVector(IdRepere, new Vector4(1f / taille, 0.5f, 0f, 0f));
        }

        float X(int i) => (i + 0.5f) / Cote * taille - taille * 0.5f;

        /// Le sol prend tout de suite l'humidité de la météo (captures).
        public void Mouiller() { Mouille = But(); }

        static float But() { float p = Weather.I != null ? Weather.I.Rain : 0f; return p > 0.02f ? Mathf.Clamp01(p * 1.7f) : 0f; }

        void LateUpdate()
        {
            if (monde == null || rendu == null) return;
            if (!prete)
            {
                // relevé en deux secondes environ, après la génération
                Relever(0, ligne, Cote, Mathf.Min(ParImage, Cote - ligne));
                ligne += ParImage;
                if (ligne < Cote) return;
                prete = true; Envoyer();
                Debug.Log("ILE carte des toits prête");
            }
            float but = But();
            if (!demarre) { demarre = true; Mouille = but; }
            Mouille = Mathf.MoveTowards(Mouille, but, Time.deltaTime / (but > Mouille ? DureeMouille : DureeSeche));
            Camera cam = Camera.main;
            bool visible = Mouille > 0.004f && cam != null && !Zones.Underground(cam.transform.position);
            if (rendu.enabled != visible) rendu.enabled = visible;
            if (!visible) return;

            entretien -= Time.unscaledDeltaTime;
            if (entretien <= 0f)
            {
                entretien = DelaiEntretien;
                Vector3 o = cam.transform.position;
                int ci = Mathf.Clamp(Mathf.FloorToInt((o.x / taille + 0.5f) * Cote) - DemiEntretien, 0, Cote - 2 * DemiEntretien), cj = Mathf.Clamp(Mathf.FloorToInt((o.z / taille + 0.5f) * Cote) - DemiEntretien, 0, Cote - 2 * DemiEntretien);
                if (Relever(ci, cj, 2 * DemiEntretien, 2 * DemiEntretien)) Envoyer();
            }
            // le sol boit d'abord, les flaques ne montent qu'ensuite ; elles sèchent en dernier
            matiere.SetVector(IdEau, new Vector4(Mathf.Clamp01(Mouille * 1.8f), Mathf.Clamp01((Mouille - 0.15f) / 0.75f), Weather.I != null ? Mathf.Clamp01(Weather.I.Rain * 1.3f) : 0f, Mathf.Repeat(Time.time, 512f)));
            RuePluie rue = RuePluie.I;
            if (rue != null && rue.Contexte != null && rue.Contexte.racine != null)
            {
                Transform t = rue.Contexte.racine; float a = t.eulerAngles.y * Mathf.Deg2Rad;
                matiere.SetVector(IdRue, new Vector4(t.position.x, t.position.z, Mathf.Cos(a), Mathf.Sin(a)));
                matiere.SetVector(IdDemi, new Vector4(RueContexte.DemiLongueur + 1f, RueContexte.Facade + 0.6f, rue.Active ? Mathf.Clamp01(rue.Contexte.Force / Mathf.Max(0.05f, Mathf.Max(rue.Contexte.Nuit, Mathf.Max(rue.Contexte.Pluie, rue.Contexte.Mouille)))) : 0f, 0f));
            }
            else matiere.SetVector(IdDemi, Vector4.zero);
        }

        void Envoyer() { carte.SetPixels(cases); carte.Apply(false, false); }

        /// Rayons verticaux du ciel vers le sol. Rend vrai si une case a changé.
        bool Relever(int i0, int j0, int li, int lj)
        {
            int n = li * lj; bool change = false;
            var rayons = new NativeArray<RaycastCommand>(n, Allocator.TempJob); var touches = new NativeArray<RaycastHit>(n, Allocator.TempJob);
            var q = new QueryParameters(Physics.DefaultRaycastLayers, false, QueryTriggerInteraction.Ignore, false);
            for (int k = 0; k < n; k++) rayons[k] = new RaycastCommand(new Vector3(X(i0 + k % li), Haut, X(j0 + k / li)), Vector3.down, q, Haut + 60f);
            RaycastCommand.ScheduleBatch(rayons, touches, 256).Complete();
            for (int k = 0; k < n; k++)
            {
                int c = (j0 + k / li) * Cote + i0 + k % li;
                Collider t = touches[k].collider;
                float sol = cases[c].g, toit = t != null && !(t is TerrainCollider) && !(t is CharacterController) && touches[k].point.y > sol + 2f ? touches[k].point.y : sol;
                if (Mathf.Abs(cases[c].r - toit) > 0.05f) { cases[c].r = toit; change = true; }
            }
            rayons.Dispose(); touches.Dispose();
            return change;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (carte != null) Destroy(carte);
            if (matiere != null) Destroy(matiere);
        }
    }
}
