Shader "FullScreen/BlightedHorizon/RueGouttes"
{
    // Gouttes d'eau sur l'objectif (voir GouttesObjectif.cs).
    // Passe 0 : réduit l'image par 4 (moyenne exacte de 4 x 4 pixels) ; appelée deux fois, elle donne une copie au seizième.
    // Passe 1 : un petit carré par goutte, posé sur l'image, qui montre cette copie renversée comme le fait une vraie goutte.
    // On n'écrit jamais dans la texture qu'on lit, et rien n'est calculé en dehors des gouttes.
    Properties
    {
        _RueRefraction ("Largeur de l'image vue dans une goutte (hauteurs d'écran)", Float) = 0.2
    }

    HLSLINCLUDE

    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    #define RUE_GOUTTES_MAX 32

    TEXTURE2D_X(_RueSource);
    float4 _RueSourceTexel;     // xy : taille d'un texel de la source, zw : part de la source réellement remplie (résolution dynamique)
    float4 _RueCible;           // xy : 1 / taille de la zone écrite
    float4 _RueGoutte[RUE_GOUTTES_MAX];   // xy : centre (en hauteurs d'écran, y vers le haut), z : rayon, w : opacité
    float4 _RueForme[RUE_GOUTTES_MAX];    // xy : direction de glisse, z : allongement (1 = ronde), w : aléa
    float _RueAspect;
    float _RueRefraction;

    float3 LireSource(float2 uv)
    {
        // uv de 0 à 1 dans l'image visible ; on reste à un demi-texel du bord de la zone remplie
        float2 p = clamp(uv * _RueSourceTexel.zw, _RueSourceTexel.xy * 0.5, _RueSourceTexel.zw - _RueSourceTexel.xy * 0.5);
        return SAMPLE_TEXTURE2D_X_LOD(_RueSource, s_linear_clamp_sampler, p, 0).rgb;
    }

    float4 Reduire(Varyings i) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float2 uv = i.positionCS.xy * _RueCible.xy;
        float2 t = _RueSourceTexel.xy / _RueSourceTexel.zw;
        float3 c = LireSource(uv + float2(-t.x, -t.y)) + LireSource(uv + float2(t.x, -t.y))
                 + LireSource(uv + float2(-t.x, t.y)) + LireSource(uv + float2(t.x, t.y));
        c *= 0.25;
        return float4(any(!isfinite(c)) ? float3(0, 0, 0) : c, 1);
    }

    struct VersPixel
    {
        float4 positionCS : SV_POSITION;
        float2 q : TEXCOORD0;                          // position dans la goutte, rayon 1, +y = sens de glisse
        nointerpolation float4 goutte : TEXCOORD1;
        nointerpolation float4 forme : TEXCOORD2;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    #define RUE_MARGE 1.25

    VersPixel VertGouttes(Attributes input)
    {
        VersPixel o;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        uint n = min(input.vertexID / 6, (uint)(RUE_GOUTTES_MAX - 1));
        uint s = input.vertexID % 6;
        float2 q = float2((s == 1 || s == 2 || s == 4) ? 1.0 : -1.0, (s == 2 || s == 4 || s == 5) ? 1.0 : -1.0) * RUE_MARGE;
        float4 g = _RueGoutte[n], f = _RueForme[n];
        float2 p = g.xy + (f.xy * (q.y * f.z) + float2(f.y, -f.x) * q.x) * g.z;
        float2 ndc = float2(p.x / max(_RueAspect, 0.01), p.y);
        // les images de HDRP sont rangées tête en bas là où v part du haut : v = 0 est le bas de la scène
        float2 c = ndc * 2.0 - 1.0;
    #if UNITY_UV_STARTS_AT_TOP
        c.y = -c.y;
    #endif
        o.positionCS = float4(c, 0.5, 1.0);
        o.q = q;
        o.goutte = g;
        o.forme = f;
        return o;
    }

    float4 Goutte(VersPixel i) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float alea = i.forme.w;
        // contour irrégulier, queue effilée quand la goutte glisse
        float2 q = i.q + 0.09 * sin(i.q.yx * float2(2.7, 2.1) + alea * float2(17.0, 29.0));
        q.x *= 1.0 + saturate(-q.y) * saturate(i.forme.z - 1.0) * 1.1;
        float d2 = dot(q, q);
        float d = sqrt(d2);
        // trop près de l'œil pour être nette : bord fondu, d'au moins un pixel et demi
        float bord = max(0.2, fwidth(d) * 1.5);
        float a = 1.0 - smoothstep(1.0 - bord, 1.0, d);

        // image renversée et rapetissée, plus étirée vers le bord
        float2 axe = i.forme.xy;
        float2 ecart = axe * q.y + float2(axe.y, -axe.x) * q.x;
        float2 vu = i.goutte.xy - ecart * _RueRefraction * (0.55 + 0.75 * d2);
        float3 c = LireSource(float2(vu.x / max(_RueAspect, 0.01), vu.y));

        // bord sombre, plus épais en haut ; la lumière se ramasse en bas de la goutte
        float ombre = smoothstep(0.45, 1.0, d) * (0.42 + 0.2 * ecart.y);
        c *= (1.0 - ombre) * (1.1 + 0.25 * saturate(-ecart.y));
        return float4(c, saturate(a * i.goutte.w));
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "Reduction"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment Reduire
            ENDHLSL
        }

        Pass
        {
            Name "Gouttes"
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            Cull Off

            HLSLPROGRAM
                #pragma vertex VertGouttes
                #pragma fragment Goutte
            ENDHLSL
        }
    }
    Fallback Off
}
