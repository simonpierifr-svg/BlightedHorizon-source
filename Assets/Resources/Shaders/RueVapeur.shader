Shader "BlightedHorizon/RueVapeur"
{
    // Vapeur et fumée de la rue (VapeurRue.cs). Un carré par bouffée, tourné ici vers la caméra ; planche 8x8 : rouge et vert = écart
    // d'éclairage droite/gauche et haut/bas, bleu = lumière moyenne reçue dans l'épaisseur, alpha = opacité.
    // La couleur des sommets est une luminance réelle (nits) calculée depuis les lumières voisines.
    Properties
    {
        _Planche ("Planche de volutes", 2D) = "black" {}
        _Ambiance ("Lueur minimale à l'écran", Color) = (0.01, 0.012, 0.015, 1)
        _Eclat ("Éclat maximal à l'écran", Float) = 0.55
        _Force ("Présence (0 à 1)", Float) = 1
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    #pragma multi_compile_instancing

    // brouillard volumétrique de la rue, sans la perspective aérienne (inutile à moins de 200 m)
    #define ATMOSPHERE_NO_AERIAL_PERSPECTIVE
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonLighting.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"

    TEXTURE2D(_Planche);
    SAMPLER(sampler_Planche);

    CBUFFER_START(UnityPerMaterial)
        float4 _Planche_ST;
        float4 _Ambiance;
        float _Eclat;
        float _Force;
    CBUFFER_END

    struct Attributes
    {
        float3 centre : POSITION;
        float4 forme : TEXCOORD0;    // coin (-1 ou 1), rotation (rad), taille (m)
        float4 lumiere : TEXCOORD1;  // luminance (nits), opacité
        float4 sens : TEXCOORD2;     // direction moyenne de la lumière (longueur = netteté), image de la planche
        float4 divers : TEXCOORD3;   // érosion, miroir (-1 ou 1), fondu contre le décor (m), clarté propre
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 uv : TEXCOORD0;
        float4 couleur : TEXCOORD1;
        float4 sens : TEXCOORD2;     // lumière dans le repère de l'image, mélange des deux images
        float3 positionRWS : TEXCOORD3;
        float3 divers : TEXCOORD4;   // érosion, fondu, clarté propre
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // HDRP lie quatre cibles dans la passe transparente : toutes doivent être écrites (voir BlightedHorizon_Particules)
    struct Cibles
    {
        float4 couleur : SV_Target0;
        float4 mouvement : SV_Target1;
        float4 avantRefraction : SV_Target2;
        float4 avantRefractionAlpha : SV_Target3;
    };

    float2 Case(float image, float2 coin)
    {
        float i = clamp(floor(image), 0.0, 63.0);
        float ligne = floor(i / 8.0);
        return float2(i - ligne * 8.0 + coin.x, 7.0 - ligne + coin.y) / 8.0;
    }

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 c = TransformObjectToWorld(v.centre);
        float d = max(length(c), 1e-3);
        float3 avant = c / d;
        float3 droite = normalize(cross(UNITY_MATRIX_V[1].xyz, avant) + float3(1e-5, 0, 0));
        float3 haut = cross(avant, droite);
        float s, k;
        sincos(v.forme.z, s, k);
        float3 ax = droite * k + haut * s, ay = haut * k - droite * s;
        // une bouffée qui arrive sur la caméra s'efface avant de couvrir l'écran
        float pres = smoothstep(0.35, 1.0, d / (0.9 + v.forme.w));
        float taille = pres > 0.0 ? v.forme.w * 0.5 : 0.0;
        float3 p = c + (ax * v.forme.x + ay * v.forme.y) * taille;
        o.positionRWS = p;
        o.positionCS = TransformWorldToHClip(p);
        float2 coin = float2(v.forme.x * v.divers.y, v.forme.y) * 0.5 + 0.5;
        o.uv = float4(Case(v.sens.w, coin), Case(v.sens.w + 1.0, coin));
        float3 l = mul((float3x3)GetObjectToWorldMatrix(), v.sens.xyz);
        o.sens = float4(dot(l, ax) * v.divers.y, dot(l, ay), dot(l, avant), frac(v.sens.w));

        // luminance ramenée à l'écran, bornée en douceur : ni éblouissante sous un réverbère, ni noire dans l'ombre
        float e = GetCurrentExposureMultiplier();
        e = (isfinite(e) && e > 0.0) ? e : 0.0;
        float3 lum = v.lumiere.rgb * e;
        float y = dot(lum, float3(0.2126, 0.7152, 0.0722));
        lum *= _Eclat / (_Eclat + y);
        o.couleur = float4(lum, v.lumiere.a * pres * _Force);
        o.divers = v.divers.xzw;
        return o;
    }

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float4 t = lerp(SAMPLE_TEXTURE2D(_Planche, sampler_Planche, i.uv.xy), SAMPLE_TEXTURE2D(_Planche, sampler_Planche, i.uv.zw), i.sens.w);
        float a = saturate((t.a - i.divers.x) / max(1.0 - i.divers.x, 0.05)) * i.couleur.a;
        // fondu au contact du décor
        float scene = LinearEyeDepth(LoadCameraDepth(uint2(i.positionCS.xy)), _ZBufferParams);
        a *= saturate((scene - i.positionCS.w) / max(i.divers.y, 1e-3)) * saturate((i.positionCS.w - 0.25) / 0.8);
        // éclairage directionnel dans l'épaisseur ; lumière derrière : les bords fins s'illuminent
        float eclaire = max(0.3 + 0.7 * t.b + dot((t.rg - 0.5) * 2.0, i.sens.xy), 0.0) * 1.1;
        eclaire *= 1.0 + 0.8 * i.sens.z * (1.0 - 0.6 * t.a);
        float3 rgb = i.couleur.rgb * eclaire + _Ambiance.rgb * i.divers.z * (0.4 + 0.6 * t.b);
        float4 r = float4(rgb * a, a);

        PositionInputs pos = GetPositionInput(i.positionCS.xy, _ScreenSize.zw, i.positionCS.z, i.positionCS.w, i.positionRWS);
        float3 brume, voile;
        EvaluateAtmosphericScattering(pos, GetWorldSpaceNormalizeViewDir(i.positionRWS), brume, voile);
        r.rgb = r.rgb * (1.0 - voile) + brume * r.a;

        Cibles o;
        o.couleur = any(!isfinite(r)) ? float4(0, 0, 0, 0) : r;
        o.mouvement = 0;
        o.avantRefraction = 0;
        o.avantRefractionAlpha = 0;
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend One OneMinusSrcAlpha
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
