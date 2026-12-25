Shader "BlightedHorizon/IlePluie"
{
    // Eau de pluie sur toute l'île (PluieIle.cs) : un triangle plein écran dessiné dans les tampons de décalques d'HDRP, avant l'éclairage.
    // Mouille tout ce qui voit le ciel (carte des toits), sans changer aucun matériau : plus sombre, plus lisse, flaques sur le plat.
    Properties
    {
        _Carte ("Toits et sol", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "DBufferMesh"
            Tags { "LightMode" = "DBufferMesh" }
            Stencil { WriteMask 16 Ref 16 Comp Always Pass Replace }
            Cull Off ZWrite Off ZTest Always
            Blend 0 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 1 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 2 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            // en 3 cibles, seul le lissé (bleu) de la troisième compte ; la quatrième n'est pas écrite
            ColorMask RGBA 0
            ColorMask RGBA 1
            ColorMask BA 2

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile_fragment DECALS_3RT DECALS_4RT
            #pragma multi_compile_fragment _ DECAL_SURFACE_GRADIENT

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Decal/Decal.cs.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Decal/Decal.hlsl"
            #include "Assets/Resources/Shaders/RueRides.hlsl"

            TEXTURE2D(_Carte);
            SAMPLER(sampler_Carte);
            float4 _IleCarte;      // 1 / taille, décalage, -, -
            float4 _IleEau;        // film (0 à 1), flaques (0 à 1), pluie (0 à 1), temps
            float4 _IleRue;        // repère de la rue de Harlow : x, z, cos, sin
            float4 _IleRueDemi;    // demi-longueur, demi-largeur, part prise par la rue (0 à 1), hauteur du sol

            struct Entree { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Sortie { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Sortie Sommet(Entree e)
            {
                Sortie s;
                UNITY_SETUP_INSTANCE_ID(e);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
                s.p = float4(e.p.xy, 0.5, 1.0);
                return s;
            }

            float Hasard(float2 c) { uint3 h = RueRidesHachage(uint3((uint)(int)c.x, (uint)(int)c.y, 7u)); return (h.x >> 8u) * (1.0 / 16777216.0); }
            float Bruit(float2 p)
            {
                float2 c = floor(p), f = p - c; f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hasard(c), Hasard(c + float2(1, 0)), f.x), lerp(Hasard(c + float2(0, 1)), Hasard(c + float2(1, 1)), f.x), f.y);
            }

            float3 Lieu(int2 px, float d) { return ComputeWorldSpacePosition((px + 0.5) * _ScreenSize.zw, d, UNITY_MATRIX_I_VP); }

            // normale de la face vue, tirée de la profondeur : de chaque côté, le voisin le plus proche en profondeur
            float3 Normale(int2 px, float d, float3 p, out float3 dx, out float3 dy)
            {
                float g = LoadCameraDepth(px - int2(1, 0)), r = LoadCameraDepth(px + int2(1, 0)), b = LoadCameraDepth(px - int2(0, 1)), h = LoadCameraDepth(px + int2(0, 1));
                dx = abs(g - d) < abs(r - d) ? p - Lieu(px - int2(1, 0), g) : Lieu(px + int2(1, 0), r) - p;
                dy = abs(b - d) < abs(h - d) ? p - Lieu(px - int2(0, 1), b) : Lieu(px + int2(0, 1), h) - p;
                float3 n = cross(dy, dx);
                float l = dot(n, n);
                n = l > 1e-18 ? n * rsqrt(l) : float3(0, 1, 0);
                return dot(n, p) > 0.0 ? -n : n;     // tournée vers la caméra (positions relatives à la caméra)
            }

            void Pixel(Sortie s, OUTPUT_DBUFFER(sortie))
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(s);
                int2 px = int2(s.p.xy);
                float d = LoadCameraDepth(px);
                if (d == UNITY_RAW_FAR_CLIP_VALUE) discard;

                float3 r = Lieu(px, d), dx, dy;
                float3 n = Normale(px, d, r, dx, dy);
                float3 p = GetAbsolutePositionWS(r);
                float loin = length(r);

                // le point voit-il le ciel ? on regarde un peu devant la face : un mur extérieur donne sur la rue, un mur intérieur sur la pièce
                float2 c = (p.xz + n.xz * 1.3) * _IleCarte.x + _IleCarte.y;
                float4 carte = SAMPLE_TEXTURE2D_LOD(_Carte, sampler_Carte, c, 0);      // toit, sol, porosité (0 = boit tout), film (0 = neige)
                float ciel = smoothstep(-0.55, -0.15, p.y - carte.x);

                // la rue de Harlow a sa propre eau
                float2 v = p.xz - _IleRue.xy;
                float2 q = abs(float2(_IleRue.z * v.x - _IleRue.w * v.y, _IleRue.w * v.x + _IleRue.z * v.y));
                float rue = saturate((_IleRueDemi.x - q.x) * 0.5) * saturate((_IleRueDemi.y - q.y) * 2.0) * _IleRueDemi.z;

                float film = _IleEau.x * ciel * carte.w * smoothstep(-0.35, 0.15, n.y + 0.12) * (1.0 - rue);
                if (film < 0.004) discard;
                float haut = saturate(n.y);

                float gros = Bruit(p.xz * 0.23 + 5.3), moyen = Bruit(p.xz * 0.71 + 31.7), fin = Bruit(p.xz * 4.1 + 11.1);
                // creux du sol : grandes nappes sur le dur, presque rien dans l'herbe
                float fond = 0.62 * gros + 0.30 * moyen + 0.08 * fin;
                float seuil = lerp(1.05, lerp(0.86, 0.565, carte.z), _IleEau.y);
                float plat = smoothstep(0.955, 0.992, n.y) * step(abs(p.y - carte.x), 0.4);
                float flaque = smoothstep(0.0, 0.03, fond - seuil) * plat * film;
                float rive = smoothstep(-0.16, 0.0, fond - seuil) * plat;

                // coulures sur les murs : bandes verticales irrégulières
                float cote = 1.0 - haut;
                float bande = Bruit(float2((p.x * n.z - p.z * n.x) * 3.1, p.y * 0.22 + 3.0)) * 0.7 + 0.3 * Bruit(float2((p.x * n.z - p.z * n.x) * 9.0, p.y * 0.5));
                float mur = lerp(1.0, 0.35 + 0.75 * bande, cote);

                float sombre = film * mur * lerp(0.30, 0.44, rive);
                sombre = lerp(sombre, 0.55, flaque);

                float lisse = lerp(0.50, 0.66, saturate(0.6 * rive + 0.5 * fin)) - 0.08 * cote;
                float poids = film * mur * lerp(0.62, 0.85, haut);

                float2 pente = 0.0;
                float lisseEau = 0.93;
                if (flaque > 0.01 && loin < 45.0)
                {
                    float perdu;
                    pente = RueRidesEmpreinte(p.xz, _IleEau.w, _IleEau.z, dx.xz, dy.xz, perdu) * saturate((45.0 - loin) * 0.08);
                    lisseEau = max(0.80, 1.0 - sqrt(sqrt(0.000024 + perdu)));
                }
                lisse = lerp(lisse, lisseEau, flaque);
                poids = lerp(poids, 1.0, flaque);

                DecalSurfaceData e;
                ZERO_INITIALIZE(DecalSurfaceData, e);
                e.baseColor = float4(0.012, 0.012, 0.011, sombre);
                #ifdef DECAL_SURFACE_GRADIENT
                e.normalWS = float4(pente.x, 0.0, pente.y, max(flaque, 0.30 * film * haut));
                #else
                e.normalWS = float4(normalize(float3(-pente.x, 1.0, -pente.y)), flaque);
                #endif
                e.mask = float4(0.0, 1.0, lisse, poids);
                e.MAOSBlend = float2(0.0, 0.0);
                ENCODE_INTO_DBUFFER(e, sortie);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
