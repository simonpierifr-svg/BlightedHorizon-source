Shader "BlightedHorizon/Flamme"
{
    // Une particule = une langue de feu : silhouette en goutte déchirée par un bruit qui monte, couleur selon la chaleur.
    // Flux de sommets attendus : position, couleur, uv, aléa stable, âge (TEXCOORD0.zw).
    Properties
    {
        _NoiseMap ("Bruit", 2D) = "gray" {}
        _Intensity ("Luminance (nits)", Float) = 3000
        _Bornes ("Éclat minimal et maximal à l'écran", Vector) = (2.6, 5, 0, 0)
        _Density ("Opacité", Float) = 0.72
        _Fade ("Fondu contre le décor (m)", Float) = 0.05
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
        float4 _Bornes;
        float _Intensity;
        float _Density;
        float _Fade;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color : COLOR;
        float4 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;
        float4 uv : TEXCOORD0;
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

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS));
        o.color = v.color;
        o.uv = v.uv;
        return o;
    }

    float Bruit(float2 p)
    {
        return SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, p).r;
    }

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float u = i.uv.x, v = saturate(i.uv.y), rnd = i.uv.z, age = saturate(i.uv.w);
        float n = Bruit(float2(u * 0.45 + rnd * 7.3, v * 0.38 - age * 0.55 + rnd * 3.1));
        float n2 = Bruit(float2(u * 1.1 + rnd * 2.7, v * 0.8 - age * 1.1 + rnd * 5.9));
        // silhouette : étroite en bas, effilée en haut, tordue par le bruit lent
        float x = u * 2.0 - 1.0 + (n - 0.5) * 1.5 * v;
        float w = 0.6 * smoothstep(-0.12, 0.34, v) * pow(1.0 - v, 0.8) + 0.02;
        float e = 1.0 - abs(x) / w + (n2 - 0.5) * 1.3 - 0.15 - smoothstep(0.35, 1.0, age) * 1.15 - (1.0 - smoothstep(0.0, 0.12, age)) * 0.8;
        float a = smoothstep(0.0, 0.55, e) * smoothstep(0.0, 0.22, v) * (1.0 - smoothstep(0.86, 1.0, v));
        float h = saturate(e * 0.95 - v * 0.5 + 0.06 - age * 0.3);
        float3 c = lerp(float3(0.55, 0.05, 0.004), float3(1.0, 0.22, 0.02), saturate(h / 0.3));
        c = lerp(c, float3(1.0, 0.5, 0.09), saturate((h - 0.3) / 0.35));
        c = lerp(c, float3(1.0, 0.78, 0.32), saturate((h - 0.65) / 0.35));
        // fondu au contact du décor
        float scene = LinearEyeDepth(LoadCameraDepth(uint2(i.positionCS.xy)), _ZBufferParams);
        a *= saturate((scene - i.positionCS.w) / max(_Fade, 1e-4)) * _Density * i.color.a;
        // luminance réelle, mais bornée : visible en plein jour, pas brûlée la nuit
        float ex = GetCurrentExposureMultiplier();
        float k = (isfinite(ex) && ex > 0.0) ? clamp(_Intensity * ex, _Bornes.x, _Bornes.y) : _Bornes.x;
        float4 r = float4(c * i.color.rgb * (k * a * (0.35 + h * 1.1)), a * 0.9);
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
