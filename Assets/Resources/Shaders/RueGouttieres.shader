Shader "BlightedHorizon/RueGouttieres"
{
    // Eau qui tombe ou qui court en nappe : l'image derrière est déviée par les filets, qui prennent aussi la lueur diffuse de la rue.
    // Sommets : uv0.x = mètres en travers, uv0.y = secondes d'écoulement depuis la source, uv1.x = temps de chute (dérive au vent), couleur.a = enveloppe.
    Properties
    {
        _BaseMap ("Filets : pente (RG), épaisseur (B), écume (A)", 2D) = "gray" {}
        _Reglage ("Largeur du motif (m), fréquences 1 et 2 (1/s), rupture", Vector) = (0.9, 2, 2.9, 0.5)
        _Defile ("Défilement des deux couches, temps", Vector) = (0, 0, 0, 0)
        _Vent ("Dérive (repère du monde)", Vector) = (0, 0, 0, 0)
        _Debit ("Débit", Range(0, 1)) = 1
        _Deviation ("Déviation de l'image", Float) = 0.05
        _Eclat ("Part de lueur diffuse", Float) = 0.5
        _Opacite ("Opacité", Float) = 0.85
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
        float4 _Reglage;
        float4 _Defile;
        float4 _Vent;
        float _Debit;
        float _Deviation;
        float _Eclat;
        float _Opacite;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        float2 chute : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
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
        float3 p = TransformObjectToWorld(v.positionOS);
        float t = v.chute.x;
        // le rideau ondule : chaque paquet d'eau garde l'écart qu'il avait en quittant le chéneau
        float depart = _Defile.z - t;
        float onde = sin(depart * 5.1 + v.uv.x * 3.0) * 0.6 + sin(depart * 11.7 - v.uv.x * 7.0) * 0.4;
        p += _Vent.xyz * (t * t * (1.0 + 0.35 * onde)) + float3(0.03, 0.0, 0.03) * (onde * t);
        o.positionCS = TransformWorldToHClip(p);
        o.color = v.color;
        o.uv = v.uv;
        return o;
    }

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float2 a = float2(i.uv.x / _Reglage.x, i.uv.y * _Reglage.y - _Defile.x);
        float2 b = float2(i.uv.x / _Reglage.x * 1.7 + 0.37, i.uv.y * _Reglage.z - _Defile.y);
        float4 f = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a);
        float4 g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, b);
        float ep = max(f.b, g.b * 0.8);
        float2 pente = (f.rg - 0.5) + (g.rg - 0.5) * 0.8;
        // moins d'eau ou chute plus longue : seuls les filets les plus épais tiennent, puis se rompent en gouttes
        float seuil = saturate(0.08 + (1.0 - _Debit) * 0.42 + _Reglage.w * i.uv.y * 0.3);
        float al = smoothstep(seuil, seuil + 0.3, ep) * i.color.a * saturate(_Debit * 4.0) * _Opacite;

        float2 ecran = i.positionCS.xy * _ScreenSize.zw;
        float loin = 1.0 / max(1.0, i.positionCS.w * 0.35);
        float3 derriere = SampleCameraColor(saturate(ecran + pente * (_Deviation * loin)), 0);
        float3 lueur = SampleCameraColor(saturate(ecran + pente * 0.12 + float2(0.0, -0.05)), 5);
        float bord = saturate(length(pente) * 2.2);
        float mousse = saturate(f.a + g.a * 0.6);
        float3 c = derriere * (1.0 - 0.25 * bord) + lueur * (_Eclat * (bord + mousse * 1.2));
        float4 r = float4(c * i.color.rgb, saturate(al));
        // caméra sans copie de l'image (sondes de réflexion) : rien plutôt qu'une bande noire
        if (_EnableSSRefraction == 0) r = 0;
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
            Blend SrcAlpha OneMinusSrcAlpha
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
