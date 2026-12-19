# Journal des versions — Blighted Horizon

## Herbe allégée et mains physiques (2026-12-19)
- Mesure A/B au village (ULTRA) : l'herbe faisait ≈ 40 M triangles sur 50 M par image, les arbres ≈ 12 700 appels de dessin, l'ombre du soleil peu.
- Herbe : version 135 triangles des touffes (au lieu de 359), distance ULTRA 93 m (au lieu de 110). Herbe 39,6 → 20,3 M triangles, image 50,4 → 29,3 M.
- Imposteurs d'arbres un peu plus tôt (seuil 0,08 → 0,1 de hauteur d'écran).
- `HandMotion` (Shared, 7 tests) : ressorts amortis pour l'inertie du regard et des déplacements, saut et atterrissage, pas en huit,
  respiration liée à l'endurance, poids par objet, sortie d'objet, rebond à l'impact et recul des armes.
- Captures : `-ab-rendu` (normal / sans herbe / sans ombres / sans arbres).

## Imposteurs d'arbres (2026-12-19)
- Mesure (ULTRA, biais de LOD 1,8) : les arbres de l'île étaient dessinés en pleine définition jusqu'à 1,4 km, soit 17 à 18 millions de triangles par image.
- `TreeImpostor` : au loin, chaque arbre devient deux panneaux croisés (couleur + relief + ombre interne), dessinés au lancement par un rastériseur logiciel à partir du maillage.
- Résultat mesuré : village 18,1 → 4,3 M triangles, forêt 17,3 → 6,2 M.
- Outils : F3 affiche appels de dessin, changements d'état et triangles ; captures `-diag-rendu` (inventaire et simulation des LOD) et `-qualite q:d`.
- GPU Resident Drawer essayé puis écarté : plantage natif au démarrage sur la machine de build.

## 4K + 60 i/s (2026-12-18)
- Mise à l'échelle : DLSS (NVIDIA RTX) en priorité, puis FSR 2, puis STP. Modules intégrés `com.unity.modules.nvidia` et `com.unity.modules.amd` ajoutés.
- Modes : NATIVE (DLAA), QUALITÉ 67 % (défaut), ÉQUILIBRÉE 58 %, PERFORMANCE 50 %. Biais de mip activé pour garder les textures nettes.
- Nouveau niveau de qualité ÉPIQUE 4K ; résolution max des ombres du soleil portée à 4096 (ULTRA était bridé à 2048).
- F3 : résolution de rendu, résolution de sortie et technique de mise à l'échelle.

## Versions antérieures
- Voir l'historique git et le README du dépôt de livraison.
