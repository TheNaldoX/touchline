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

# ---- Ambiance étendue (lot « ambiance sonore ») : chaque son a sa propre graine, tirée de son nom, pour qu'en ajouter un ne change pas les autres. ----
def seeded(name):
    global RNG; RNG = np.random.default_rng(int(hashlib.md5(("touchline-audio-" + name).encode()).hexdigest()[:8], 16))

def choir(f, tt, voices=14, detune=.012, vibrato=0.0):
    """Chœur : voix en dents de scie adoucies, légèrement désaccordées ; vibrato en demi-tons."""
    seg = np.zeros(len(tt))
    for _ in range(voices):
        fv = f * (1 + RNG.normal(0, detune)); ph0 = RNG.uniform(0, 6.28); rate = RNG.uniform(4.5, 6.0)
        ph = 2 * np.pi * np.cumsum(fv * (1 + vibrato * .06 * np.sin(2 * np.pi * rate * tt + ph0))) / SR
        for h in range(1, 12): seg += np.sin(ph * h + ph0 * h) / h
    return seg

def claps(sec, times, people=30, spread=.03):
    """Frappes de mains d'un groupe : `people` claquements par frappe, étalés de `spread` s."""
    n = int(sec * SR); hits = np.zeros(n)
    for t0 in times:
        for _ in range(people):
            i = int((t0 + abs(RNG.normal(0, spread))) * SR)
            if 0 <= i < n: hits[i] += RNG.uniform(.4, 1.0)
    k = int(.05 * SR); tk = np.arange(k) / SR; kernel = RNG.standard_normal(k) * np.exp(-tk / .009)
    spec = np.fft.rfft(kernel); f = np.fft.rfftfreq(k, 1 / SR); kernel = np.fft.irfft(spec * ((f > 900) & (f < 4200)), k)
    return np.convolve(hits, kernel)[:n]

def chant_push():
    """Encouragement rythmé : deux frappes, trois frappes, puis deux syllabes scandées ; quatre fois."""
    bar = 1.75; sec = bar * 4; t = t_axis(sec); out = np.zeros_like(t); clap_times = []
    for b in range(4):
        t0 = b * bar; clap_times += [t0, t0 + .22, t0 + .55, t0 + .72, t0 + .89]
        for k, f in enumerate([174.6, 196.0]):   # deux syllabes criées, la seconde plus haute
            ts = t0 + 1.15 + k * .26; d = .22; m = (t >= ts) & (t < ts + d); tt = t[m] - ts
            out[m] += formant(choir(f, tt, 16, .02), [700, 1150], [150, 200]) * np.sin(np.pi * tt / d) ** .5
    out = out / (np.abs(out).max() + 1e-9) * .8 + claps(sec, clap_times) / 22 + .04 * band_noise(sec, 200, 2500, 0.2)
    return fade(norm(out, .7), .01, .1)

def chant_hymn():
    """Hymne de tribune : mélodie lente, tenue, sur une voyelle fermée. Mélodie écrite pour le jeu."""
    notes = [146.8, 174.6, 196.0, 174.6, 220.0, 196.0, 174.6, 146.8]; step = 1.2; sec = step * len(notes) + .6; t = t_axis(sec); out = np.zeros_like(t)
    for i, f in enumerate(notes):
        t0 = i * step; d = step * 1.12; m = (t >= t0) & (t < t0 + d); tt = t[m] - t0
        env = np.minimum(tt / .18, 1) * np.minimum((d - tt) / .25, 1)
        out[m] += formant(choir(f, tt, 20, .015, 1.0) + .5 * choir(f * 2, tt, 8, .015, 1.0), [420, 780, 2400], [110, 150, 300]) * env
    out += .06 * np.abs(out).max() * band_noise(sec, 150, 2200, 0.3)
    return fade(norm(out, .7), .05, .4)

def chant_away():
    """Parcage visiteur : petit groupe, lointain (aigus coupés, écho de tribune)."""
    sec = 6.0; t = t_axis(sec); out = np.zeros_like(t); beat = .375
    pattern = [185.0, 185.0, 220.0, 0, 207.7, 185.0, 164.8, 0] * 2
    for i, f in enumerate(pattern):
        if not f: continue
        t0 = i * beat; d = beat * .85; m = (t >= t0) & (t < t0 + d); tt = t[m] - t0
        out[m] += formant(choir(f, tt, 7, .02), [500, 900], [130, 170]) * np.sin(np.pi * tt / d) ** .6
    spec = np.fft.rfft(out); f = np.fft.rfftfreq(len(out), 1 / SR); out = np.fft.irfft(spec / (1 + (f / 1300.0) ** 2), len(out))
    delay = int(.11 * SR); echo = np.zeros_like(out); echo[delay:] = out[:-delay] * .45
    return fade(norm(out + echo + .03 * np.abs(out).max() * band_noise(sec, 150, 1200, 0.3), .5), .02, .3)

def crowd_ooh():
    """Stupeur sur une occasion manquée : « oooh » collectif, attaque franche, hauteur qui retombe."""
    sec = 2.2; t = t_axis(sec); glide = 250 * np.exp(-t / 2.6)
    voices = np.zeros_like(t)
    for _ in range(40):
        fv = glide * RNG.uniform(.72, 1.35); ph0 = RNG.uniform(0, 6.28); ph = 2 * np.pi * np.cumsum(fv) / SR
        for h in range(1, 9): voices += np.sin(ph * h + ph0 * h) / h
    body = formant(voices, [430, 820, 2500], [120, 170, 350]) ; body = body / (np.abs(body).max() + 1e-9)
    air = formant(band_noise(sec, 150, 3000, 0.4), [450, 850], [200, 260]); air = air / (np.abs(air).max() + 1e-9)
    env = np.minimum(t / .07, 1) * np.exp(-np.maximum(t - .35, 0) / .65)
    return fade(norm((body * .7 + air * .5) * env, .75), .005, .2)

def crowd_applause():
    """Applaudissements : claquements denses, qui montent vite et s'éteignent."""
    sec = 3.6; t = t_axis(sec); density = np.minimum(t / .35, 1) * np.exp(-np.maximum(t - 1.3, 0) / .9)
    n = len(t); hits = np.zeros(n); count = 2600
    idx = RNG.choice(n, size=count, p=density / density.sum()); np.add.at(hits, idx, RNG.uniform(.3, 1.0, count))
    k = int(.04 * SR); tk = np.arange(k) / SR; kernel = RNG.standard_normal(k) * np.exp(-tk / .007)
    spec = np.fft.rfft(kernel); f = np.fft.rfftfreq(k, 1 / SR); kernel = np.fft.irfft(spec * ((f > 1000) & (f < 5000)), k)
    return fade(norm(np.convolve(hits, kernel)[:n], .7), .01, .3)

def crowd_whistles():
    """Sifflets du public (bronca, gain de temps) : nappe de sifflets aigus, sans huée grave."""
    sec = 4.2; t = t_axis(sec); out = np.zeros_like(t)
    for _ in range(70):
        t0 = RNG.uniform(0, 2.9); d = RNG.uniform(.6, 1.6); f0 = RNG.uniform(2100, 3900); m = (t >= t0) & (t < t0 + d)
        tt = t[m] - t0; ph = 2 * np.pi * np.cumsum(f0 * (1 + .05 * np.sin(np.pi * tt / d)) + 70 * np.sin(2 * np.pi * RNG.uniform(14, 28) * tt)) / SR
        out[m] += np.sin(ph) * np.sin(np.pi * tt / d) ** .7 * RNG.uniform(.08, .22)
    out += .08 * np.abs(out).max() * band_noise(sec, 400, 2500, 0.3) * np.minimum(t / .4, 1) * np.minimum((sec - t) / 1.0, 1)
    return fade(norm(out, .65), .02, .5)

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
# Sons à graine propre : `make_audio.py <dossier> --ambiance` n'écrit que ceux-là (les fichiers d'origine ne sont pas régénérés).
AMBIANCE = [("tl_chant_push", chant_push, 1, 1), ("tl_chant_hymn", chant_hymn, 1, 1), ("tl_chant_away", chant_away, 1, 1),
            ("tl_crowd_ooh", crowd_ooh, 1, 1), ("tl_crowd_applause", crowd_applause, 1, 1), ("tl_crowd_whistles", crowd_whistles, 1, 1)]
if __name__ == "__main__":
    if "--ambiance" not in sys.argv:
        for name, fn, load, q in SOUNDS: write(name, fn(), 2 if load != 0 else 3, load, .5 if q == 1 else .4)
    for name, fn, load, q in AMBIANCE: seeded(name); write(name, fn(), 2, load, .5)
