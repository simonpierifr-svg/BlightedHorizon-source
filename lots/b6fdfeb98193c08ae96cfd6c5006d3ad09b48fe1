#ifndef BH_RUE_MUR_INCLUDED
#define BH_RUE_MUR_INCLUDED

// Façades sous la pluie : filets d'eau sinueux, bas de mur trempé, dessous de rebords humides, film d'eau sur le dessus des saillies.
// Aucune texture. Coût : 2 couches de filets (un tirage et 3 sinus chacune) et 3 bruits à une octave.
//   planPos        position en coordonnées du plan (x le long de la rue, z vers la mairie, mètres)
//   planNormale    normale GÉOMÉTRIQUE de la face, dans le même repère (sans la carte de relief)
//   temps          secondes (_RueTemps) ; eau 0 = mur sec, rien ne change ; 1 = averse installée
//   couleur        albédo ; rugositeLisse = lissé perceptuel de HDRP (1 = miroir) ; normaleMonde = normale finale, repère du monde
// Hauteur : planPos.y est l'altitude du monde (RueMouilleeData.hlsl) ; _RueMurSol.x, posé une fois par MursMouilles.cs, est celle du pied des murs.

// Stores et auvents (x du centre, demi-largeur, z de la façade, hauteur du dessous), posés aussi par MursMouilles.cs : le mur y reste sec.

float4 _RueMurSol;
#define RUE_MUR_ABRIS 8
float4 _RueMurAbris[RUE_MUR_ABRIS];

#define RUE_MUR_REBORD 3.42   // dessous du premier bandeau, au-dessus du pied du mur
#define RUE_MUR_ETAGE 3.3     // écart entre deux bandeaux

float RueMurHash1(float2 p)
{
    float3 a = frac(p.xyx * 0.1031);
    a += dot(a, a.yzx + 33.33);
    return frac((a.x + a.y) * a.z);
}

float4 RueMurHash4(float2 p)
{
    float4 a = frac(p.xyxy * float4(0.1031, 0.1030, 0.0973, 0.1099));
    a += dot(a, a.wzxy + 33.33);
    return frac((a.xxyz + a.yzzw) * a.zywx);
}

float RueMurBruit(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(RueMurHash1(i), RueMurHash1(i + float2(1.0, 0.0)), f.x);
    float b = lerp(RueMurHash1(i + float2(0.0, 1.0)), RueMurHash1(i + float2(1.0, 1.0)), f.x);
    return lerp(a, b, f.y);
}

// Une couche de filets. u : abscisse le long du mur, h : hauteur ; pasU, pasH : taille d'un pixel sur le mur, en mètres.
// Rend x = couverture (0-1), y = pente de l'eau selon u, z = trace humide autour du filet.
float3 RueMurFilets(float u, float h, float temps, float largeur, float rayon, float part, float graine, float pasU, float pasH)
{
    float id = floor(u / largeur);
    float4 a = RueMurHash4(float2(id, graine));
    float x = u - id * largeur;

    // chemin sinueux, toujours à l'intérieur de sa colonne : une seule colonne à évaluer
    float c = largeur * (0.5 + 0.22 * (a.y - 0.5)
        + 0.13 * sin(h * (0.9 + 1.2 * a.z) + a.w * 6.283)
        + 0.05 * sin(h * (3.7 + 2.6 * a.y) + a.z * 6.283)
        + 0.02 * sin(h * (11.0 + 5.0 * a.w) + a.x * 40.0));

    // paquets d'eau qui descendent : tête nette en bas, traîne au-dessus
    float p = frac(h * (0.27 + 0.2 * a.y) + temps * (0.16 + 0.2 * a.z) + a.w);
    float vif = smoothstep(0.0, 0.05, p) * (1.0 - p) * (1.0 - p);
    vif = lerp(vif, 0.3, saturate(pasH * 5.0));

    // un filet plus fin qu'un pixel est élargi et affaibli d'autant : pas de scintillement
    float r = rayon * (0.65 + 1.1 * vif) * (0.7 + 0.6 * a.z);
    float rp = max(r, pasU * 0.9);
    float serre = r / rp;
    float d = (x - c) / rp;
    float k = saturate(1.0 - d * d);
    float present = step(a.x, part) * (0.45 + 0.55 * a.y + 0.4 * vif);

    // au loin, remplacé par sa valeur moyenne
    float pres = 1.0 - smoothstep(0.12, 0.4, pasU / largeur);
    float couverture = saturate(lerp(part * 0.85 * r / largeur, present * k * serre, pres));
    float pente = -1.3 * k * d * present * serre * serre * pres;
    float larg = rayon * 6.5 + pasU;
    float hd = saturate(1.0 - abs(x - c) / larg);
    float trace = present * hd * hd * (3.0 - 2.0 * hd) * pres * saturate(rayon * 6.5 / larg + 0.2);
    return float3(couverture, pente, trace);
}

void RueMur(float3 planPos, float3 planNormale, float temps, float eau, inout float3 couleur, inout float rugositeLisse, inout float3 normaleMonde)
{
    eau = saturate(eau);
    if (eau <= 0.001)
        return;

    float h = planPos.y - _RueMurSol.x;
    // sous un store ou un auvent, seul le pied du mur prend les éclaboussures
    float sec = 0.0;
    for (int i = 0; i < RUE_MUR_ABRIS; i++)
    {
        float4 b = _RueMurAbris[i];
        sec = max(sec, saturate((b.y - abs(planPos.x - b.x)) * 3.0) * saturate((b.w - h) * 4.0) * step(abs(planPos.z - b.z), 0.7));
    }
    eau *= 1.0 - sec * lerp(0.4, 0.95, saturate(h * 2.0));

    float vertical = 1.0 - smoothstep(0.35, 0.75, abs(planNormale.y));
    float dessus = smoothstep(0.35, 0.75, planNormale.y);
    float dessous = smoothstep(0.35, 0.75, -planNormale.y);

    // abscisse le long du mur, dans le sens de cross(haut, normale)
    float2 axe = abs(planNormale.z) >= abs(planNormale.x)
        ? float2(planNormale.z >= 0.0 ? 1.0 : -1.0, 0.0)
        : float2(0.0, planNormale.x >= 0.0 ? -1.0 : 1.0);
    float u = dot(planPos.xz, axe);

#if defined(SHADER_STAGE_RAY_TRACING) || defined(SHADER_STAGE_COMPUTE)
    float pasU = 0.03, pasH = 0.03;
#else
    float3 px = ddx(planPos), py = ddy(planPos);
    float pasU = abs(dot(px.xz, axe)) + abs(dot(py.xz, axe));
    float pasH = abs(px.y) + abs(py.y);
#endif

    // grandes zones plus ou moins mouillées, étirées vers le bas ; le vent plaque la pluie sur les murs tournés vers +z et -x
    float zone = RueMurBruit(float2(u * 0.55 + 7.3, h * 0.17 + axe.x * 5.0));
    float expose = 0.9 + 0.15 * dot(planNormale, float3(-0.91, 0.0, 0.41));

    // pied du mur éclaboussé, limite irrégulière
    float limite = 0.22 + 0.6 * RueMurBruit(float2(u * 1.9, 3.7));
    float pied = 1.0 - smoothstep(limite * 0.45, limite * 1.7, h);

    // sous chaque bandeau et chaque corniche, le mur reste gorgé d'eau puis s'égoutte
    float e = (h - RUE_MUR_REBORD) / RUE_MUR_ETAGE;
    float dl = max(0.0, (max(ceil(e), 0.0) - e) * RUE_MUR_ETAGE);
    float rebord = exp(-dl * lerp(5.0, 1.1, RueMurBruit(float2(u * 3.1, floor(max(ceil(e), 0.0)) + 11.5))));

    float trempe = saturate((0.2 + 0.7 * zone * zone * (3.0 - 2.0 * zone)) * expose + 0.75 * pied + 0.5 * rebord);
    trempe = eau * lerp(0.85, trempe, vertical);

    // filets : seulement sur les faces verticales, et quand il y a assez d'eau
    float3 filets = float3(0.0, 0.0, 0.0);
    float debit = vertical * smoothstep(0.3, 0.75, eau);
    if (debit > 0.001)
    {
        float3 f1 = RueMurFilets(u, h, temps, 0.43, 0.0130, 0.42, 17.0, pasU, pasH);
        float3 f2 = RueMurFilets(u, h, temps * 0.7, 0.16, 0.0055, 0.28, 53.0, pasU, pasH);
        float abondance = saturate(0.25 + 0.9 * zone + 0.4 * rebord) * expose;
        filets = (f1 + f2 * 0.8) * debit * abondance;
    }
    float cours = saturate(filets.x);
    trempe = saturate(trempe + 0.55 * filets.z * eau);

    // enduit et brique boivent l'eau : ils foncent nettement mais ne se laquent pas ; seule l'eau qui court brille
    couleur *= lerp(1.0, 0.45, trempe) * (1.0 - 0.22 * cours) * (1.0 - 0.25 * dessous * eau);
    float film = lerp(0.4, 0.58, max(dessus, saturate(pied + rebord * 0.7)));
    rugositeLisse = lerp(rugositeLisse, max(rugositeLisse, film), trempe);
    rugositeLisse = lerp(rugositeLisse, max(rugositeLisse, 0.84), cours);

    // relief de l'eau, le long du mur
    float2 t = float2(normaleMonde.z, -normaleMonde.x);
    float lt = dot(t, t);
    if (lt > 0.01)
    {
        t *= rsqrt(lt);
        normaleMonde = normalize(normaleMonde - float3(t.x, 0.0, t.y) * filets.y * 0.7);
    }
}

#endif
