# Simulation de saisons

Fait tourner une carrière complète jour par jour **sans Unity** et résume l'état du monde
à chaque saison : trésorerie du club, taille et force des effectifs, salaires, transferts de l'IA.

```
cd tools/SeasonSim
dotnet run -c Release -- 3            # 3 saisons avec Marseille (id 176), matchs du club tirés au sort
dotnet run -c Release -- 2 176 --engine   # matchs du club joués par le vrai moteur (~1,3 s/match)
dotnet run -c Release -- 6 176 --world    # personne ne dirige : l'IA gère tous les clubs
```

Le club est géré « passivement » : aucune prolongation, aucun recrutement. C'est ce qui a révélé
le blocage corrigé par `SquadSafetyNet` (contrats tous expirés → plus de onze → impossible de
jouer ou d'avancer). Compter ~1 minute par saison.

Options de diagnostic :

- La base initiale contient uniquement le catalogue importé. `--legacy-generated` réactive
  l'ancienne extension fictive de la 0.61 pour les diagnostics de compatibilité seulement.

- `pwsh -File tools/SeasonSim/Test-FreeAgentReport.ps1` (depuis la racine) vérifie,
  sans simuler de saison, que le résumé des joueurs libres correspond au tableau
  détaillé du monde initialisé. `-Dotnet chemin/vers/dotnet` permet un SDK local.
- `--report` ajoute les indicateurs de l'IA des clubs, saison par saison : tailles d'effectif (avec et
  sans les partants annoncés), âges, notes, salaires/recettes, dettes, transferts, joueurs générés et
  libres, champions, survie des promus, progression de la note par âge, plus gros effectifs.
  Exemple : `dotnet run -c Release -- 10 176 --world --report --worldseed 77` (~5 min).
- `--worldseed N` change la graine des tirages du monde (résultats, jeunes générés).
- Avec `--report`, la variable d'environnement `SEASONSIM_DIAG=1` liste joueur par joueur les deux plus gros effectifs.
- `--dump fichier` écrit transferts IA et état de chaque joueur : deux versions du Core doivent
  produire des fichiers identiques après une optimisation « sans effet » (`cmp`).
- `--savesize` mesure la sauvegarde au format `JsonUtility` (via `tools/CoreTests/UnityShim.cs`).
- `--savecheck` écrit la carrière dans l'ancien format et dans le format compact, recharge les deux
  et vérifie qu'ils donnent exactement la même carrière et les mêmes joueurs ; affiche tailles et temps.
  Avec `--world`, poursuit ensuite sept journées dans les deux sauvegardes, vérifie leur identité
  et refuse tout joueur attribué à un club inexistant après traitement des contrats/prêts.
- `--injuries` affiche par saison les blessures ouvertes au club géré (cas, graves, durée moyenne) et la fragilité moyenne de l'effectif ; `SEASONSIM_NO_PRONENESS=1` neutralise `injuryProneness` pour comparer (même graine).
- `--national` : le club dirige aussi la sélection de sa nationalité la plus représentée (matchs simulés ; `--nationalengine` les joue au moteur) et ajoute un rapport des tournois d'été : vainqueurs, joueurs absents puis au repos, condition du club géré, Elo.
- `--demands promise|explain|refuse|ignore` : répond toujours de la même façon aux demandes des joueurs (place de titulaire, prolongation, départ) et affiche demandes, promesses tenues ou rompues, parole du manager, demandes de départ, cohésion et moral.
- `--challenge <id>` : lance un défi (`Challenges.All`) avec le club que le défi impose dans le championnat du club donné ; pour `finance` et `wages`, vend les gros salaires hors des 14 meilleurs, accepte les offres, rembourse la dette, puis affiche le bilan du défi.
- `--group` (avec `--manager`) : groupe de clubs. Rachète dès que le conseil l'accepte, place trois jeunes par saison, fait un transfert interne par saison et affiche le bilan de chaque club détenu ; `--group-flip` revend en fin de saison (coût d'un aller-retour).
