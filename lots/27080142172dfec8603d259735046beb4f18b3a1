Shader "BlightedHorizon/Particules"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Couleur", Color) = (1,1,1,1)
        _Intensity ("Intensité (lumière)", Float) = 1
        _UseExposure ("Source de lumière (exposition)", Float) = 0
        _Plancher ("Éclat minimal à l'écran d'une source de lumière", Float) = 1.2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination", Float) = 10
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    #pragma multi_compile_instancing

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

    TEXTURE2D(_BaseMap);
    SAMPLER(sampler_BaseMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseColor;
        float _Intensity;
        float _UseExposure;
        float _Plancher;
        float _SrcBlend;
        float _DstBlend;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 positionRWS = TransformObjectToWorld(v.positionOS);
        o.positionCS = TransformWorldToHClip(positionRWS);
        o.color = v.color;
        o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
        return o;
    }

    // HDRP lie quatre cibles dans la passe transparente. Toutes doivent être écrites : sinon la fusion lit des valeurs
    // indéfinies (blocs noirs et rayures autour du feu, constatés avec le rendu logiciel ; un masque ne suffit pas).
    struct Cibles
    {
        float4 couleur : SV_Target0;
        float4 mouvement : SV_Target1;
        float4 avantRefraction : SV_Target2;
        float4 avantRefractionAlpha : SV_Target3;
    };

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.color;
        // source de lumière : intensité physique, suit l'exposition de la caméra ; sinon éclat constant à l'écran
        // (pas de lerp : une exposition invalide ne doit pas contaminer les particules qui ne l'utilisent pas)
        float k = _Intensity;
        if (_UseExposure > 0.5)
        {
            float e = GetCurrentExposureMultiplier();
            // un éclair ou une braise restent visibles en plein jour
            k = (isfinite(e) && e > 0.0) ? clamp(k * e, _Plancher, 60.0) : _Plancher;
        }
        c.rgb *= k;
        Cibles o;
        o.couleur = (any(!isfinite(c))) ? float4(0, 0, 0, 0) : c;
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
            Blend [_SrcBlend] [_DstBlend]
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
