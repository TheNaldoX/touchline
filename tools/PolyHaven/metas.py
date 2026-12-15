#!/usr/bin/env python3
"""Écrit les .meta Unity des ressources Poly Haven (réglages d'import mobiles, GUID stable par nom).

Usage : metas.py <dossier Resources/Rendering/PolyHaven> <modèle .png.meta>
Normales en linéaire, ciels 4096 px répétés en largeur, reflets en cubemap « latitude-longitude » 256 px.
La compression Android est celle du projet (ASTC) : aucun format imposé.
"""
import hashlib, os, re, sys

folder, template = sys.argv[1:3]
base = open(template).read()


def setv(text, key, value):
    return re.sub(rf"(\n\s*{key}: )[^\n]*", lambda m: m.group(1) + str(value), text, count=1)


def guid(name):
    return hashlib.md5(("touchline-polyhaven/" + name).encode()).hexdigest()


for name in sorted(os.listdir(folder)):
    if name.endswith(".meta"):
        continue
    path = os.path.join(folder, name)
    if name.endswith(".json"):
        meta = f"fileFormatVersion: 2\nguid: {guid(name)}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    else:
        m = setv(base, "guid", guid(name))
        size, wrap_v, aniso = 1024, 0, 4
        if "_normal" in name:
            m = setv(setv(m, "sRGBTexture", 0), "textureType", 1)
        if name.startswith("sky_"):
            size, wrap_v, aniso = 4096, 1, 1
        if name.startswith("refl_"):
            size, aniso = 256, 1
            m = setv(setv(setv(setv(m, "textureShape", 2), "generateCubemap", 2), "seamlessCubemap", 1), "cubemapConvolution", 1)
        m = setv(setv(setv(m, "wrapU", 0), "wrapV", wrap_v), "aniso", aniso)
        m = setv(m, "maxTextureSize", size)
        m = re.sub(r"(buildTarget: \w+\n\s*maxTextureSize: )\d+", lambda x: x.group(1) + str(size), m)
        meta = m
    open(path + ".meta", "w").write(meta)
    print("meta", name)
