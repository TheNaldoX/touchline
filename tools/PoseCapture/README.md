# tools/PoseCapture : capture de mouvement depuis une video

Chaine d'essai : video -> pose 3D par image (MediaPipe Pose Landmarker, modele `heavy`, Apache 2.0, CPU) -> planche d'images pour juger.
Tout tourne dans la CI (workflow `pose-capture`), le poste des agents n'atteignant ni Wikimedia Commons ni le modele.

## Fournir ses propres videos (sans script)
1. Filmer au telephone, en paysage, telephone pose (trepied ou appui fixe), une seule personne dans le champ, corps entier visible du debut a la fin, a 4 a 6 m, de profil ou de trois quarts. Un geste par video, 3 a 10 s, 60 images/s si possible, bonne lumiere, vetements pres du corps qui tranchent avec le fond.
2. Sur github.com, depot `touchline` : creer une branche `pose/<nom>` (menu des branches), ouvrir `tools/PoseCapture/videos/`, « Add file » puis « Upload files », deposer les `.mp4` ou `.mov`, valider sur cette branche.
3. Le workflow se lance seul. Resultat sur la meme branche, dans `tools/PoseCapture/Reports/` : `<nom>-sheet.jpg` (images de la video avec le squelette detecte, squelette 3D vu de cote et de face) et `<nom>.json` (33 points en metres par image). Seules les 30 premieres secondes sont lues.

## Videos libres de Wikimedia Commons
- `search.txt` : une recherche par ligne (texte, ou `Category:<nom>`) ; rapport `Reports/search/search.md` (licence, auteur, duree) et planche `thumbs.jpg`.
- `sources.json` : `[{"title": "File:….webm", "name": "essai", "start": 0, "end": 20}]`. `commons.py` lit la licence dans l'API de Commons et refuse tout ce qui n'est pas domaine public, CC0 ou CC BY ; `Reports/credits.txt` donne auteur, licence et page.
- Pas de retransmission televisee.

## Essai du 29 decembre 2026 (branche `pose/essai-7`)
Source : « Train like a Real Madrid goalkeeper! - Courtois, Lunin & Altube.webm », Real Madrid, CC BY 3.0, Wikimedia Commons (1080p, 25 i/s, 164 s).
- Une pose est trouvee sur 94 a 97 % des images, plongeons compris ; le squelette 2D tombe sur le gardien quand il est seul.
- Non adoptable sur cette source : 57 plans continus de 0,5 a 17 s, autre personne suivie quand elle passe devant, longueur de cuisse et de tibia qui varie de 10 a 12 % d'une image a l'autre, acceleration des chevilles et poignets de 48 m/s2 en mediane (bruit), profondeur peu fiable corps allonge.
- Suite si une video conforme au point 1 existe : lissage, longueurs d'os fixes, verrouillage des pieds, sortie BVH puis FBX par `tools/Blender/make_cmu_clips.py`. Non ecrit : sans video continue d'une seule personne, le resultat ne peut pas etre juge.
Sur Commons, les videos de gestes de football sous licence admise sont presque toutes des extraits de match ou des reportages (une quarantaine de videos de moins de 4 min trouvees, 18 sous licence admise, aucune d'un joueur seul filme en plan fixe).
