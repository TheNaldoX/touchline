#!/usr/bin/env python3
"""Ressources CC0 en plus de Poly Haven : matières ambientCG et repérage des modèles 3D Poly Haven.

Usage : ambientcg.py <assets.json> <dossier Resources/Rendering/PolyHaven> <dossier du rapport>
Lancé par .github/workflows/polyhaven.yml après fetch.py (la CI a internet ; le poste des agents non).
Licence : ambientCG = CC0 1.0 (https://docs.ambientcg.com/license/), téléchargement sans compte.

Sorties, par emplacement « acg_<slot> » de assets.json["ambientcg"] :
  acg_<slot>_albedo.jpg, acg_<slot>_normal.png (OpenGL), acg_<slot>_rough.jpg   (1K, réduites au besoin)
  <rapport>/acg-<slot>-<id>.jpg                                                  vignette pour la relecture
  <rapport>/AMBIENTCG.md                                                          sources et licences
  <rapport>/MODELS.md                                                             modèles Poly Haven candidats (props)
"""
import io, json, os, sys, urllib.parse, urllib.request, zipfile
import numpy as np
import cv2

ACG = "https://ambientcg.com/api/v2/full_json"
UA = {"User-Agent": "touchline-asset-fetch"}
MAX_SIZE = 1024  # px : budget mobile (ASTC à l'import)


def get(url, binary=False):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=180) as r:
        data = r.read()
    return data if binary else json.loads(data)


def links(node):
    """Tous les liens de téléchargement d'un actif (structure de l'API v2 parcourue sans hypothèse forte)."""
    if isinstance(node, dict):
        for k, v in node.items():
            if k in ("downloadLink", "fullDownloadPath") and isinstance(v, str):
                yield v
            else:
                yield from links(v)
    elif isinstance(node, list):
        for v in node:
            yield from links(v)


def search(spec):
    found = []
    for aid in spec.get("candidates", []):
        q = urllib.parse.urlencode({"id": aid, "include": "downloadData,tagData"})
        found += get(f"{ACG}?{q}").get("foundAssets", [])
        if found:
            return found[0], "candidat"
    for kw in spec["keywords"]:
        q = urllib.parse.urlencode({"q": kw, "type": "Material", "sort": "Popular", "limit": 20, "include": "downloadData,tagData"})
        for a in get(f"{ACG}?{q}").get("foundAssets", []):
            text = (a.get("assetId", "") + " " + " ".join(a.get("tags", []) or [])).lower()
            if not any(x in text for x in spec.get("exclude", [])):
                return a, f"mots-clés ({kw})"
    return None, "aucun"


def member(z, suffixes):
    for name in z.namelist():
        base = name.rsplit(".", 1)[0]
        if any(base.endswith(s) for s in suffixes):
            return cv2.imdecode(np.frombuffer(z.read(name), np.uint8), cv2.IMREAD_COLOR)
    return None


def fit(img):
    h, w = img.shape[:2]
    s = MAX_SIZE / max(h, w)
    return img if s >= 1 else cv2.resize(img, (int(w * s), int(h * s)), interpolation=cv2.INTER_AREA)


USED = set()


def s_used(slot):
    return slot in USED


def turf_detail(albedo, normal, out):
    """Gazon du jeu : remplace turf_detail.png / turf_normal.png de Poly Haven (même préparation que fetch.py)."""
    from fetch import to_linear, to_srgb, luminance
    lin = to_linear(albedo[..., ::-1].astype(np.float32) / 255)
    ratio = lin / np.maximum(lin.reshape(-1, 3).mean(0), 1e-4)
    grey = luminance(ratio)[..., None]
    ratio = grey + (ratio - grey) * 0.35                 # couleur donnée par la pelouse du jeu
    ratio = 1 + (ratio - 1) * 0.8                        # brins un peu adoucis (moiré lointain)
    value = to_srgb(ratio / 4.59479)                     # ×2 d'Unity (_DETAIL_MULX2) neutre
    cv2.imwrite(os.path.join(out, "turf_detail.png"), (value[..., ::-1] * 255 + 0.5).astype(np.uint8))
    cv2.imwrite(os.path.join(out, "turf_normal.png"), normal)


def material(asset, slot, out, rep):
    aid = asset["assetId"]
    urls = [u for u in links(asset) if "1K-JPG" in u] or [f"https://ambientcg.com/get?file={aid}_1K-JPG.zip"]
    z = zipfile.ZipFile(io.BytesIO(get(urls[0], True)))
    albedo, normal, rough = member(z, ["_Color"]), member(z, ["_NormalGL"]), member(z, ["_Roughness"])
    if albedo is None or normal is None:
        raise RuntimeError("Color/NormalGL absents : " + ", ".join(z.namelist()))
    # Seules les matières utilisées vont dans Resources (tout Resources part dans l'APK) ; les autres : vignette seulement.
    if s_used(slot):
        cv2.imwrite(os.path.join(out, f"acg_{slot}_albedo.jpg"), fit(albedo), [cv2.IMWRITE_JPEG_QUALITY, 92])
    if slot == "turf":
        turf_detail(fit(albedo), fit(normal), out)
    cv2.imwrite(os.path.join(rep, f"acg-{slot}-{aid}.jpg"), cv2.resize(albedo, (256, 256), interpolation=cv2.INTER_AREA))
    # Teinte moyenne (sRGB) : utile pour régler la couleur du jeu sans relire l'image.
    mean = albedo.reshape(-1, 3).mean(0)[::-1]
    return f"moyenne sRGB {mean.round(1).tolist()}"


def models(spec, rep):
    cat = get("https://api.polyhaven.com/assets?t=models")
    lines = ["# Modèles 3D Poly Haven (CC0) candidats", "", "Format FBX/glTF disponible sur chaque page ; non importés tant qu'un emplacement visible en vue de jeu ne le justifie pas.", ""]
    for kw in spec:
        hits = sorted(((i.get("download_count", 0), a) for a, i in cat.items()
                       if kw in (a + " " + " ".join(i.get("tags", [])) + " " + " ".join(i.get("categories", []))).lower()), reverse=True)[:8]
        lines.append(f"- **{kw}** : " + (", ".join(f"[{a}](https://polyhaven.com/a/{a})" for _, a in hits) or "aucun"))
    open(os.path.join(rep, "MODELS.md"), "w").write("\n".join(lines) + "\n")


def main():
    spec_path, out, rep = sys.argv[1:4]
    spec = json.load(open(spec_path))
    os.makedirs(out, exist_ok=True); os.makedirs(rep, exist_ok=True)
    src = ["# Sources ambientCG", "", "Licence : CC0 1.0 (https://docs.ambientcg.com/license/). Téléchargées sans compte par `tools/PolyHaven/ambientcg.py` (workflow `polyhaven.yml`), 1K JPG réduites pour le mobile.", "",
           "| Fichier(s) | Ressource | Choix | Page |", "|---|---|---|---|"]
    for s in spec.get("ambientcg", []):
        if s.get("use"):
            USED.add(s["slot"])
        try:
            asset, how = search(s)
            if asset is None:
                src.append(f"| acg_{s['slot']} | — | aucun résultat | |"); continue
            note = material(asset, s["slot"], out, rep)
            aid = asset["assetId"]
            src.append(f"| acg_{s['slot']}_albedo/normal/rough | {aid} | {how}, {note} | https://ambientcg.com/view?id={aid} |")
        except Exception as e:  # une ressource manquante n'empêche pas les autres
            src.append(f"| acg_{s['slot']} | ÉCHEC | {e} | |")
    open(os.path.join(rep, "AMBIENTCG.md"), "w").write("\n".join(src) + "\n")
    print("\n".join(src))
    try:
        models(spec.get("models", []), rep)
    except Exception as e:
        print("modèles :", e)


if __name__ == "__main__":
    main()
