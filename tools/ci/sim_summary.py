#!/usr/bin/env python3
"""Résumé combiné de la simulation CI. Usage : sim_summary.py <dossier> <nom> ; lit calib-seed-*.txt, coretests.txt,
seasonsim.txt, matchup.txt (facultatif) et écrit summary.md dans le dossier."""
import re, sys, glob, os

d, name = sys.argv[1], sys.argv[2]
num = lambda s: float(s.replace(",", ".").replace(" ", "").replace(" ", ""))
rd = lambda p: open(p, encoding="utf-8", errors="replace").read() if os.path.exists(p) else ""
out = [f"# Simulation `{name}`", ""]

# CoreTests
ct = rd(f"{d}/coretests.txt").strip().splitlines()
res = [l for l in ct if "tests réussis" in l]
fails = [l for l in ct if l.startswith("ÉCHEC")]
out += ["## CoreTests", "", (res[-1] if res else "Aucun résultat (voir coretests.txt)") + (f" ; {len(fails)} échec(s)" if fails else ""), ""]
out += [f"- {l[:300]}" for l in fails[:15]] + ([""] if fails else [])

# Calibration : moyenne sur les graines
files = sorted(glob.glob(f"{d}/calib-seed-*.txt"))
stats, ranges, fav, curve, ns = {}, {}, {"vic": [], "poss": []}, {}, []
for f in files:
    t = rd(f)
    m = re.search(r"Matchs : (\d+) \(erreurs : (\d+)\)", t)
    if not m: continue
    ns.append((int(m.group(1)), int(m.group(2))))
    for r in re.finditer(r"^\| ([^|]+?) \| ([\d,\.]+) \| [\d,\.]+ \| ([^|]+?) \|$", t, re.M):
        stats.setdefault(r.group(1), []).append(num(r.group(2))); ranges[r.group(1)] = r.group(3)
    m = re.search(r"victoires ([\d,]+) %, nuls [\d,]+ %, possession ([\d,]+) %", t)
    if m: fav["vic"].append(num(m.group(1))); fav["poss"].append(num(m.group(2)))
    for r in re.finditer(r"^\| (\d+–\d+|\d+–\+) \| (\d+) \| ([\d,\.-]+) \| ([\d,\.-]+) \| [\d,\.-]+ \| ([\d,\.-]+) \| ([\d,\.-]+) \|", t, re.M):
        c = curve.setdefault(r.group(1), [0, 0, 0, 0, 0]); n = int(r.group(2))
        c[0] += n; c[1] += n * num(r.group(3)); c[2] += n * num(r.group(4)); c[3] += n * num(r.group(5)); c[4] += n * num(r.group(6))
tot = sum(n for n, _ in ns); errs = sum(e for _, e in ns)
out += [f"## Calibration ({len(ns)} graines, {tot} matchs, {errs} erreurs)", ""]
def mark(v, rng):
    m = re.match(r"^(?:~)?([\d,]+)(?: – ([\d,]+))?$", rng.strip())
    if not m or not m.group(2): return ""
    lo, hi = num(m.group(1)), num(m.group(2))
    return "OK" if lo <= v <= hi else ("BAS" if v < lo else "HAUT")
out += ["| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |", "|---|---:|---|---|---|"]
for k, v in stats.items():
    avg = sum(v) / len(v)
    out.append(f"| {k} | {avg:.2f} | {' / '.join(f'{x:.2f}' for x in v)} | {ranges[k]} | {mark(avg, ranges[k])} |")
if fav["vic"]:
    for lab, key, rng in (("Victoires du favori (écart >= 3 pts) %", "vic", "52 – 62"), ("Possession du favori %", "poss", "52 – 62")):
        v = fav[key]; avg = sum(v) / len(v)
        out.append(f"| {lab} | {avg:.1f} | {' / '.join(f'{x:.1f}' for x in v)} | {rng} | {mark(avg, rng)} |")
out += ["", "### Courbe force vers résultat (cumul des graines)", "", "| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |", "|---|---:|---:|---:|---:|---:|"]
for k, c in sorted(curve.items(), key=lambda kv: int(kv[0].split("–")[0])):
    if c[0]: out.append(f"| {k} | {c[0]} | {c[1]/c[0]:.1f} | {c[2]/c[0]:.1f} | {c[3]/c[0]:.2f} | {c[4]/c[0]:.2f} |")
out += [""]

# SeasonSim
ss = rd(f"{d}/seasonsim.txt").splitlines()
key = [l for l in ss if re.match(r"^(Base|Club|ARRÊT|ÉCHEC|Changements|\d+ matchs joués)|^\s+Front Office|Exception|Unhandled", l)]
out += ["## SeasonSim (2 saisons)", "", "```"] + [l[:240] for l in (key or ss[-15:])[:30]] + ["```", ""]

mu = rd(f"{d}/matchup.txt").strip().splitlines()
if mu: out += ["## Matchup (fin de sortie)", "", "```"] + [l[:200] for l in mu[-40:]] + ["```", ""]

# Matchup Mentalité apparié (ment-seed-*.csv : deux lignes par affiche, valeur basse puis haute) : cumul de toutes les graines.
mf = sorted(glob.glob(f"{d}/ment-seed-*.csv"))
if mf:
    import csv, math
    lo, hi, per = [], [], []
    for f in mf:
        rows = list(csv.DictReader(open(f, encoding="utf-8")))
        a, b = rows[0::2], rows[1::2]
        lo += a; hi += b
        dd = [float(y["Différence de buts"]) - float(x["Différence de buts"]) for x, y in zip(a, b)]
        per.append(sum(dd) / len(dd))
    n = len(lo)
    out += [f"## Mentalité {lo[0]['valeur']} vers {hi[0]['valeur']} ({len(mf)} graines, {n} affiches appariées)", "",
            "| Mesure | Bas | Haut | Différence ± IC95 |", "|---|---:|---:|---:|"]
    for k in [c for c in lo[0] if c not in ("consigne", "valeur", "domicile", "exterieur", "graine")]:
        x = [float(r[k]) for r in lo]; y = [float(r[k]) for r in hi]; df = [q - p for p, q in zip(x, y)]
        mean = sum(df) / n; half = 1.96 * math.sqrt(sum((v - mean) ** 2 for v in df) / (n - 1) / n)
        out.append(f"| {k} | {sum(x)/n:.2f} | {sum(y)/n:.2f} | {mean:+.3f} ± {half:.3f} |")
    out += ["", "Différence de buts par graine : " + " / ".join(f"{v:+.2f}" for v in per), ""]
    for f in mf: os.remove(f)
open(f"{d}/summary.md", "w", encoding="utf-8").write("\n".join(out))
print("\n".join(out))
