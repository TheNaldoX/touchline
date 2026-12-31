# Sons du jeu

## Source et licence
Tous les sons de `Resources/Audio/tl_*.ogg` sont **générés par `tools/Audio/make_audio.py`** (synthèse numpy, graine fixe, aucun échantillon tiers) : domaine public / **CC0 1.0**, aucune attribution requise. Aucun téléchargement : le shell n'a pas d'accès web et la synthèse évite toute question de licence.
Rejouer : `python3 tools/Audio/make_audio.py unity/Touchline/Assets/Touchline/Resources/Audio` (numpy + ffmpeg/libvorbis ; réécrit aussi les `.meta`).
Les hymnes officiels des compétitions européennes (`ucl/uel/uecl.mp3`) sont de retour dans le dépôt sur décision du propriétaire ; les droits des tiers restent inchangés. `PrematchPresentationUI` ne joue un hymne que si `Resources/Audio/<id de compétition>` existe.

## Contenu et budget mémoire
Mono, 22,05 kHz, OGG/Vorbis (`.meta` : Vorbis, mono forcé). Taille disque ≈ 250 Ko au total ; mémoire = octets compressés tant que rien ne joue (`loadType` 1 compressé en mémoire, 2 flux pour la musique) :

| Fichier | Rôle | Durée | Disque | PCM si décompressé |
|---|---|---|---|---|
| tl_crowd_loop | foule continue (boucle) | 16 s | 43 Ko | 689 Ko |
| tl_crowd_excited_loop | foule excitée (boucle, volume = excitation) | 10 s | 33 Ko | 431 Ko |
| tl_crowd_goal | explosion sur but | 6,5 s | 22 Ko | 280 Ko |
| tl_crowd_swell | montée sur occasion | 3,4 s | 12 Ko | 146 Ko |
| tl_crowd_boo | sifflets et huées (fautes, cartons, tirs manqués) | 3,2 s | 11 Ko | 138 Ko |
| tl_chant | chant de tribune | 8 s | 24 Ko | 345 Ko |
| tl_whistle_short/long | sifflet de l'arbitre | 0,4 / 1,1 s | 5 / 9 Ko | 17 / 49 Ko |
| tl_kick | frappe de balle | 0,3 s | 4 Ko | 12 Ko |
| tl_chant_push | encouragement rythmé (frappes de mains, deux syllabes) : équipe reçue menée, ou à égalité en fin de match | 7 s | 29 Ko | 301 Ko |
| tl_chant_hymn | hymne de tribune, mélodie écrite pour le jeu : ouverture d'une affiche, équipe reçue qui mène après la 75e | 10,2 s | 30 Ko | 439 Ko |
| tl_chant_away | parcage visiteur, lointain : les visiteurs mènent et le stade se tait | 6 s | 15 Ko | 258 Ko |
| tl_crowd_ooh | stupeur sur un poteau ou une occasion nette manquée | 2,2 s | 9 Ko | 95 Ko |
| tl_crowd_applause | applaudissements : arrêt du gardien de l'équipe reçue, changement, ballon repoussé en fin de match, nul | 3,6 s | 19 Ko | 155 Ko |
| tl_crowd_whistles | sifflets du public : penalty ou gain de temps adverse, équipe reçue menée de deux buts | 4,2 s | 16 Ko | 181 Ko |
| tl_menu_music | musique douce des menus (boucle) | 26,7 s | 47 Ko | 1 148 Ko (flux : non décompressée) |

Pire cas en lecture simultanée (2 boucles + un son ponctuel décodés) ≈ 1,3 Mo PCM. Mesure sur appareil non faite.

## Fonctionnement
`Core/CrowdAudioModel.cs` (logique pure, graine propre, tests `MatchOrdersTests`) calcule le niveau de foule (minute, ballon près d'un but, fin serrée) et les sons ponctuels depuis les événements du match ; `Runtime/GameAudio.cs` les joue. Volumes séparés (ambiance, effets, musique des menus) et coupure générale dans Réglages (`audio-crowd`, `audio-effects`, `audio-menu-music`, `audio-mute`) ; le volume des hymnes (`music-volume`) reste indépendant. Le sifflet final de la cérémonie reste celui de `MatchArenaCeremony` (non doublé). Aucun son en match rapide/déléguation.
Le public est celui du club qui reçoit (`MatchState.venueSide`) : un but des visiteurs ne laisse que le parcage (25 % du rugissement) et sonne le stade deux minutes de match, la montée près du but est réduite quand ce sont les visiteurs qui attaquent, les sifflets visent surtout leurs fautes, l'expulsion d'un visiteur est acclamée, le coup de sifflet final est applaudi ou sifflé selon le score. Le niveau suit aussi le score (équipe reçue qui mène ou qui coule), le remplissage attendu du stade (`Career.Occupancy` à domicile) et l'enjeu (`BigMatch.Reasons` : derby, finale, choc). Terrain neutre : deux camps, tout est partagé. Aucun nouveau fichier son.

## Ambiance selon le score et l'enjeu (lot `feat/ux-son`)
Six sons ajoutés, synthétisés par le même script (`python3 tools/Audio/make_audio.py <dossier> --ambiance` n'écrit qu'eux ; chacun a sa graine, tirée de son nom, donc en ajouter un ne change pas les autres). CC0, aucun échantillon tiers, mélodies écrites pour le jeu (aucun chant de supporters réel repris).
`CrowdAudioModel` ajoute trois sons ponctuels (`Ooh`, `Applause`, `Jeers`) et une variante au chant (`ChantClassic`, `ChantPush`, `ChantHymn`, `ChantAway`) :
- poteau ou occasion de 0,2 xG manquée : stupeur, moins forte quand ce sont les visiteurs ; arrêt du gardien de l'équipe reçue : applaudissements ;
- sifflets du public : penalty accordé aux visiteurs, changement ou blessure des visiteurs qui mènent après la 75e, équipe reçue menée de deux buts après l'heure de jeu (toutes les 7 minutes environ), bronca au but qui porte l'écart à trois, mi-temps sifflée à deux buts de retard ;
- chants : encouragement quand l'équipe reçue court après le score, hymne quand elle mène en fin de match, parcage visiteur quand le stade est sonné ;
- enjeu (`stakes`, derby, finale, choc) : l'hymne ouvre le match, il revient une fois sur deux, sifflets et applaudissements 30 % plus forts, fin serrée deux fois plus sonore.
Les tirages des sons ajoutés viennent d'un second générateur : la suite des chants et sifflets d'origine est inchangée. Terrain neutre : ni sifflets ni applaudissements partisans. Tests : `CrowdAmbianceTests`.
Vérifié : règles (tests), spectres des six fichiers (formes attendues : notes tenues, frappes, bande 2 à 4 kHz des sifflets). Non vérifié : écoute sur l'appareil, niveaux relatifs en match.
