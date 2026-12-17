#!/usr/bin/env python3
"""Génère les sons du match et des menus (synthèse procédurale, graine fixe, aucun échantillon tiers).
Sortie : Resources/Audio/tl_*.ogg (mono, Vorbis) + .meta. Usage : make_audio.py <dossier Resources/Audio>
Dépendances : numpy, ffmpeg. Licence des sons produits : CC0 (créés par ce script)."""
import sys, os, subprocess, uuid, hashlib
import numpy as np

SR = 22050            # Hz : suffisant pour foule, sifflets (< 5 kHz) et musique douce
RNG = np.random.default_rng(20261217)   # graine fixe : sorties reproductibles
OUT = sys.argv[1] if len(sys.argv) > 1 else "."

def t_axis(sec): return np.arange(int(sec * SR)) / SR

def band_noise(sec, lo, hi, order=1.0):
    """Bruit périodique (filtré par FFT sur un tampon circulaire : boucle sans couture)."""
    n = int(sec * SR); spec = np.fft.rfft(RNG.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    gain = ((f >= lo) & (f <= hi)).astype(float) / np.maximum(f, 50.0) ** order
    x = np.fft.irfft(spec * gain, n); return x / (np.abs(x).max() + 1e-9)

def smooth_env(sec, cycles, depth, seed_phase=0.0):
    """Modulation lente à nombre entier de cycles (boucle sans couture)."""
    t = t_axis(sec); e = np.ones_like(t)
    for k, c in enumerate(cycles): e += depth / (k + 1) * np.sin(2 * np.pi * c * t / sec + seed_phase + k)
    return e / e.max()

def fade(x, a=.01, b=.03):
    n = len(x); ia, ib = int(a * SR), int(b * SR); e = np.ones(n)
    e[:ia] = np.linspace(0, 1, ia); e[-ib:] = np.linspace(1, 0, ib); return x * e

def norm(x, peak=.8): return x / (np.abs(x).max() + 1e-9) * peak

def formant(x, centers, widths):
    """Coloration vocale : somme de passe-bandes (FFT) autour des formants."""
    spec = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); g = np.zeros_like(f)
    for c, w in zip(centers, widths): g += np.exp(-0.5 * ((f - c) / w) ** 2)
    return np.fft.irfft(spec * g, len(x))

def crowd_loop():
    sec = 16; base = band_noise(sec, 120, 2800, 0.8)
    murmur = formant(band_noise(sec, 100, 3000, 0.3), [500, 1500, 2600], [180, 300, 400])
    return norm((base * .6 + murmur * .5) * smooth_env(sec, [3, 7, 11], .25), .6)

def crowd_excited_loop():
    sec = 10; base = band_noise(sec, 250, 4200, 0.4)
    voices = formant(band_noise(sec, 150, 3500, 0.2), [700, 1200, 3000], [250, 350, 500])
    return norm((base * .5 + voices * .6) * smooth_env(sec, [5, 9, 13, 17], .4), .7)

def crowd_goal():
    sec = 6.5; t = t_axis(sec); body = formant(band_noise(sec, 200, 4500, 0.3), [800, 1400, 3100], [300, 400, 600])
    env = np.minimum(t / .35, 1) * np.exp(-np.maximum(t - 1.2, 0) / 1.9) * (1 + .25 * np.sin(2 * np.pi * 6.5 * t))
    return fade(norm(body * env, .85), .005, .25)

def crowd_swell():
    sec = 3.4; t = t_axis(sec); body = formant(band_noise(sec, 200, 3500, 0.4), [600, 1300, 2500], [250, 350, 450])
    env = np.where(t < 2.0, (t / 2.0) ** 2.0, np.exp(-(t - 2.0) / .5)); return fade(norm(body * env, .7), .02, .2)

def crowd_boo():
    sec = 3.2; t = t_axis(sec); out = np.zeros_like(t)
    for _ in range(26):      # sifflets de supporters : glissandos aigus décalés dans le temps
        t0 = RNG.uniform(0, 1.6); d = RNG.uniform(.5, 1.3); f0 = RNG.uniform(2300, 3800); m = (t >= t0) & (t < t0 + d)
        tt = t[m] - t0; ph = 2 * np.pi * np.cumsum(f0 * (1 - .12 * tt / d) + 90 * np.sin(2 * np.pi * RNG.uniform(18, 30) * tt)) / SR
        out[m] += np.sin(ph) * np.sin(np.pi * tt / d) * RNG.uniform(.1, .25)
    huee = formant(band_noise(sec, 80, 700, 0.3), [160, 320], [60, 90]) * (np.minimum(t / .5, 1) * np.exp(-np.maximum(t - 1.4, 0) / 1.0))
    return fade(norm(out * .6 + huee * .9 / (np.abs(huee).max() + 1e-9) * .5, .7), .01, .3)

def chant():
    sec = 8.0; t = t_axis(sec); beat = .5; out = np.zeros_like(t)
    pattern = [1, 1, 1, 0, 1, 1, 0, 0.0001] * 2; notes = [146.8, 146.8, 164.8, 0, 146.8, 130.8, 0, 0] * 2
    for i, (on, f) in enumerate(zip(pattern, notes)):
        if not on or not f: continue
        t0 = i * beat * .5; d = beat * .42; m = (t >= t0) & (t < t0 + d); tt = t[m] - t0; seg = np.zeros(m.sum())
        for _ in range(14):  # 14 voix légèrement désaccordées
            fv = f * (1 + RNG.normal(0, .012)); ph = RNG.uniform(0, 6.28)
            for h in range(1, 14): seg += np.sin(2 * np.pi * fv * h * tt + ph * h) / h
        out[m] += formant(seg, [450, 800], [120, 160]) * np.sin(np.pi * tt / d) ** .6
    out += .05 * band_noise(sec, 200, 2500, 0.2); return fade(norm(out, .7), .01, .1)

def whistle(blasts, trill=26, pitch=2900, depth=140):
    sec = blasts[-1][1] + .08; t = t_axis(sec); env = np.zeros_like(t)
    for a, b in blasts: env = np.maximum(env, np.clip(np.minimum((t - a) / .015, (b - t) / .02), 0, 1))
    ph = 2 * np.pi * np.cumsum(pitch + depth * np.sin(2 * np.pi * trill * t)) / SR
    return norm(env * (np.sin(ph) + .2 * np.sin(2 * ph) + .03 * RNG.standard_normal(len(t))), .75)

def kick():
    t = t_axis(.28); thump = np.sin(2 * np.pi * np.cumsum(170 * np.exp(-t / .05) + 55) / SR) * np.exp(-t / .07)
    click = band_noise(.28, 800, 5000, 0.2) * np.exp(-t / .012); return fade(norm(thump * .9 + click * .35, .85), .001, .02)

def menu_music():
    bpm = 72; bar = 4 * 60 / bpm; bars = 8; sec = bar * bars; t = t_axis(sec)
    prog = [[220.0, 261.6, 329.6], [174.6, 220.0, 261.6], [261.6, 329.6, 392.0], [196.0, 246.9, 392.0]] * 2
    out = np.zeros_like(t)
    for i, ch in enumerate(prog):
        t0 = i * bar; m = (t >= t0) & (t < t0 + bar + 1.2) & (t < sec); tt = t[m] - t0
        env = np.minimum(tt / 1.4, 1) * np.exp(-np.maximum(tt - bar + .4, 0) / .5)
        for f in ch: out[m] += env * (np.sin(2 * np.pi * f * tt) + .35 * np.sin(2 * np.pi * 2 * f * tt + 1) + .2 * np.sin(2 * np.pi * f * (1.003) * tt)) * .22
        # arpège doux (piano électrique)
        for k in range(8):
            ta = t0 + k * bar / 8; ma = (t >= ta) & (t < ta + 1.6) & (t < sec); tk = t[ma] - ta; f = ch[k % 3] * 2
            out[ma] += np.sin(2 * np.pi * f * tk) * np.exp(-tk / .45) * .11 * (1 if k % 2 == 0 else .7)
    wrapped = out.copy(); tail = int(1.2 * SR)  # queue de la dernière note ramenée au début : boucle sans couture
    return norm(wrapped, .5)

def write(name, x, quality, loop_type, comp_quality):
    wav = os.path.join(OUT, name + ".wav"); ogg = os.path.join(OUT, name + ".ogg")
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
    import wave
    with wave.open(wav, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", str(quality), "-ac", "1", ogg], check=True)
    os.remove(wav)
    guid = hashlib.md5(("touchline-audio-" + name).encode()).hexdigest()
    with open(ogg + ".meta", "w") as f: f.write(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {loop_type}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: {comp_quality}
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {{}}
  forceToMono: 1
  normalize: 1
  loadInBackground: 1
  ambisonic: 0
  3D: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
""")
    size = os.path.getsize(ogg); pcm_kb = len(pcm) * 2 / 1024
    print(f"{name}.ogg\t{size/1024:.0f} Ko\t{len(pcm)/SR:.1f} s\tPCM {pcm_kb:.0f} Ko")

# loadType : 0 décompressé au chargement, 1 compressé en mémoire, 2 flux
SOUNDS = [("tl_crowd_loop", crowd_loop, 1, 2), ("tl_crowd_excited_loop", crowd_excited_loop, 1, 2),
          ("tl_crowd_goal", crowd_goal, 1, 1), ("tl_crowd_swell", crowd_swell, 1, 1), ("tl_crowd_boo", crowd_boo, 1, 1),
          ("tl_chant", chant, 1, 1), ("tl_whistle_short", lambda: whistle([(0, .32)]), 0, 1),
          ("tl_whistle_long", lambda: whistle([(0, .25), (.35, 1.05)]), 0, 1), ("tl_kick", kick, 0, 1), ("tl_menu_music", menu_music, 2, 2)]
if __name__ == "__main__":
    for name, fn, load, q in SOUNDS: write(name, fn(), 2 if load != 0 else 3, load, .5 if q == 1 else .4)
