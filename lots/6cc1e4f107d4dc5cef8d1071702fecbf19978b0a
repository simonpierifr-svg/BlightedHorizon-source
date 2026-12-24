#ifndef BH_RUE_RIDES_INCLUDED
#define BH_RUE_RIDES_INCLUDED

// Rides de l'eau dans la rue de Harlow : ronds de gouttes, clapot du vent, ondes laissées par les pas.
// Autonome : aucune texture, aucun autre include. Longueurs en mètres, dans le plan de la rue (x, z).
//
//   float2 RueRides(planXZ, temps, force)   pente (dh/dx, dh/dz) de la surface, pas compris.
//                                           Normale dans le plan : normalize(float3(-pente.x, 1, -pente.y)).
//   float2 RuePas(planXZ, temps)            les ondes des pas seules (déjà ajoutées par RueRides).
//   float2 RueRidesEmpreinte(planXZ, temps, force, dx, dz, perdu)
//                                           même chose avec l'empreinte du pixel donnée par l'appelant ; « perdu » reçoit la
//                                           variance de pente trop fine pour le pixel, à ajouter à la rugosité (alpha² += perdu).
//
// Au loin, chaque onde s'efface selon SA direction par rapport à l'empreinte du pixel : pas de scintillement, et les fronts
// vus de côté restent visibles. L'empreinte vient des dérivées dans un fragment ; ailleurs (lancer de rayons, calcul, sommet)
// les dérivées n'existent pas et on prend RUE_RIDES_EMPREINTE. Dans un fragment, appeler hors d'un if qui varie par pixel.
//
// Le temps est enroulé sur 512 s et toutes les ondes bouclent sur cette durée. Si l'appelant enroule déjà _RueTemps,
// que ce soit sur un multiple de 512 s.

#define RUE_RIDES_PERIODE 512.0
#ifndef RUE_RIDES_EMPREINTE
#define RUE_RIDES_EMPREINTE 0.006
#endif
#define RUE_RIDES_FILTRE 0.2        // onde à la limite de Nyquist : il en reste 14 %
#define RUE_RIDES_PENTE_MAX 0.28    // plafond doux de la pente totale
#define RUE_RIDES_TAU 6.2831853

#define RUE_PAS_DUREE 1.7           // secondes ; même valeur dans RidesFlaques.cs
#define RUE_PAS_RAYON 0.8
#define RUE_PAS_LAMBDA 0.085
#define RUE_PAS_PENTE 0.26

// Ondes des pas : x, z, instant de départ (même horloge que _RueTemps), force (0 = libre).
float4 _RueOndes[8];

uint3 RueRidesHachage(uint3 v)
{
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return v;
}

// Train de 2 à 3 fronts derrière un rayon « front ». d : vecteur depuis le centre. Pente en direction de d.
float2 RueRidesAnneau(float2 d, float front, float lambda, float pente, float2 ex, float2 ey, inout float perdu)
{
    float r = length(d);
    float s = 1.0 + (r - front) / (2.6 * lambda);
    if (s <= 0.0 || s >= 1.0 || r < 1e-5)
        return float2(0.0, 0.0);
    float2 n = d / r;
    float k = RUE_RIDES_TAU / lambda;
    float v = pente * 6.75 * s * s * (1.0 - s) * saturate(r / (0.4 * lambda)) * sin(k * (front - r));
    float a = k * dot(n, ex);
    float b = k * dot(n, ey);
    float f = exp(-RUE_RIDES_FILTRE * (a * a + b * b));
    perdu += v * v * (1.0 - f * f);
    return n * (v * f);
}

// Une couche d'impacts : une goutte par cellule et par cycle, au hasard dans la cellule. Le rayon final vaut une
// demi-cellule, donc les 2 x 2 cellules voisines suffisent. rot : cosinus et sinus de l'orientation de la grille.
float2 RueRidesCouche(float2 p, float2 dx, float2 dz, float tn, float force, float taille, float cycles, float lambda, float pente,
                      float2 rot, uint graine, inout float perdu)
{
    float2 q = float2(rot.x * p.x + rot.y * p.y, rot.x * p.y - rot.y * p.x);
    float2 ex = float2(rot.x * dx.x + rot.y * dx.y, rot.x * dx.y - rot.y * dx.x);
    float2 ey = float2(rot.x * dz.x + rot.y * dz.y, rot.x * dz.y - rot.y * dz.x);
    float2 coin = floor(q / taille - 0.5);
    float2 somme = float2(0.0, 0.0);
    for (int i = 0; i < 4; i++)
    {
        float2 cellule = coin + float2(i & 1, i >> 1);
        uint3 h = RueRidesHachage(uint3((uint)(int)cellule.x, (uint)(int)cellule.y, graine));
        float tau = tn * cycles + (h.x >> 8u) * (1.0 / 16777216.0);
        float tour = floor(tau);
        float age = saturate((tau - tour) / 0.85);
        // Le numéro du tour choisit la goutte ; il reboucle avec le temps, sans saut.
        uint3 g = RueRidesHachage(uint3(h.x + (uint)(tour >= cycles ? tour - cycles : tour), h.y, h.z));
        float3 a = float3(g >> 8u) * (1.0 / 16777216.0);
        // La force de la pluie règle le nombre de gouttes ; la même valeur donne leur grosseur.
        float grosseur = saturate((force - a.z) * 6.0) * (0.45 + 0.55 * frac(a.z * 13.0));
        float reste = 1.0 - age;
        somme += RueRidesAnneau(q - (cellule + a.xy) * taille, 0.5 * taille * age, lambda * (0.7 + 0.6 * age),
                                pente * grosseur * reste * reste, ex, ey, perdu);
    }
    return float2(rot.x * somme.x - rot.y * somme.y, rot.y * somme.x + rot.x * somme.y);
}

// Clapot : huit petites ondes autour du vent de la rue (RueContexte.Vent), de 9 à 70 cm, qui se renforcent par plaques.
float2 RueRidesClapot(float2 p, float2 dx, float2 dz, float tn, inout float perdu)
{
    const float4 kx1 = float4(8.41, 6.20, 17.66, 16.91);
    const float4 kz1 = float4(-3.23, -11.65, 4.40, -16.91);
    const float4 n1 = float4(391.0, 463.0, 578.0, 661.0);      // cycles par période
    const float4 a1 = float4(0.0070, 0.0062, 0.0062, 0.0054);
    const float4 kx2 = float4(26.00, 10.85, 51.87, 63.89);
    const float4 kz2 = float4(16.88, -40.51, -29.95, -2.23);
    const float4 n2 = float4(787.0, 911.0, 1181.0, 1297.0);
    const float4 a2 = float4(0.0050, 0.0044, 0.0036, 0.0030);

    // Lente déformation : casse l'alignement des crêtes et la répétition.
    float2 w = float2(sin(p.x * 0.83 + p.y * 1.37 + RUE_RIDES_TAU * frac(tn * 23.0)), sin(p.y * 1.13 - p.x * 1.61 + RUE_RIDES_TAU * frac(tn * 31.0)));
    float plaques = 1.0 + 0.45 * sin(p.x * 0.47 - p.y * 0.91 - RUE_RIDES_TAU * frac(tn * 41.0) + w.x) + 0.25 * w.y;

    float4 ph1 = kx1 * p.x + kz1 * p.y - RUE_RIDES_TAU * frac(n1 * tn) + float4(1.9, -1.4, 2.3, -2.6) * w.x + float4(0.8, 1.7, -1.5, 1.2) * w.y;
    float4 ph2 = kx2 * p.x + kz2 * p.y - RUE_RIDES_TAU * frac(n2 * tn) + float4(-2.9, 2.2, 3.1, -3.4) * w.x + float4(2.1, -2.7, 1.9, 2.8) * w.y;
    float4 ax = kx1 * dx.x + kz1 * dx.y, ay = kx1 * dz.x + kz1 * dz.y;
    float4 bx = kx2 * dx.x + kz2 * dx.y, by = kx2 * dz.x + kz2 * dz.y;
    float4 f1 = exp(-RUE_RIDES_FILTRE * (ax * ax + ay * ay));
    float4 f2 = exp(-RUE_RIDES_FILTRE * (bx * bx + by * by));
    float4 v1 = a1 * plaques, v2 = a2 * plaques;
    perdu += 0.5 * (dot(v1 * v1, 1.0 - f1 * f1) + dot(v2 * v2, 1.0 - f2 * f2));
    v1 *= f1 * cos(ph1);
    v2 *= f2 * cos(ph2);
    // Pente = direction de l'onde x amplitude ; (kx, kz) ramenés à une longueur de 1.
    v1 *= rsqrt(kx1 * kx1 + kz1 * kz1);
    v2 *= rsqrt(kx2 * kx2 + kz2 * kz2);
    return float2(dot(v1, kx1) + dot(v2, kx2), dot(v1, kz1) + dot(v2, kz2));
}

// Ondes des pas, avec l'empreinte du pixel.
float2 RuePasEmpreinte(float2 planXZ, float temps, float2 dx, float2 dz, inout float perdu)
{
    float2 somme = float2(0.0, 0.0);
    for (int i = 0; i < 8; i++)
    {
        float4 o = _RueOndes[i];
        float2 d = planXZ - o.xy;
        if (o.w <= 0.0 || dot(d, d) >= RUE_PAS_RAYON * RUE_PAS_RAYON)
            continue;
        float age = frac((temps - o.z) / RUE_RIDES_PERIODE) * (RUE_RIDES_PERIODE / RUE_PAS_DUREE);
        if (age >= 1.0)
            continue;
        float reste = 1.0 - age;
        // Le front part du bord de la semelle et ralentit un peu.
        float front = lerp(0.07, RUE_PAS_RAYON, age * (1.25 - 0.25 * age));
        somme += RueRidesAnneau(d, front, RUE_PAS_LAMBDA * (0.65 + 0.7 * age), RUE_PAS_PENTE * o.w * reste * reste, dx, dz, perdu);
    }
    return somme;
}

float2 RueRidesEmpreinte(float2 planXZ, float temps, float force, float2 dx, float2 dz, out float perdu)
{
    perdu = 0.0;
    float tn = frac(temps / RUE_RIDES_PERIODE);
    float2 s = RueRidesClapot(planXZ, dx, dz, tn, perdu) * (0.55 + 0.45 * saturate(force));
    if (force > 0.0)
    {
        //                                              cellule  cycles  lambda  pente  orientation            graine
        s += RueRidesCouche(planXZ, dx, dz, tn, force, 0.17,  1249.0, 0.017,  0.22,  float2(0.9394, 0.3429),  11u, perdu);
        s += RueRidesCouche(planXZ, dx, dz, tn, force, 0.29,   797.0, 0.026,  0.32,  float2(0.4536, 0.8912),  47u, perdu);
        s += RueRidesCouche(planXZ, dx, dz, tn, force, 0.51,   431.0, 0.038,  0.42,  float2(-0.4161, 0.9093), 83u, perdu);
    }
    s += RuePasEmpreinte(planXZ, temps, dx, dz, perdu);
    return s * rsqrt(1.0 + dot(s, s) / (RUE_RIDES_PENTE_MAX * RUE_RIDES_PENTE_MAX));
}

float2 RuePas(float2 planXZ, float temps)
{
    float perdu = 0.0;
#if defined(SHADER_STAGE_FRAGMENT)
    return RuePasEmpreinte(planXZ, temps, ddx(planXZ), ddy(planXZ), perdu);
#else
    return RuePasEmpreinte(planXZ, temps, float2(RUE_RIDES_EMPREINTE, 0.0), float2(0.0, RUE_RIDES_EMPREINTE), perdu);
#endif
}

float2 RueRides(float2 planXZ, float temps, float force)
{
    float perdu;
#if defined(SHADER_STAGE_FRAGMENT)
    return RueRidesEmpreinte(planXZ, temps, force, ddx(planXZ), ddy(planXZ), perdu);
#else
    return RueRidesEmpreinte(planXZ, temps, force, float2(RUE_RIDES_EMPREINTE, 0.0), float2(0.0, RUE_RIDES_EMPREINTE), perdu);
#endif
}

#endif
