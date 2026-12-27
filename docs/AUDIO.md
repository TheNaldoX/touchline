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
| tl_menu_music | musique douce des menus (boucle) | 26,7 s | 47 Ko | 1 148 Ko (flux : non décompressée) |

Pire cas en lecture simultanée (2 boucles + un son ponctuel décodés) ≈ 1,3 Mo PCM. Mesure sur appareil non faite.

## Fonctionnement
`Core/CrowdAudioModel.cs` (logique pure, graine propre, tests `MatchOrdersTests`) calcule le niveau de foule (minute, ballon près d'un but, fin serrée) et les sons ponctuels depuis les événements du match ; `Runtime/GameAudio.cs` les joue. Volumes séparés (ambiance, effets, musique des menus) et coupure générale dans Réglages (`audio-crowd`, `audio-effects`, `audio-menu-music`, `audio-mute`) ; le volume des hymnes (`music-volume`) reste indépendant. Le sifflet final de la cérémonie reste celui de `MatchArenaCeremony` (non doublé). Aucun son en match rapide/déléguation.
Le public est celui du club qui reçoit (`MatchState.venueSide`) : un but des visiteurs ne laisse que le parcage (25 % du rugissement) et sonne le stade deux minutes de match, la montée près du but est réduite quand ce sont les visiteurs qui attaquent, les sifflets visent surtout leurs fautes, l'expulsion d'un visiteur est acclamée, le coup de sifflet final est applaudi ou sifflé selon le score. Le niveau suit aussi le score (équipe reçue qui mène ou qui coule), le remplissage attendu du stade (`Career.Occupancy` à domicile) et l'enjeu (`BigMatch.Reasons` : derby, finale, choc). Terrain neutre : deux camps, tout est partagé. Aucun nouveau fichier son.
