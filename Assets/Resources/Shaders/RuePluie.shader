Shader "BlightedHorizon/RuePluie"
{
    // Pluie de la rue de Harlow. Maillage figé : chaque quad est un trait (ou un voile lointain) dont la chute est calculée ici.
    // Sommets : POSITION = place au hasard dans la boîte (0-1), TEXCOORD0 = côté (-1..1), hauteur (0 bas, 1 haut), aléa, ordre d'apparition.
    // La boîte suit la vue mais les gouttes restent fixes dans le monde : on peut marcher et tourner sans les entraîner.
    Properties
    {
        _VoileMap ("Traits lointains (R fins, G épais)", 2D) = "black" {}
        _Boite ("Boîte (m), part vers l'avant", Vector) = (9, 7, 9, 0.33)
        _Trait ("Largeur (m), pose (s), largeur mini (pixels), fondu décor (m)", Vector) = (0.002, 0.016, 1.1, 0.1)
        _Distance ("Apparition début, fin, disparition début, fin (m)", Vector) = (0.3, 0.8, 5, 7)
        _Rendu ("Éclat, occlusion, opacité, plafond à l'écran", Vector) = (0.1, 0.1, 0.5, 1.2)
        _Voile ("Voile (0/1), largeur, hauteur, taille de la texture (m)", Vector) = (0, 6, 12, 5)
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    #pragma multi_compile_instancing

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"

    #define PERIODE 512.0
    #define LUMIERES 12

    TEXTURE2D(_VoileMap);
    SAMPLER(sampler_VoileMap);
    TEXTURE2D(_RuePluieToits);

    CBUFFER_START(UnityPerMaterial)
        float4 _VoileMap_ST;
        float4 _Boite;
        float4 _Trait;
        float4 _Distance;
        float4 _Rendu;
        float4 _Voile;
    CBUFFER_END

    // posés par PluieRue.cs
    float4 _RuePluieTemps;          // temps (0-512 s), densité 0-1, décalage du vent x, z (modulo 360 m)
    float4 _RuePluieVent;           // vent dans le monde (xyz), présence de la couche proche
    float4 _RuePluieVue;            // vitesse de la caméra (xyz), éclat général
    float4 _RuePluieAmbiance;       // lueur ambiante (nits)
    float4 _RuePluieRepere;         // centre x, z du plan, cos, sin du lacet
    float4 _RuePluieToitsBornes;    // x mini, z mini, 1/largeur, 1/profondeur (plan) ; tout à 0 = pas de carte
    float4 _RuePluieToitsTaille;    // cases en x, en z, altitude du centre, nombre de lumières
    float4 _RuePluieLumPos[LUMIERES];   // position (monde), 1/portée²
    float4 _RuePluieLumCoul[LUMIERES];  // couleur × candelas, décalage du cône
    float4 _RuePluieLumDir[LUMIERES];   // direction du cône, pente du cône

    struct Attributes
    {
        float3 graine : POSITION;
        float4 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 couleur : COLOR;     // lumière déjà exposée, opacité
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

    // altitude (monde) du premier obstacle vu du ciel ; très bas hors de la carte
    float Toit(float2 mondeXZ)
    {
        float2 d = mondeXZ - _RuePluieRepere.xy;
        float2 plan = float2(d.x * _RuePluieRepere.z - d.y * _RuePluieRepere.w, d.x * _RuePluieRepere.w + d.y * _RuePluieRepere.z);
        float2 u = (plan - _RuePluieToitsBornes.xy) * _RuePluieToitsBornes.zw;
        if (_RuePluieToitsBornes.z <= 0.0 || any(u < 0.0) || any(u >= 1.0))
            return -1e5;
        return LOAD_TEXTURE2D_LOD(_RuePluieToits, uint2(u * _RuePluieToitsTaille.xy), 0).r + _RuePluieToitsTaille.z;
    }

    // lumière renvoyée vers l'œil par une goutte : faible de face, forte quand la source est derrière elle
    float3 Eclairer(float3 rel, float3 vue)
    {
        float3 s = _RuePluieAmbiance.rgb;
        int n = min((int)_RuePluieToitsTaille.w, LUMIERES);
        for (int i = 0; i < n; i++)
        {
            float3 d = (_RuePluieLumPos[i].xyz - _WorldSpaceCameraPos.xyz) - rel;
            float d2 = max(dot(d, d), 1e-4);
            float f = saturate(1.0 - Sq(d2 * _RuePluieLumPos[i].w));
            float3 l = d * rsqrt(d2);
            float cone = saturate(-dot(l, _RuePluieLumDir[i].xyz) * _RuePluieLumDir[i].w + _RuePluieLumCoul[i].w);
            float avant = saturate(dot(l, vue));
            float phase = 0.3 + 2.4 * avant * avant * avant * avant;
            s += _RuePluieLumCoul[i].rgb * (f * f * cone * cone * phase * _Rendu.x / max(d2, 0.3));
        }
        return lerp(s, Luminance(s).xxx, 0.18); // l'eau renvoie aussi un peu de blanc
    }

    Varyings Vert(Attributes v)
    {
        Varyings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionCS = float4(0, 0, -1, 1); // rejeté : hors de l'écran
        o.couleur = 0;
        o.uv = 0;

        float alea = v.uv.z, ordre = v.uv.w, t = _RuePluieTemps.x;
        bool voile = _Voile.x > 0.5;
        float a = saturate((_RuePluieTemps.y * 1.1 - ordre) * 10.0) * _RuePluieVue.w;
        if (_Distance.x < 1.0)
            a *= _RuePluieVent.w; // couche proche : coupée sous abri
        if (a <= 0.0)
            return o;

        // chute : vitesse arrondie pour boucler sans saut à chaque période
        float chute = voile ? 0.0 : max(1.0, round(lerp(8.0, 10.0, alea) * PERIODE / _Boite.y)) * _Boite.y / PERIODE;
        float3 cam = _WorldSpaceCameraPos.xyz, face = GetViewForwardDir();
        float3 centre = face * _Boite.xyz * _Boite.w;
        float3 p = v.graine * _Boite.xyz;
        p.y -= chute * t;
        p.xz += _RuePluieTemps.zw;
        float3 q = frac((p - cam - centre) / _Boite.xyz + 0.5) - 0.5;
        float3 rel = centre + q * _Boite.xyz;

        // fondu aux bords de la boîte et selon la distance
        float3 b = abs(q) * 2.0;
        a *= 1.0 - smoothstep(0.8, 1.0, max(b.x, max(b.y, b.z)));
        float dist = max(length(rel), 0.05);
        a *= smoothstep(_Distance.x, _Distance.y, dist) * (1.0 - smoothstep(_Distance.z, _Distance.w, dist));
        if (a <= 0.0)
            return o;

        float3 vue = rel / dist;
        float pixel = 2.0 * max(dot(rel, face), 0.1) / max(abs(UNITY_MATRIX_P[1][1]) * _ScreenSize.y, 1.0);
        if (!voile)
        {
            float toit = Toit(rel.xz + cam.xz);
            // vitesse apparente : la goutte, le vent, et la course du joueur
            float3 vit = float3(_RuePluieVent.x, -chute, _RuePluieVent.z) - _RuePluieVue.xyz;
            float lg = length(vit);
            float3 axe = vit / lg;
            float demi = 0.5 * lg * _Trait.y * lerp(0.75, 1.25, ordre);
            if (rel.y + cam.y - demi * abs(axe.y) < toit)
                return o;
            float3 cote = cross(axe, vue);
            float lc = length(cote);
            cote = lc > 1e-3 ? cote / lc : normalize(cross(vue, float3(0.31, 0.2, 0.93)));
            float3 bout = cross(vue, cote); // vu dans l'axe, le trait reste un point rond
            bout *= dot(bout, axe) < 0.0 ? -1.0 : 1.0;
            // jamais plus fin qu'un pixel : on élargit et on éclaircit d'autant, sinon les traits scintillent
            float vrai = _Trait.x * lerp(0.6, 1.4, frac(alea * 7.13));
            float flou = 1.0 + 1.5 * saturate(1.0 - dist);
            float large = max(vrai * flou, pixel * _Trait.z);
            a *= vrai / large;
            float sens = 1.0 - v.uv.y * 2.0; // bas du trait = vers où tombe la goutte
            rel += axe * (demi * sens) + bout * (0.5 * large * sens) + cote * (0.5 * large * v.uv.x);
            o.uv = float4(v.uv.xy, 0, 0);
        }
        else
        {
            float3 droite = normalize(float3(vue.z, 0.0, -vue.x) + float3(1e-5, 0, 0));
            float h = (v.uv.y - 0.5) * _Voile.z;
            rel += droite * (v.uv.x * 0.5 * _Voile.y);
            rel.y += h;
            float3 abso = rel + cam;
            a *= saturate((abso.y - Toit(abso.xz)) * 0.8);
            a *= (1.0 - v.uv.x * v.uv.x) * smoothstep(0.0, 0.25, v.uv.y) * smoothstep(1.0, 0.75, v.uv.y);
            // rafales : la pluie passe par rideaux poussés par le vent
            float2 g = (abso.xz - _RuePluieTemps.zw) * (TWO_PI / 360.0);
            a *= saturate(0.62 + 0.38 * sin(g.x * 11.0 + sin(g.y * 7.0) * 1.7) * cos(g.y * 13.0 + 1.3));
            // le motif tombe : deux vitesses, toutes deux bouclées sur la période
            float pente = _RuePluieVent.x * droite.x + _RuePluieVent.z * droite.z;
            float x = (v.uv.x * 0.5 * _Voile.y - pente * h / 9.0) / _Voile.w + alea * 7.0;
            float y = abso.y / (_Voile.w * 2.0);
            float n1 = round(9.0 * PERIODE / (_Voile.w * 2.0)) / PERIODE, n2 = round(8.2 * PERIODE / (_Voile.w * 2.0)) / PERIODE;
            o.uv = float4(x, y + frac(n1 * t) + ordre * 3.0, x * 1.37 + 0.41, y * 1.21 + frac(n2 * t) + ordre * 5.0);
        }

        // luminance réelle, exposée, adoucie près du plafond en gardant la teinte
        float e = GetCurrentExposureMultiplier();
        if (!(isfinite(e) && e > 0.0))
            return o;
        float3 l = Eclairer(rel, normalize(rel)) * e;
        l /= 1.0 + max(l.r, max(l.g, l.b)) / _Rendu.w;

        o.positionCS = TransformWorldToHClip(rel);

        // brume entre l'œil et la goutte
        PositionInputs pi;
        ZERO_INITIALIZE(PositionInputs, pi);
        pi.positionNDC = saturate(ComputeNormalizedDeviceCoordinates(rel, UNITY_MATRIX_VP));
        pi.linearDepth = max(dot(rel, face), 0.05);
        pi.positionWS = rel;
        float3 bc, bo;
        EvaluateAtmosphericScattering(pi, -normalize(rel), bc, bo);
        l *= saturate(1.0 - bo);

        o.couleur = float4(l, a * _Rendu.z);
        return o;
    }

    Cibles Frag(Varyings i)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float a = i.couleur.a;
        if (_Voile.x > 0.5)
        {
            float r = SAMPLE_TEXTURE2D(_VoileMap, sampler_VoileMap, i.uv.xy).r;
            float g = SAMPLE_TEXTURE2D(_VoileMap, sampler_VoileMap, i.uv.zw).g;
            a *= r * 0.6 + g * 0.6;
        }
        else
        {
            float x = 1.0 - i.uv.x * i.uv.x;
            a *= x * x * smoothstep(0.0, 0.12, i.uv.y) * (1.0 - smoothstep(0.35, 1.0, i.uv.y));
        }
        float scene = LinearEyeDepth(LoadCameraDepth(uint2(i.positionCS.xy)), _ZBufferParams);
        a *= saturate((scene - i.positionCS.w) / max(_Trait.w, 1e-3));
        // lumière ajoutée, avec une très légère occlusion du fond
        float4 c = float4(i.couleur.rgb * a, saturate(a * _Rendu.y));
        Cibles o;
        o.couleur = any(!isfinite(c)) ? float4(0, 0, 0, 0) : c;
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
