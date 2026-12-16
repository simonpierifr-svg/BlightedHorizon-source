#ifndef BH_VENT_INCLUDED
#define BH_VENT_INCLUDED

// Vent sur la végétation (herbe, buissons, arbres).
// L'objet entier se balance selon sa hauteur (le pied reste fixe) et les feuilles frémissent.
// Paramètres du matériau (unités de l'objet) : _VentForce amplitude en haut, _VentHauteur hauteur de l'objet,
// _VentBase hauteur de l'origine au-dessus du pied, _VentFlutter frémissement.
// Global : _VentGlobal.xy direction (normalisée), .z force (0 = pas de vent), .w rafales.

#define HAVE_MESH_MODIFICATION

float4 _VentGlobal;

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float force = _VentGlobal.z;
    if (force <= 0.0 || (_VentForce <= 0.0 && _VentFlutter <= 0.0))
        return input;

    float4x4 m = GetObjectToWorldMatrix();
    float s = max(length(float3(m._m01, m._m11, m._m21)), 1e-4);
    float3 originRWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    float3 posRWS = TransformObjectToWorld(input.positionOS);
    float3 originAWS = GetAbsolutePositionWS(originRWS);
    float3 posAWS = GetAbsolutePositionWS(posRWS);

    float h = (posRWS.y - originRWS.y) + _VentBase * s;
    float w = saturate(h / max(_VentHauteur * s, 1e-3));
    w *= w;

    float t = timeParameters.x;
    float ph = dot(originAWS.xz, float2(0.071, 0.053));
    float rafale = 1.0 + _VentGlobal.w * (0.5 + 0.5 * sin(t * 0.43 + dot(originAWS.xz, float2(0.013, 0.009))))
                               * (0.5 + 0.5 * sin(t * 0.21 + 1.7));
    float balance = 0.45 + 0.4 * sin(t * 1.35 + ph) + 0.15 * sin(t * 3.1 + ph * 2.3);
    float amp = _VentForce * s * force * rafale * balance * w;
    float3 off = float3(_VentGlobal.x, 0.0, _VentGlobal.y) * amp;

    float fr = sin(t * 7.3 + dot(posAWS, float3(1.9, 2.7, 1.3))) * _VentFlutter * s * force * rafale * w;
    off += float3(0.35 * fr, fr, 0.35 * fr);

    input.positionOS += TransformWorldToObjectDir(off, false);
    return input;
}

#endif
