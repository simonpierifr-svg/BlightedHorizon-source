Shader "BlightedHorizon/RueNeons"
{
    // Tubes au néon des vieilles enseignes de Harlow. _Halo = 0 : verre opaque ; _Halo = 1 : lueur additive sur la tôle et dans l'air.
    // Sommets : couleur linéaire ; TEXCOORD0 = tube (canal, rayon, distance au bout du tube, 0) ou lueur (canal, u, v, 1 si voile d'air).
    Properties
    {
        _Gaine ("Luminance de la gaine colorée (nits)", Float) = 25
        _Coeur ("Luminance du coeur (nits)", Float) = 110
        _Bornes ("Éclat à l'écran : gaine min, max, coeur min, max", Vector) = (0.6, 1.8, 1.2, 6)
        _Lueur ("Force de la lueur sur la tôle", Float) = 0.4
        _Voile ("Force de la lueur dans l'air", Float) = 0.05
        _Halo ("Lueur (0 tube, 1 halo)", Float) = 0
        _SrcBlend ("Source", Float) = 1
        _DstBlend ("Destination", Float) = 0
        _ZWrite ("Écrit la profondeur", Float) = 1
        _Cull ("Faces cachées", Float) = 2
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    #pragma multi_compile_instancing

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/NormalBuffer.hlsl"

    // état de chaque tube, 0 à 1, posé par Neons.cs (16 x 4 canaux)
    float4 _RueNeonEtat[16];

    CBUFFER_START(UnityPerMaterial)
        float4 _Bornes;
        float _Gaine;
        float _Coeur;
        float _Lueur;
        float _Voile;
        float _Halo;
        float _SrcBlend;
        float _DstBlend;
        float _ZWrite;
        float _Cull;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float3 normalOS : NORMAL;
        float4 color : COLOR;
        float4 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;          // rgb, état du tube
        float4 uv : TEXCOORD0;
        float3 normalWS : TEXCOORD1;
        float4 positionRWS : TEXCOORD2; // w : élargissement (1 = grandeur vraie)
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p = TransformObjectToWorld(v.positionOS);
        float3 n = TransformObjectToWorldNormal(v.normalOS);
        float large = 1.0;
        if (_Halo < 0.5)
        {
            // de loin un tube est plus fin qu'un pixel : on l'épaissit à ~1,3 pixel pour qu'il ne scintille pas
            float w = abs(TransformWorldToHClip(p).w);
            float pixel = 2.0 * w / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0);
            float r = max(v.uv.y, 1e-4), voulu = clamp(pixel * 0.65, r, max(r, 0.05));
            p += n * (voulu - r);
            large = voulu / r;
        }
        uint c = min((uint)(v.uv.x + 0.5), 63u);
        o.positionCS = TransformWorldToHClip(p);
        o.color = float4(v.color.rgb, _RueNeonEtat[c >> 2][c & 3]);
        o.uv = v.uv;
        o.normalWS = n;
        o.positionRWS = float4(p, large);
        return o;
    }

    // Exposition de la caméra, jamais invalide
    float Exposition()
    {
        float e = GetCurrentExposureMultiplier();
        return (isfinite(e) && e > 0.0) ? e : 0.05;
    }

    // Toutes les cibles liées doivent être écrites (voir BlightedHorizon_Particules)
    struct Cibles
    {
        float4 couleur : SV_Target0;
        float4 c1 : SV_Target1;
        float4 c2 : SV_Target2;
        float4 c3 : SV_Target3;
    };

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float ex = Exposition(), etat = saturate(i.color.a);
        float k = clamp(_Gaine * ex, _Bornes.x, _Bornes.y), kc = clamp(_Coeur * ex, _Bornes.z, _Bornes.w);
        float3 r;
        if (_Halo > 0.5)
        {
            float d2 = dot(i.uv.yz, i.uv.yz), f = saturate(1.0 - d2);
            float dist = length(i.positionRWS.xyz);
            float g;
            if (i.uv.w > 0.5)
            {
                // voile dans l'air humide : fondu contre le mur et la tôle
                float scene = LinearEyeDepth(LoadCameraDepth(uint2(i.positionCS.xy)), _ZBufferParams);
                g = f * f * _Voile * saturate((scene - i.positionCS.w) / 0.35);
            }
            else g = f * f / (1.0 + 9.0 * d2) * _Lueur;
            r = i.color.rgb * (k * etat * g * exp(-dist * 0.012));
        }
        else
        {
            float3 N = normalize(i.normalWS), V = GetWorldSpaceNormalizeViewDir(i.positionRWS.xyz);
            float ndv = saturate(dot(N, V));
            // coeur presque blanc, gaine colorée ; de loin la couleur l'emporte
            float coeur = smoothstep(0.5, 0.98, ndv) * lerp(0.85, 0.3, saturate(i.positionRWS.w - 1.0));
            float bout = smoothstep(0.015, 0.09, i.uv.z); // électrodes noircies
            float3 blanc = lerp(i.color.rgb, float3(1.0, 0.95, 0.9), 0.75);
            float3 lum = lerp(i.color.rgb * (k * lerp(0.6, 1.0, ndv)), blanc * kc, coeur) * (etat * lerp(0.12, 1.0, bout));
            // verre éteint : blanchâtre et poussiéreux le jour (l'exposition dit s'il fait jour), presque invisible la nuit
            float jour = smoothstep(7.0, 11.0, -log2(1.2 * ex));
            float poussiere = 0.5 + 0.5 * saturate(N.y);
            float3 verre = lerp(float3(0.34, 0.33, 0.30), i.color.rgb, 0.1) * lerp(0.35, 1.0, bout) * lerp(0.7, 1.15, poussiere) * lerp(1.2, 0.85, ndv);
            r = lum + verre * lerp(0.02, 0.62, jour) * (1.0 - 0.8 * etat);
        }
        Cibles o;
        o.couleur = any(!isfinite(r)) ? float4(0, 0, 0, 1) : float4(r, _Halo > 0.5 ? 0.0 : 1.0);
        o.c1 = 0; o.c2 = 0; o.c3 = 0;
        return o;
    }

    struct CiblesProfondeur
    {
        float4 normale : SV_Target0;
        float4 decalque : SV_Target1;
    };

    CiblesProfondeur FragProfondeur(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        NormalData d;
        d.normalWS = normalize(i.normalWS);
        d.perceptualRoughness = 0.4;
        CiblesProfondeur o;
        EncodeIntoNormalBuffer(d, o.normale);
        o.decalque = 0;
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DepthForwardOnly"
            Tags { "LightMode" = "DepthForwardOnly" }
            Stencil { WriteMask 8 Ref 0 Comp Always Pass Replace }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragProfondeur
            ENDHLSL
        }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Stencil { WriteMask 3 Ref 0 Comp Always Pass Replace }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
    Fallback Off
}
