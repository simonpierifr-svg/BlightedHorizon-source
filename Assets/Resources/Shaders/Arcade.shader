Shader "FullScreen/BlightedHorizon/Arcade"
{
    Properties
    {
        _Contour ("Force des contours", Range(0, 1)) = 0.85
        _Paliers ("Nombre de paliers de lumière", Range(2, 8)) = 4
        _Aplats ("Force des aplats", Range(0, 1)) = 0.45
        _Vivacite ("Vivacité des couleurs", Range(0, 1)) = 0.1
        _Distance ("Distance d'effacement des contours (m)", Float) = 140
    }

    HLSLINCLUDE

    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/NormalBuffer.hlsl"

    float _Contour;
    float _Paliers;
    float _Aplats;
    float _Vivacite;
    float _Distance;

    float EyeDepthAt(int2 p)
    {
        p = clamp(p, int2(0, 0), int2(_ScreenSize.xy) - 1);
        return LinearEyeDepth(LoadCameraDepth(p), _ZBufferParams);
    }

    float3 NormalAt(int2 p)
    {
        p = clamp(p, int2(0, 0), int2(_ScreenSize.xy) - 1);
        NormalData nd;
        DecodeFromNormalBuffer(p, nd);
        return nd.normalWS;
    }

    float4 FullScreenPass(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        int2 ps = int2(varyings.positionCS.xy);
        float rawDepth = LoadCameraDepth(ps);
        float3 col = CustomPassLoadCameraColor(varyings.positionCS.xy, 0);

        // ciel : pas de contours ni de paliers
        if (rawDepth <= 0.0)
            return float4(col, 1);

        float d = LinearEyeDepth(rawDepth, _ZBufferParams);

        // --- aplats : quantification douce de la luminance (en espace exposé)
        float expo = GetCurrentExposureMultiplier();
        float3 c = col * expo;
        float lum = max(Luminance(c), 1e-4);
        float steps = max(2.0, _Paliers);
        float q = lum * steps;
        float band = floor(q) + smoothstep(0.35, 0.65, frac(q));
        float lumQ = max(band / steps, 0.04);
        float3 cel = c * (lumQ / lum);
        c = lerp(c, cel, _Aplats * saturate(1.0 - d / (_Distance * 2.0)));

        // --- vivacité (saturation)
        float l2 = Luminance(c);
        c = lerp(l2.xxx, c, 1.0 + _Vivacite);

        // --- contours : profondeur + normales (croix de Roberts sur 1 px, élargie au loin)
        int r = d < 25.0 ? 1 : 1;
        float d1 = EyeDepthAt(ps + int2( r,  r));
        float d2 = EyeDepthAt(ps + int2(-r, -r));
        float d3 = EyeDepthAt(ps + int2( r, -r));
        float d4 = EyeDepthAt(ps + int2(-r,  r));
        float dz = (abs(d1 - d2) + abs(d3 - d4)) / max(d, 0.5);
        float edgeDepth = smoothstep(0.035, 0.09, dz);

        float3 n0 = NormalAt(ps);
        float3 n1 = NormalAt(ps + int2( r,  r));
        float3 n2 = NormalAt(ps + int2(-r, -r));
        float3 n3 = NormalAt(ps + int2( r, -r));
        float3 n4 = NormalAt(ps + int2(-r,  r));
        float dn = (1.0 - dot(n1, n2)) + (1.0 - dot(n3, n4));
        float edgeNormal = smoothstep(0.35, 0.8, dn);

        float fade = saturate(1.0 - d / max(_Distance, 1.0));
        float edge = saturate(max(edgeDepth, edgeNormal * 0.8)) * _Contour * fade;

        // contour coloré : teinte de la surface, très assombrie (plus « dessin animé » qu'un noir pur)
        float3 ink = c * 0.12 + float3(0.01, 0.008, 0.012);
        c = lerp(c, ink, edge);

        return float4(c / max(expo, 1e-6), 1);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Custom Pass 0"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
                #pragma fragment FullScreenPass
            ENDHLSL
        }
    }
    Fallback Off
}
