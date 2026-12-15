#!/usr/bin/env python3
"""Télécharge les ressources Poly Haven (licence CC0) du match 3D et les prépare pour le mobile.

Usage : fetch.py <assets.json> <dossier Resources/Rendering/PolyHaven> <dossier du rapport>
Lancé par .github/workflows/polyhaven.yml (la CI a internet ; le poste des agents non).

Sorties (toutes recadrées / réduites pour Android, compressées ASTC par Unity à l'import) :
  <slot>_albedo.jpg, <slot>_normal.png   textures PBR répétables (1k)
  turf_detail.png                        albédo de détail neutre (moyenne 1 après ×2 d'Unity, _DETAIL_MULX2)
  sky_<slot>.jpg                         ciel photo LDR, équirectangulaire 4096 × 1024 (élévation -10° à +80°)
  refl_<slot>.jpg                        reflets 256 × 128 (importé en cubemap « latitude-longitude »)
  light_<slot>.json                      radiance 32 × 16 (linéaire) pour l'ambiance (harmoniques sphériques)
  <rapport>/SOURCES.md                   identifiants, auteurs, licence (copié dans docs/)
"""
import json, math, os, sys, urllib.request
import numpy as np
import cv2

API = "https://api.polyhaven.com"
UA = {"User-Agent": "touchline-asset-fetch"}
SKY_WIDTH, SKY_ROWS = 4096, 1024          # 4096 px pour 360° ; 1024 lignes = 90° d'élévation
SKY_LOW = -10.0                            # ° : bas du ciel photo (sous l'horizon, caché par les tribunes)
SKY_TARGET = {"day": 0.30, "overcast": 0.36, "night": 0.0045}  # luminance linéaire médiane du ciel visé (ciel procédural d'avant)
REFL_W, REFL_H = 256, 128
LIGHT_W, LIGHT_H = 32, 16
SUN_U = 0.5                                # le soleil de l'HDRI est placé au milieu de l'image (azimut 0 du dôme)


def get(url, binary=False):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=120) as r:
        data = r.read()
    return data if binary else json.loads(data)


def pick(catalogue, spec):
    for c in spec["candidates"]:
        if c in catalogue:
            return c, "candidat"
    best, score = None, -1
    for aid, info in catalogue.items():
        text = (aid + " " + info.get("name", "") + " " + " ".join(info.get("tags", [])) + " " + " ".join(info.get("categories", []))).lower()
        if any(x in text for x in spec.get("exclude", [])):
            continue
        s = sum(text.count(k) for k in spec["keywords"])
        if s > score or (s == score and info.get("download_count", 0) > catalogue.get(best, {}).get("download_count", 0)):
            best, score = aid, s
    return best, "mots-clés"


def matches(catalogue, spec, n=12):
    out = []
    for aid, info in catalogue.items():
        text = (aid + " " + " ".join(info.get("tags", []))).lower()
        if any(k in text for k in spec["keywords"]) and not any(x in text for x in spec.get("exclude", [])):
            out.append((info.get("download_count", 0), aid))
    return [a for _, a in sorted(out, reverse=True)[:n]]


def decode(data, flags=cv2.IMREAD_UNCHANGED):
    img = cv2.imdecode(np.frombuffer(data, np.uint8), flags)
    if img is None:
        raise RuntimeError("image illisible")
    return img


def to_srgb(lin):
    lin = np.clip(lin, 0, 1)
    return np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.power(lin, 1 / 2.4) - 0.055)


def to_linear(s):
    return np.where(s <= 0.04045, s / 12.92, np.power((s + 0.055) / 1.055, 2.4))


def luminance(rgb):
    return rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722


def file_url(files, kind, res, fmt):
    entry = files.get(kind, {})
    r = entry.get(res) or next(iter(entry.values()), None)
    if r is None:
        return None
    f = r.get(fmt) or next(iter(r.values()))
    return f["url"]


def texture(aid, slot, res, out):
    files = get(f"{API}/files/{aid}")
    albedo = decode(get(file_url(files, "Diffuse", res, "jpg"), True), cv2.IMREAD_COLOR)
    normal = decode(get(file_url(files, "nor_gl", res, "png"), True), cv2.IMREAD_COLOR)
    cv2.imwrite(os.path.join(out, f"{slot}_albedo.jpg"), albedo, [cv2.IMWRITE_JPEG_QUALITY, 92])
    cv2.imwrite(os.path.join(out, f"{slot}_normal.png"), normal)
    if slot == "turf":
        # Détail neutre : rapport au gris moyen (linéaire), désaturé à 35 % (la couleur vient de la pelouse du jeu).
        lin = to_linear(albedo[..., ::-1].astype(np.float32) / 255)
        ratio = lin / np.maximum(lin.reshape(-1, 3).mean(0), 1e-4)
        grey = luminance(ratio)[..., None]
        ratio = grey + (ratio - grey) * 0.35
        ratio = 1 + (ratio - 1) * 0.8                      # contraste des brins un peu adouci (moiré lointain)
        value = to_srgb(ratio / 4.59479)                   # unity_ColorSpaceDouble en linéaire : ×2 d'Unity neutre
        cv2.imwrite(os.path.join(out, "turf_detail.png"), (value[..., ::-1] * 255 + 0.5).astype(np.uint8))
    return albedo.shape[1]


def tonemap(lin, target):
    upper = lin[: lin.shape[0] // 2]
    scale = target / max(float(np.median(luminance(upper))), 1e-6)
    x = lin * scale
    white = 4.0
    return x * (1 + x / (white * white)) / (1 + x)        # Reinhard étendu : soleil et nuages lumineux sans écrêtage dur


def hdri(aid, slot, out, report):
    files = get(f"{API}/files/{aid}")
    url = file_url(files, "hdri", "4k", "hdr")
    lin = decode(get(url, True), cv2.IMREAD_ANYDEPTH | cv2.IMREAD_COLOR)[..., ::-1].astype(np.float32)
    h, w = lin.shape[:2]
    # Soleil (pixel le plus lumineux de l'hémisphère haut) ramené au milieu de l'image.
    lum = cv2.GaussianBlur(luminance(lin[: h // 2]), (0, 0), 3)
    sy, sx = np.unravel_index(np.argmax(lum), lum.shape)
    sun_elev = 90 - (sy + 0.5) / h * 180
    shift = int(round(SUN_U * w - sx)) if slot != "night" else 0
    lin = np.roll(lin, shift, axis=1)
    # Ciel visible : de SKY_LOW à SKY_LOW + 90°.
    full = cv2.resize(lin, (SKY_WIDTH, SKY_WIDTH // 2), interpolation=cv2.INTER_AREA)
    top = int(round((90 - (SKY_LOW + 90)) / 180 * (SKY_WIDTH // 2)))
    sky = full[top: top + SKY_ROWS]
    ldr = to_srgb(tonemap(sky, SKY_TARGET[slot]))
    cv2.imwrite(os.path.join(out, f"sky_{slot}.jpg"), (ldr[..., ::-1] * 255 + 0.5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
    refl = to_srgb(tonemap(cv2.resize(lin, (REFL_W, REFL_H), interpolation=cv2.INTER_AREA), SKY_TARGET[slot]))
    cv2.imwrite(os.path.join(out, f"refl_{slot}.jpg"), (refl[..., ::-1] * 255 + 0.5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
    small = cv2.resize(lin, (LIGHT_W, LIGHT_H), interpolation=cv2.INTER_AREA)
    norm = SKY_TARGET[slot] / max(float(np.median(luminance(small[: LIGHT_H // 2]))), 1e-6)
    light = {"width": LIGHT_W, "height": LIGHT_H, "sunElevation": round(float(sun_elev), 2),
             "rgb": [round(float(v), 5) for v in (small * norm).reshape(-1)]}
    with open(os.path.join(out, f"light_{slot}.json"), "w") as f:
        json.dump(light, f)
    report.append(f"- {slot} : soleil à {sun_elev:.1f}° d'élévation, décalage {shift} px")


def main():
    spec_path, out, rep = sys.argv[1:4]
    spec = json.load(open(spec_path))
    os.makedirs(out, exist_ok=True)
    os.makedirs(rep, exist_ok=True)
    report = ["# Poly Haven : choix", ""]
    sources = ["# Sources des ressources Poly Haven", "",
               "Licence : CC0 1.0 (domaine public, https://polyhaven.com/license). Téléchargées par `tools/PolyHaven/fetch.py` (workflow `polyhaven.yml`), réduites pour le mobile.", "",
               "| Fichier(s) | Ressource | Auteur(s) | Page |", "|---|---|---|---|"]
    for kind, key in (("textures", "textures"), ("hdris", "hdris")):
        catalogue = get(f"{API}/assets?t={key}")
        for s in spec[key]:
            aid, how = pick(catalogue, s)
            report.append(f"## {s['slot']} -> {aid} ({how})")
            report.append("Autres : " + ", ".join(matches(catalogue, s)))
            if aid is None:
                continue
            try:
                if kind == "textures":
                    texture(aid, s["slot"], spec.get("resolution", "1k"), out)
                    names = f"{s['slot']}_albedo.jpg, {s['slot']}_normal.png" + (", turf_detail.png" if s["slot"] == "turf" else "")
                else:
                    hdri(aid, s["slot"], out, report)
                    names = f"sky_{s['slot']}.jpg, refl_{s['slot']}.jpg, light_{s['slot']}.json"
                authors = ", ".join(catalogue[aid].get("authors", {}).keys())
                sources.append(f"| {names} | {catalogue[aid].get('name', aid)} (`{aid}`) | {authors} | https://polyhaven.com/a/{aid} |")
                thumb = get(f"https://cdn.polyhaven.com/asset_img/thumbs/{aid}.png?width=256", True)
                open(os.path.join(rep, f"{s['slot']}-{aid}.png"), "wb").write(thumb)
            except Exception as e:  # une ressource manquante n'empêche pas les autres
                report.append(f"ÉCHEC : {e}")
    open(os.path.join(rep, "SOURCES.md"), "w").write("\n".join(sources) + "\n")
    open(os.path.join(rep, "polyhaven-report.md"), "w").write("\n".join(report) + "\n")
    print("\n".join(report))


if __name__ == "__main__":
    main()
