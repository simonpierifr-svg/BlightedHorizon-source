# Journal des versions — Blighted Horizon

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
