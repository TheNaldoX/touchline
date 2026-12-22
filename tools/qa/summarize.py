#!/usr/bin/env python3
"""Résume les lignes TL_QA_* du journal en metrics.txt (relatif : l'émulateur est plus lent qu'un vrai téléphone)."""
import re, sys, glob, os
out = sys.argv[1]
def kv(line):
    return dict(re.findall(r'(\w+)=(\S+)', line.split('TL_QA_', 1)[1]))
res = []
for pass_ in ('unfolded', 'folded'):
    p = os.path.join(out, f'logcat-{pass_}.txt')
    if not os.path.exists(p):
        continue
    lines = [l for l in open(p, errors='replace') if 'TL_QA_' in l]
    res.append(f'=== {pass_} ===')
    summary = [l for l in lines if 'TL_QA_SUMMARY' in l]
    if not summary:
        res.append('Pas de résumé (parcours interrompu).')
    for l in summary:
        d = kv(l)
        res.append(f"images {d.get('frames')} · fps p50 {d.get('fps_p50')} · fps p5 {d.get('fps_p5')} · p99 {d.get('p99_ms')} ms · max {d.get('max_ms')} ms")
        res.append(f"à-coups >50 ms : {d.get('hitch50')} · >100 ms : {d.get('hitch100')}")
        res.append(f"images avec GC : {d.get('gc_frame_share')} des images, {d.get('hitch_with_gc_share')} des à-coups >50 ms (si proches : le GC n'explique pas)")
        res.append(f"allocation moyenne : {d.get('alloc_kb_per_hitch')} Ko par image à-coup contre {d.get('alloc_kb_per_normal')} Ko par image normale")
    res.append('Contextes (écran ou minute de match), triés par à-coups :')
    for l in [l for l in lines if 'TL_QA_CTX' in l][:14]:
        d = kv(l)
        res.append(f"  {d['name']:<22} {d['frames']:>5} im  p50 {d['fps_p50']:>5}  p5 {d['fps_p5']:>5}  max {d['max_ms']:>5} ms  >50: {d['hitch50']:>3}  >100: {d['hitch100']:>3}  GC: {d['hitch_with_gc']}/{d['gc_frames']}  {d['alloc_kb_per_frame']} Ko/im")
    res.append('Pires à-coups :')
    for l in [l for l in lines if 'TL_QA_TOP' in l]:
        d = kv(l); res.append(f"  t={d['t']}s {d['dt']} ctx={d['ctx']} gc={d['gcd']} alloc={d['alloc_kb']} Ko main={d['main']}")
    for l in [l for l in lines if 'TL_QA_START' in l or 'TL_QA_ERROR' in l or 'TL_QA_REPORT' in l or 'TL_QA_PROFILER' in l or 'TL_QA_BENCH' in l]:
        res.append('  ' + l.split('TL_QA_', 1)[1].strip())
    res.append('')
if os.path.exists(os.path.join(out, 'result.txt')):
    res.append('Résultat des passes :'); res.append(open(os.path.join(out, 'result.txt')).read())
open(os.path.join(out, 'metrics.txt'), 'w').write('\n'.join(res) + '\n')
print('\n'.join(res))
