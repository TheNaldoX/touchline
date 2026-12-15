# Sources des ressources Poly Haven

Licence : CC0 1.0 (domaine public, https://polyhaven.com/license). Téléchargées par `tools/PolyHaven/fetch.py` (workflow `polyhaven.yml`), réduites pour le mobile.

| Fichier(s) | Ressource | Auteur(s) | Page |
|---|---|---|---|
| turf_normal.png, turf_detail.png (albédo d’origine non conservé) | Leafy Grass (`leafy_grass`) | Charlotte Baglioni | https://polyhaven.com/a/leafy_grass |
| concrete_albedo.jpg, concrete_normal.png | Concrete Floor 02 (`concrete_floor_02`) | Rob Tuytel | https://polyhaven.com/a/concrete_floor_02 |
| metal_albedo.jpg, metal_normal.png | Corrugated Iron (`corrugated_iron`) | Jenelle van Heerden, Dimitrios Savva | https://polyhaven.com/a/corrugated_iron |
| sky_day.jpg, refl_day.jpg, light_day.json | Kloofendal 48d Partly Cloudy (Pure Sky) (`kloofendal_48d_partly_cloudy_puresky`) | Greg Zaal, Jarod Guest | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky |
| sky_overcast.jpg, refl_overcast.jpg, light_overcast.json | Kloofendal Overcast (Pure Sky) (`kloofendal_overcast_puresky`) | Greg Zaal | https://polyhaven.com/a/kloofendal_overcast_puresky |
| sky_night.jpg, refl_night.jpg, light_night.json | Moonless Golf (`moonless_golf`) | Greg Zaal | https://polyhaven.com/a/moonless_golf |

## Préparation (tools/PolyHaven/fetch.py)
- Textures : 1k (albédo JPEG, normales OpenGL PNG) ; `turf_detail.png` = albédo du gazon ramené à une moyenne neutre (×2 d'Unity, `_DETAIL_MULX2`), désaturé à 35 %.
- HDRI 4k : ciel LDR 4096 × 1024 (élévation −10° à +80°, soleil au milieu de l'image), reflets 256 × 128 importés en cubemap « latitude-longitude » convoluée, table de radiance 32 × 16 pour l'ambiance.
- Import Unity : `tools/PolyHaven/metas.py` (normales linéaires, compression Android du projet, ASTC).
- Rejouer : modifier `tools/PolyHaven/assets.json`, pousser une branche `polyhaven/<nom>`, reprendre `Resources/Rendering/PolyHaven` de cette branche, puis `metas.py`.
