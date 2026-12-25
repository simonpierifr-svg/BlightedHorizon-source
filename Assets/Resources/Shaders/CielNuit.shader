Shader "BlightedHorizon/CielNuit"
{
    // Étoiles, Voie lactée, lueur de l'horizon et lune, ajoutées au ciel la nuit. Dôme centré sur la caméra, posé sur le plan
    // lointain : tout le décor passe devant. Aucune texture d'image, seulement le bruit des flammes.
    Properties
    {
        _NoiseMap ("Bruit", 2D) = "gray" {}
        _MoonDir ("Direction de la lune", Vector) = (0, 1, 0, 0)
        _Nuit ("Nuit (0 à 1)", Float) = 1
        _Clair ("Ciel dégagé (0 à 1)", Float) = 1
        _Tour ("Rotation des étoiles (rad)", Float) = 0
        _Nits ("Luminance de référence (nits)", Float) = 5
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    #pragma multi_compile_instancing

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

    TEXTURE2D(_NoiseMap);
    SAMPLER(sampler_NoiseMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _NoiseMap_ST;
        float4 _MoonDir;
        float _Nuit;
        float _Clair;
        float _Tour;
        float _Nits;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 dir : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // toutes les cibles de la passe transparente sont écrites (voir BlightedHorizon_Particules)
    struct Cibles
    {
        float4 couleur : SV_Target0;
        float4 mouvement : SV_Target1;
        float4 avantRefraction : SV_Target2;
        float4 avantRefractionAlpha : SV_Target3;
    };

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        // repère relatif à la caméra : le dôme la suit sans matrice
        o.positionCS = TransformWorldToHClip(v.positionOS * 100.0);
        o.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * o.positionCS.w;
        o.dir = v.positionOS;
        return o;
    }

    float Bruit(float2 p)
    {
        return SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p, 0).r;
    }

    float4 Alea(float3 c)
    {
        float3 p = frac(c * float3(0.1031, 0.1030, 0.0973));
        p += dot(p, p.yzx + 33.33);
        return frac(float4((p.x + p.y) * p.z, (p.x + p.z) * p.y, (p.y + p.z) * p.x, (p.x + p.y + p.z) * (p.x * 0.7 + 0.3)));
    }

    // une étoile au plus par case d'une grille coupée par la sphère ; taille minimale d'un pixel pour ne pas scintiller
    float3 Etoiles(float3 d, float cases, float px, float part, float eclat, float puissance)
    {
        float3 q = d * cases;
        float3 c = floor(q);
        float4 r = Alea(c + cases);
        float k = saturate((r.w - 1.0 + part) / max(part, 1e-4));
        float3 s = normalize(c + 0.25 + 0.5 * r.xyz);
        float a = length(d - s) / (px * (0.72 + 0.35 * k));
        float t = (r.x - 0.5) * 2.0;
        return float3(1.0 + 0.25 * t, 1.0, 1.0 - 0.3 * t) * (exp(-a * a) * pow(k, puissance) * eclat);
    }

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 d = normalize(i.dir);
        float px = max(length(ddx(d)), length(ddy(d)));
        float up = saturate(d.y);
        float3 c = float3(0.030, 0.046, 0.085) * exp(-up * 3.0) + float3(0.0055, 0.0095, 0.022);

        // voûte étoilée : tourne lentement autour d'un pôle incliné
        float3 pole = normalize(float3(0.1, 0.72, 0.68));
        float sn = sin(_Tour), cs = cos(_Tour);
        float3 e = d * cs + cross(pole, d) * sn + pole * dot(pole, d) * (1.0 - cs);
        float3 n = normalize(float3(0.55, 0.35, 0.62));
        float3 e1 = normalize(cross(n, float3(0, 1, 0)));
        float3 e2 = cross(n, e1);
        float b = dot(e, n);
        float lon = atan2(dot(e, e2), dot(e, e1)) / 6.2831853;
        float n2 = Bruit(float2(lon * 7.0 + 0.37, b * 2.6 + 0.1));
        float band = exp(-b * b / 0.04);
        float core = exp(-b * b / 0.005625);
        float cloud = saturate(Bruit(float2(lon * 3.0, b * 1.1 + 0.3)) * 0.7 + n2 * 0.5 + Bruit(float2(lon * 17.0 + 0.7, b * 6.0 + 0.2)) * 0.25 - 0.42);
        float dust = smoothstep(0.42, 0.75, Bruit(float2(lon * 5.0 + 0.11, b * 2.2 + 0.55)) * 0.6 + n2 * 0.5) * core;
        float3 ciel = float3(0.17, 0.17, 0.205) * (band * cloud * (1.0 - dust * 0.8) * 0.34) + float3(0.05, 0.038, 0.026) * (core * cloud * (1.0 - dust));
        ciel += Etoiles(e, 42.0, px, 0.03, 3.4, 2.5);
        ciel += Etoiles(e, 95.0, px, 0.045 * (1.0 + band), 0.75, 2.5);
        ciel += Etoiles(e, 190.0, px, 0.015 + 0.16 * band * (0.3 + cloud), 0.2, 1.5);
        // temps couvert : plafond gris, plus de bleu franc
        c = lerp(dot(c, float3(0.3, 0.45, 0.25)) * float3(0.92, 0.97, 1.12), c, _Clair);
        c += ciel * (smoothstep(0.02, 0.32, d.y) * _Clair);

        // lune : boule éclairée de côté, mers sombres, halo
        float3 m = normalize(_MoonDir.xyz);
        float ca = dot(d, m);
        float3 r = normalize(cross(float3(0, 1, 0), m));
        float3 u = cross(m, r);
        float2 p = float2(dot(d, r), dot(d, u)) / 0.021;
        float rr = dot(p, p);
        float3 boule = float3(p, sqrt(saturate(1.0 - rr)));
        float lit = pow(saturate(dot(boule, normalize(float3(-0.55, 0.25, 0.8))) * 1.6), 0.7);
        float mers = Bruit(p * 0.16 + float2(0.31, 0.62)) * 0.65 + Bruit(p * 0.5 + float2(0.2, 0.8)) * 0.35;
        float alb = (0.34 + 0.66 * smoothstep(0.36, 0.6, mers)) * (0.86 + 0.28 * Bruit(p * 1.6));
        float bord = max(px / 0.021, 0.04);
        float disque = (1.0 - smoothstep(1.0 - bord, 1.0 + bord, sqrt(rr))) * step(0.0, ca) * _Clair;
        float halo = (exp(-(1.0 - ca) * 1400.0) * 0.16 + exp(-(1.0 - ca) * 70.0) * 0.03) * lerp(0.35, 1.0, _Clair);
        c = c * (1.0 - disque) + float3(1.0, 0.96, 0.88) * (disque * lit * alb * 1.9) + float3(0.75, 0.85, 1.0) * halo;

        float ex = GetCurrentExposureMultiplier();
        c *= ((isfinite(ex) && ex > 0.0) ? ex : 0.0) * _Nits * _Nuit;
        // sous l'horizon : la brume et la mer du jeu prennent le relais
        c *= smoothstep(-0.12, 0.0, d.y);
        Cibles o;
        o.couleur = any(!isfinite(c)) ? float4(0, 0, 0, 0) : float4(min(c, 60.0), 0.0);
        o.mouvement = 0;
        o.avantRefraction = 0;
        o.avantRefractionAlpha = 0;
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
    Fallback Off
}
