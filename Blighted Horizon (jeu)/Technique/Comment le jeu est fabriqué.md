---
tags: [technique]
---
# Comment le jeu est fabriqué

| Élément | Choix |
|---|---|
| Moteur | Unity 6000.6.8f1, rendu HDRP 17.6 |
| Réseau | Netcode for GameObjects 2.14 |
| Scène | une seule, `Assets/BlightedHorizon/Scenes/Ile.unity` ; l'île est construite par le code |
| Cible | 60 images par seconde sur RTX 5060 portable (8 Go), DLSS Qualité |

## Où trouver quoi
- `Assets/BlightedHorizon/Scripts` : tout le code. Lieux : `Lieux.cs`, `Lieux2.cs`, `Ouvrages.cs`, `Chantiers.cs`.
- `Assets/Resources` : modèles, textures, sons, histoire (`Histoire/histoire.json`).
- `Outils/Blender` : scripts qui fabriquent les modèles (`modeles_forge.py`, `kit2.py`, `animaux2.py`, `visages/`).

## Règles apprises en route
- Les ralentissements venaient de la mémoire de la carte graphique pleine : ne pas l'alourdir.
- Un maillage créé par le code doit appeler `RecalculateUVDistributionMetrics()`, sinon ses textures restent floues de près.
- Toute image ou tout modèle ajouté doit être libre (CC0 ou CC BY 4.0) et noté dans les [[Crédits]].

## Sauvegardes
`AppData\LocalLow\DefaultCompany\BlightedHorizon\Saves`. L'ancienne partie est copiée avant toute mise à jour.
