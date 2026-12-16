# Blighted Horizon — prototype de survie multijoueur « à la Rust »

Unity **6000.6.8f1** · **HDRP 17.6** · **Netcode for GameObjects 2.14** · **Input System 1.20** (`activeInputHandler: 1`, nouveau système seul) ·
Cinemachine 3.1 · uGUI/TextMeshPro · Unity Test Framework (dépendance déjà installée).
Scène unique : `Assets/BlightedHorizon/Scenes/Ile.unity` (scène de build 0). L'île est générée par code à partir d'une graine.

## Étape 0 — Audit de la base existante

### Conservé tel quel (propre et fonctionnel)
- **Réseau** : `NetBoot` (Host / Client / Solo par menu, adresse IP, graine), `NetGame` (RPC serveur), prefabs réseau
  `Joueur`, `Partie`, `Construction`, `ObjetPose`, `Animal`, `Infecte`, `Soldat`, `Monture`.
- **Joueur FPS** : `PlayerController` (marche, sprint, saut avec coyote time, accroupi, escalade, nage, chute), caméra 1re/3e personne,
  séparation `IsOwner` / joueurs distants, `GameInput` (clavier/souris + manette).
- **Vitals** : `PlayerStats` (santé, faim, soif, endurance, stress, infection, saignement, froid, régénération, mort, réapparition).
- **Monde** : `WorldGenerator*` (terrain, biomes, plages, forêts, villes, monuments, tunnels), `Harvest` (arbres, rochers, filons,
  soufre, barils, baies, champignons, chanvre ; réapparition temporisée), points faibles (`WeakSpot`), caisses (`LootCrate`, tables pondérées).
- **Craft & cuisson** : recettes, établis niveaux 1/2/3, fourneau, feu de camp (cuisson), recycleur, excavatrice.
- **Construction & raid** : `BuildingBlock` (fondation, mur, encadrement, fenêtre, sol/plafond, escalier sur grille), portes, cadenas,
  armoire à outils et autorisations, dégâts par type (`Raid`), explosifs, effondrement.
- **Combat & IA** : mêlée (combos, charge, bourrade), arcs/arbalète (projectiles), armes à feu (recul, dispersion, rechargement,
  tête ×), `Animal` (fuite/attaque), `Infected`, `Soldier` (gardes sur les zones de butin).
- **Persistance** : `SaveGame` (JSON, toutes les 60 s et à la fermeture).
- **Art** : modèles Kenney / Quaternius / faits dans Blender (`Outils/Blender`), rendu arcade.

### Adapté
- **Inventaire** : était modifié par le client → **autorité serveur** (`PlayerInventory` : opérations envoyées au serveur, validées sur
  son inventaire, état qui fait foi renvoyé au propriétaire ; prédiction locale ignorée si plus ancienne).
- **Récolte, caisses, conteneurs, pose, coûts** : le serveur donne/retire directement dans l'inventaire du joueur (plus de « remboursement » client).
- **Matériaux de construction** : 4 → 5 niveaux (ajout du **métal renforcé/HQM**), valeurs centralisées dans `BuildingRules`.
- **Sauvegarde** : format partagé `WorldSave` (testable), **tous** les survivants (inventaire + plans), code des serrures, wipe.
- **Apparition** : les nouveaux survivants apparaissent sur une **plage au hasard**.
- **Chanvre** : les « orties » existantes deviennent le chanvre sauvage (fibres → tissu).

### Ajouté
- Couche de données `ScriptableObject` + générateur Editor, tables de butin éditables branchées aux caisses et barils.
- Recherche de plans (table de recherche + ferraille) ; recettes d'atelier verrouillées sans plan.
- Serrure à code (4 chiffres, code gardé côté serveur).
- Fondation triangulaire.
- Entretien (`UpkeepSystem`) payé par le stock de l'armoire à outils, dégradation (`decay`) sans entretien.
- Humidité (pluie, nage) qui refroidit.
- Bouton admin **Wipe** (menu pause, hôte).
- Assemblage partagé testable `BlightedHorizon.Shared` et tests EditMode / PlayMode.

## Arborescence

```
Assets/BlightedHorizon/
  Scripts/
    Shared/            asmdef BlightedHorizon.Shared — logique pure et données (aucune dépendance réseau/HDRP)
      Data/            ItemDefinitionSO, RecipeDefinitionSO, LootTableSO, BuildingTierSO, GameDataSO + DataRegistry
      Rules/           InventoryOps, CraftRules, Research, BuildingRules (+ DmgKind)
      Save/            WorldSave (format JSON, écriture sûre, wipe)
      Items*.cs, Crafting.cs, Palette.cs   bases d'objets et de recettes (valeurs par défaut)
    Server/            systèmes exécutés seulement sur le serveur (UpkeepSystem)
    Client/            interface propre au client (CodePrompt)
    Net/, Building/, Items/, …   code existant (Assembly-CSharp), organisé par domaine
  Editor/              outils Editor (≙ Scripts/Editor) : RustPrototypeDataGenerator, règles d'import…
  ScriptableObjects/   assets générés : Items/, Recipes/, LootTables/, BuildingTiers/
  Resources/RustPrototype/GameData.asset   base racine chargée au démarrage
  Prefabs/             prefabs réseau existants
  Tests/EditMode, Tests/PlayMode           asmdefs de tests (référencent BlightedHorizon.Shared)
Outils/Blender/        scripts de génération des modèles et animaux
```

## Conventions
- Espace de noms `BlightedHorizon` ; commentaires et textes de jeu en français.
- Toute **valeur de jeu** vit dans les bases partagées et peut être surchargée par les `ScriptableObject` (régénérer avec
  `Tools/RustPrototype/Generate Default Data`). L'ordre des recettes est stable (la file de craft s'y réfère par indice).
- La logique testable va dans `Scripts/Shared` (pas de `NetworkBehaviour`, pas de singleton de scène).
- RPC : `[Rpc(SendTo.Server)]` pour les demandes, vérifier `p.Receive.SenderClientId` ; jamais de valeur « donnée par le client » sans contrôle.

## Autorité serveur / client
| Domaine | Serveur (fait foi) | Client |
|---|---|---|
| Inventaire joueur | applique et valide chaque opération (déplacement, coupe, jet, consommation, usure, craft, recherche, mort) ; publie l'état | prédit, envoie la demande, se recale sur l'état reçu |
| Butin, récolte, conteneurs | calcule les gains, les met directement dans l'inventaire | affiche |
| Craft | vérifie ressources, établi (distance serveur), plan ; tient la file | affiche le compte à rebours |
| Construction | pose, coût, amélioration, réparation, démolition, armoire, entretien, dégradation | aperçu (fantôme) |
| Serrures | cadenas, code (jamais envoyé aux clients), autorisations | saisie du code |
| Sauvegarde / wipe | écrit, charge, efface | — |
| Limites connues | les vitals (santé, faim…) et la détection des tirs sont simulés chez le propriétaire puis relayés au serveur ; les objets « annoncés » par le client (pêche, gains de jeux) passent par un débit plafonné côté serveur | |

## Checklist des modules
### Étape 0–2
- [x] Audit de l'existant
- [x] CLAUDE.md
- [x] ScriptableObject : ItemDefinitionSO, RecipeDefinitionSO, LootTableSO, BuildingTierSO (+ GameDataSO, DataRegistry)
- [x] Générateur Editor `Tools/RustPrototype/Generate Default Data`

### A — Réseau & joueur
- [x] Host / Server / Client (Netcode for GameObjects) via le menu
- [x] Apparition aléatoire sur une plage
- [x] Contrôleur FPS : marche, sprint, saut, accroupi, caméra FPS, `IsOwner` / distants

### B — Vitals & survie
- [x] Santé, faim, soif, froid, **humidité**, saignement, régénération
- [x] Mort → sac de butin réseau (vidé par le serveur), réapparition plage ou sac de couchage/lit lié

### C — Inventaire & conteneurs
- [x] 24 emplacements + barre rapide 6 + équipement 5
- [x] Validation serveur par RPC (déplacer, couper, transférer, jeter, consommer)
- [x] UI glisser-déposer, conteneurs réseau (coffres, fours, feux, sacs, armoire)

### D — Monde, récolte & butin
- [x] Arbres, filons, chanvre, barils, caisses (spawn serveur, respawn temporisé)
- [x] Outils, durabilité, points faibles (bonus)
- [x] Tables de butin pondérées éditables (baril, caisse, caisse militaire)

### E — Craft, cuisson & progression
- [x] File de craft validée et tenue par le serveur
- [x] Établis niveaux 1/2 (et 3)
- [x] Table de recherche + plans (ferraille)
- [x] Fours et feux de camp (combustible + transformation)

### F — Construction & raid
- [x] Grille : fondations carrées et **triangulaires**, murs, encadrements, portes, plafonds, escaliers
- [x] Serrure à code + cadenas
- [x] Amélioration au maillet (Paille → Bois → Pierre → Métal → **HQM**), coût payé par le serveur
- [x] Armoire à outils + autorisations
- [x] Entretien (upkeep) et dégradation (decay)
- [x] Dégâts structurels (explosifs, outils de raid)
- [ ] Murs posés sur les fondations triangulaires (le triangle sert de fondation d'appoint, sans emplacement de mur)

### G — Combat FPS & IA
- [x] Mêlée, arc (projectile), armes à feu (recul, dispersion, rechargement, tête)
- [x] Animaux (fuite/attaque), PNJ gardes sur zones de butin
- [ ] Validation serveur complète des tirs (aujourd'hui : dégâts calculés chez le tireur, appliqués par le serveur)

### H — Persistance & wipe
- [x] Sauvegarde périodique du monde (constructions, contenus, armoires, codes, sacs de couchage, survivants + plans)
- [x] Chargement au démarrage (et à la reconnexion d'un survivant)
- [x] Wipe admin (menu pause, hôte)

### Tests
- [x] EditMode : inventaire (ajout, coupe, débordement, transfert, usure), craft (validation, établi, plan, recherche),
      bâtiments (amélioration, destruction, entretien, dégradation), données (SO), sauvegarde/chargement/wipe
- [x] PlayMode : dégradation et entretien image par image, sauvegarde pendant la partie
