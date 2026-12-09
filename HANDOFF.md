# HANDOFF — Touchline
Lire AGENTS.md. Une tâche/branche/PR ; une Unity locale OU CI, aucun Assets modifié pendant compilation/test/capture/build. Aucun nouvel agent. Préserver sauvegardes/APK/pack privé. Ne jamais imprimer database.json (132Mo).

## Demande / état
Six chantiers : caméra, IA/tactique, équilibre multi-graines, contacts/clips adaptés, U19 réels, 196échecs puis consolidation main. Aucun joueur fictif initial. Automation PAUSED. Quota69% utilisé ; réserver livraison à95%. Main non fusionnée, PR146–178 empilées draft. APK0.71 préservée ; APK0.72 publiée.
PR178/11c6867 publiée, branche fix/captured-locomotion-context. Branche de diagnostic fix/distant-keeper-contact sans correction retenue.

## Dernier lot validé
Mecanim court-circuitait ContextBody : port des effets accélération/freinage vers torse anatomique et vigilance gardien vers bassin/bras, appuis capturés conservés. Contexte gardien requis, poses spécialisées inchangées. Trois nouveaux tests30/60/120Hz : torse réactif, pieds<3mm du témoin, pause stable, acteur inchangé. Ciblés44/44 ; globale2628/2661,33anciens/0nouveau (.validation/captured-locomotion-context-global.xml). 163/196 initiaux résolus, dont corrections de fixtures, pas163bugs de jeu. Core1052/1052 inchangé PR177. Compilation sans nouveau diagnosticC#. Démarrage Unity initial annulé avant compilation, relance réussie.
Native captured-locomotion-context-native84images : far-own/shot-preparation f60 et context-switch f90 revues, appuis~1cm. captured-locomotion-balance-native422images, control-chest f45/f111 revues. Pas mesure Fold ni perfection des mouvements ; bras gardien encore génériques. Unity arrêtée/imports nettoyés.
PR175/2b03623 tacle debout préparation/retrait .363/.275→.287/.157m à30Hz ; PR176/d6dd212 tests réception tête mesurent semelles/bassin anatomique et récupération, 12/12 ; PR177 IA ci-dessous. Historique dans PR/Git, preuves .validation et artifacts/unity.

## Moteur retenu / réserves
PR177/1927459 : gardien ne plonge pas sur trajectoire passant>1m hors poteau, marge près cadre préservée. Core1052/1052. Baseline actuelle keeper-wide-reading-after-200-seed1..4.txt.
800matchs graines1–4 vsPR154 : buts2.680→2.568,tirs24.948→24.818,cadrés7.800→7.688,corners9.468→9.795,fautes20.432→20.755,jaunes3.950→3.905,penalties.1975→.215,touches50.115→49.858,sorties13.720→13.768,favoris247/413(59.81%)→242/413(58.60%). Rapports arrondis, keeper-wide-four-seed-summary.csv.
Ligne seed2/200paires : surplus tirs1.75→1.77,buts pour+.20→+.22,buts contre−.81±.20→−.53±.20. Avantage défensif persiste ; sorties/favoris hors objectifs.
Stashes rejetés à préserver : OpponentCoach fenêtre récente, open-space-carrying, through-pass-run-lead80/target-reading ; claims retarget direct corrige7contacts mais crée saut main.784m. Ne pas réappliquer.

Tactique hors match (feat/tactics-offmatch, Claude) : rôles/consignes/CPA lus via Core/MatchRoleInstructions.cs (neutres par défaut, calibration200 graine1 identique à main). Corners : un seul appel vers la zone visée, autres à11,5m comme l’historique (avant : +0,3 but/match après corner). L’IA adverse n’utilise ni rôles ni plans : avantage possible pour l’utilisateur, à surveiller.

## Prochain travail
33échecs exacts dans dernièreXML : claims7, dribble2, distant-high gardien2, transitions pivot/redémarrage/tacle, boot160cm, entre autres. Ne pas desserrer contacts pour verdir. Claims : anticipation corporelle nécessaire, cible préparation limitée35cm vs impact1.05m. Distant-high : contrôler éventuel post-traitement KeeperElbowClearance après Reach, pas encore diagnostiqué. Goal celebration fixture impose largeur bras ancienne au lieu du geste capturé.
Caméra PR14637tests/6vues, portrait rapproché mais confort rapide/Fold non validé. 8/21clips actifs, autres nécessitent raccords adaptés. Ne pas fusionner main avec dette restante.

## Données
22jeunes réels12OM/10Nantes, catalogue21837/715clubs. Sources FCN2025–26 et Montaigu2024, pas roster2026–27. Notes45/potentiel65/valeur50k provisoires, salaire0inconnu. U19 incomplets.
Recherche non intégrée : départs Forget/Khenissi/Oissa annoncés TribuneNantaise22mai2026. Oissa contrat30juin2026 confirmé Transfermarkt ; Forget libre1juillet2026 mais fin contrat inconnue ; Khenissi date effective INCONNUE (ne pas attribuer30juin depuis ligne voisine). Initial15juin cohérent mais droits après été à traiter avec mécanisme FreeAgentReference existant, protéger contrats/promotions/prêts utilisateur. Ne pas inventer dates. Source article https://tribunenantaise.fr/actus-fcnantes/formations-feminines/formation-16-jeunes-non-conserves-par-le-fc-nantes-a-lissue-de-la-saison/ ; Forget https://www.transfermarkt.com/quentin-forget/profil/spieler/1449424 ; Oissa https://www.transfermarkt.co.in/fc-nantes-u19/vertragsende/verein/10851 . Zeze/Camara déjàbase, ne pas dupliquer.

## Outils / livraison
.validation/run-local-unity.ps1 -Mode Test -Name unique -Filter Touchline.Tests. Après arrêt CIM escaladé : cleanup-unity-imports.ps1 puis restaurer scène/ProjectSettings générés. API .validation/github-api.ps1 avec corpsJSONfichier. AttachePRlimite100, ne pas supprimer anciennes.
APK https://github.com/TheNaldoX/touchline/releases/download/v0.71.0-preview.1/Touchline-Unity-0.71-preview.apk ; source0cf0a80a61609df4be7d4e16e44766a6fc547ed1, CI38334925329, preuves .validation/apk071. Packagefr.personal.touchline.unity ARM64 signature habituelle. Prochaine>=0.72/code65, pack privé seulement compilé. Aucun tous-tests-verts/Fold/paritéFM revendiqué.
Diagnostic distant-high : .validation/distant-keeper-contact-stages.log prouve gant déjà éloigné après Reach, aucune dérive due au sol/coude. Résidu avant warp1.68m, limite translation1.1m, contact final.533/.472m. Essai rotation autour bassin45 puis70deg réduit à~.27m mais reste hors17cm : retiré, pas intégré. Traces/candidats XML préservés (distant-keeper-high-direction-targeted/expanded). Pas relancer suite complète car runtime revenu exactement PR178. Prochaine piste : clip de plongeon haut réellement adapté ou validation de portée physique, sans desserrer les tests ni augmenter arbitrairement le warp.

Audit rôles : tools/Calibration `--roles 200 1 variante,…` (RoleAudit.cs), apparié vs référence ; captures film/ui-tactics3 (onglets Rôles, Coups arrêtés, Plans, Travail individuel).

## Livraison demandée et terminée
PR179, branche feat/android-072-validated-fixes. APK0.72.0-preview.1/code65 source6fde23a92c8c7acc27e7a732b6277946186fe9d1, CI38414356508 réussie. Compilation versionnée + ciblés12/12 ; code de jeu identique à PR178 (globale2628/2661,33anciens,Core1052). Packagefr.personal.touchline.unity, signature stable, ARM64IL2CPP,21clips vérifiés. SHA256EDD3E691E5AF230DAAD52E25AB5DD74A539C830726459AC26BCC128242994E45,80990102octets. Tag source et hash distant contrôlés ; preuves .validation/apk072/{verified,source,published-asset}.json. Lien https://github.com/TheNaldoX/touchline/releases/download/v0.72.0-preview.1/Touchline-Unity-0.72-preview.apk . Fold non testé, main non fusionnée, sixchantiers non achevés. Aucun nouvel essai moteur intégré.

## Session 2026-10-15 (Claude, feat/tactics-offmatch)
Rôles par poste, consignes frappe/risque, routines corners/coups francs, tireurs, 3 plans A/B/C en une touche en match, travail individuel ×1,35 progression. Core1062/1062. Hooks de 4 lignes dans MatchDecisions (seuil passe, score passe, frappe, conduite) : conflit possible avec l’agent cohérence décisions. Non fait : IA adverse avec rôles, Fold réel.

## Force et tactique (fix/strength-tactics, Claude, 2026-12, sur PR208)
Courbe force→résultat (rapport principal, 5 graines×200, classes d'écart 0–3/3–6/6–10/10+) : avant 40,1/48,9/64,6/72,6 % de victoires du favori, après 38,3/47,7/67,4/68,6 % ; nuls équilibrés ~29 %. Déjà dans les fourchettes FM une fois cumulé : les 65,7/67 % des graines 1/2 étaient du bruit (±9 pts à ~100 matchs). La force agit via Skill() (attributs × forme du jour ±2,5 pts × domicile) ; buts>xG vient du favori (finition, gardien absents de l'xG géométrique), rapport buts/xG 1,03→1,00. Cible AGENTS 45–55 % « écart net » incohérente : la moitié des affiches a un écart <3 pts, et ≥3 pts donne ~57 % avec la courbe 48/65/72 ; proposition 52–62 % (AGENTS.md non modifié, à valider).
Consignes (`--matchup`, équipes équilibrées, 0,2→0,8, différence de buts avant→après) : Ligne +1,06→+0,59, Passes +1,06→+0,19, Rythme −0,55→−0,13, Pressing +0,67→+0,56 (condition finale −8 pts, fautes +2,4, récupérations hautes +7), Mentalité ~+0,5 (N=200 ; ±0,3), Largeur +0,26 (centres +15), Contre −0,12. Reste : pressing et ligne haute restent les leviers les plus forts (territoire : tirs contre −3 à −4) ; la ligne haute concède bien plus de passes en profondeur (+2,7) mais une réception derrière la ligne donne rarement un tir en 5 s (décision de frappe en un-contre-un à revoir). Largeur n'influence que le placement et les centres.


## Un-contre-un et touches (fix/one-on-one, Claude, 2026-12, sur PR209)
MatchOneOnOne.cs : porteur sans défenseur de champ devant lui (≥12 m, ≤40 m du but) tire à ≤20 m (angle ≥0,15 rad), sinon fonce vers le but / contourne le gardien proche, passe seulement si un partenaire vaut ≥1,6× sa chance (et ≥8 %) ; défenseurs en retard poursuivent (2 plus proches), gardien sort jusqu'à 12 m (portée 26 m). Rangé après les règles de tir lointain/patience (test PlayerAttributeImpact).
Touches : cause principale = rentrées lancées à 18 m/s (vitesse de passe) ; 11 m/s maintenant. Corners −1,3/match en conséquence (elles sortaient par la ligne de but) : compensés par DefensiveHeaderControlBase .55→.43 (têtes défensives sous pression filent derrière). Essai « passe au sol perd de la vitesse » rejeté : touches 45 mais favoris +8 pts.
Diag : `--diag` donne réceptions derrière la ligne → tir en 5 s, première issue, causes touches/corners. Reste : métrique centrale (|z|≤20 m) déjà à ~65–71 % avant ; courbe 5 graines non refaite sur la version finale ; pénalties seed 2 à 0,18.
