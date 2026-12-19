# Journal des versions — Blighted Horizon

## Prises en main des armes longues (2026-12-19)
- Fusils, fusil à pompe, fusil d'assaut, pistolet-mitrailleur, arbalète, fusil artisanal : main droite à la poignée (30 % de la longueur depuis la crosse), main gauche sous le garde-main (45 %) ; hauteur de chaque prise mesurée sur la section du maillage (maillages des armes rendus lisibles).
- Visée : crosse à l'épaule, poignée au moins 13 cm sous l'œil, coude droit écarté vers l'extérieur et coude gauche vers le bas (`HandGrip.Hold` accepte une direction de coude) ; sans cela l'avant-bras droit passait devant l'œil.
- Main gauche lâchée pendant le rechargement, comme au pistolet. L'arc garde l'ancien placement.
- Captures : option `-viser` (arme tenue en visée).

## Vraies prises en main (2026-12-19)
- `HandGrip` (Shared, 2 tests) : cinématique inverse à deux os épaule → coude → poignet (plan du coude repris de l'animation, moitié de la torsion dans l'avant-bras), orientation de la main pour que le « tunnel » du poing suive l'axe de l'objet, doigts refermés entre la main ouverte et le poing selon la taille de l'objet.
- La pose du prefab était déjà le poing de l'animation de repos : la main ouverte est reconstruite depuis les matrices de liaison du maillage (doigts tendus, 72° d'écart par phalange).
- `ViewModel` : l'objet est placé devant la caméra et la main vient le saisir. Manches (hachette, pioche, couteaux, batte, torche…) : axe réel du manche mesuré sur le maillage (la tête décalait la boîte englobante de 4 cm). Petits cylindres et objets ronds (caillou, nourriture, soins) : tenus dans la paume, doigts autour. Pistolet et revolver : main droite sur la crosse, index le long du pontet, main gauche autour de la droite, lâchée pendant le rechargement ; en visée l'arme reste à bout de bras.
- Les mouvements de l'animation (sortie, marche, course, rechargement) déplacent l'objet tenu ; garde contre la relecture de la sortie de l'IK quand l'animation ne réécrit pas l'os.
- Maillages des objets à manche lisibles (Read/Write) pour la mesure.
- Armes longues et arc : ancien placement conservé pour l'instant.

## Mains réalistes (2026-12-19)
- Diagnostic hors moteur (rendu logiciel du maillage animé) : l'animation de repos tendait les poings dans l'axe du regard, on ne voyait que le dos du gant en raccourci.
- `ViewModel.ApplyHandPose` : après l'animation, roulis de 40° des poings autour de l'axe index→auriculaire (le manche reste dans la paume, dos de la main et doigts tournés vers l'œil), pouces allongés sur les armes à feu ; transition en 0,25 s ; garde contre le cumul si l'animation ne réécrit pas l'os.
- Bras rapprochés et remontés pour les objets à une main et les mains nues.
- Maillage : doigts affinés de 18 % (mise à l'échelle par os dans la pose de liaison, pondérée par les poids de peau).
- Textures : mitaines en cuir sombre usé (ambientCG Leather032), peau avec pores et saleté, manches en toile fine (Fabric066 ×8, sans le damier).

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
