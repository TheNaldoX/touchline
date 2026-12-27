#!/usr/bin/env python3
"""Compare le moteur de match a des donnees de suivi reelles, avec les memes mesures des deux cotes.

Reel : Metrica Sports sample-data (https://github.com/metrica-sports/sample-data), matchs 1 et 2 (CSV, 25 Hz,
anonymises). Les donnees ne sont pas dans ce depot : les cloner a cote et passer le dossier `data`.
Moteur : `cd tools/Calibration && dotnet run -c Release -- --track 8 1 <dossier>`.

  python3 compare.py --real <sample-data/data> --engine <dossier> [--engine <dossier2> ...]

Les deux sources sont ramenees a 5 Hz (moyenne de position par fenetre de 0,2 s), terrain 105 x 68 m centre,
et seules les periodes de jeu en cours comptent. Possession : camp du dernier joueur a moins de 1,5 m du ballon.
"""
import argparse, csv, glob, os, sys
import numpy as np

HZ = 5.0
DT = 1.0 / HZ

class Match:
    """pos[T,P,2] m (nan hors terrain), ball[T,2], live[T] bool, team[P] 0/1, keeper[P] bool,
    attack[T,2] sens d'attaque (+1/-1) de chaque camp, passes: liste (t_depart, t_arrivee, de, vers) en indices 5 Hz."""
    pass

def block_mean(a, k):
    n = (a.shape[0] // k) * k
    a = a[:n].reshape((n // k, k) + a.shape[1:])
    with np.errstate(all='ignore'):
        return np.nanmean(a, axis=1)

def load_metrica(folder):
    name = os.path.basename(folder.rstrip('/'))
    def read(side):
        f = os.path.join(folder, f'{name}_RawTrackingData_{side}_Team.csv')
        rows = list(csv.reader(open(f)))
        head = rows[2]
        ids = [h for h in head[3:-2] if h]
        data = np.array([[float(v) if v not in ('', 'NaN') else np.nan for v in r] for r in rows[3:]])
        return ids, data
    hid, h = read('Home'); aid, a = read('Away')
    n = min(len(h), len(a)); h, a = h[:n], a[:n]
    period = h[:, 0]
    P = len(hid) + len(aid)
    pos = np.full((n, P, 2), np.nan)
    for j in range(len(hid)): pos[:, j] = h[:, 3 + 2 * j:5 + 2 * j]
    for j in range(len(aid)): pos[:, len(hid) + j] = a[:, 3 + 2 * j:5 + 2 * j]
    ball = h[:, -2:].copy()
    pos[..., 0] = pos[..., 0] * 105 - 52.5; pos[..., 1] = pos[..., 1] * 68 - 34
    ball[:, 0] = ball[:, 0] * 105 - 52.5; ball[:, 1] = ball[:, 1] * 68 - 34
    m = Match(); k = 5  # 25 Hz -> 5 Hz
    m.pos = block_mean(pos, k); m.ball = block_mean(ball, k)
    m.period = period[:(n // k) * k:k]
    m.live = ~np.isnan(m.ball[:, 0])
    m.team = np.array([0] * len(hid) + [1] * len(aid))
    ids = hid + aid
    # gardien : joueur le plus pres d'une ligne de but au coup d'envoi ; sens d'attaque par periode
    first = np.nanmean(m.pos[:50], axis=0)
    m.keeper = np.zeros(P, bool); m.attack = np.zeros((len(m.pos), 2))
    for t in (0, 1):
        idx = [i for i in range(P) if m.team[i] == t and not np.isnan(first[i, 0])]
        g = max(idx, key=lambda i: abs(first[i, 0])); m.keeper[g] = True
        for p in (1, 2):
            sel = m.period == p
            gx = np.nanmean(m.pos[sel, g, 0][:200])
            m.attack[sel, t] = -np.sign(gx)
    # passes reussies (evenement PASS)
    m.passes = []
    for r in csv.DictReader(open(os.path.join(folder, f'{name}_RawEventsData.csv'))):
        if r['Type'] == 'PASS' and r['To'] in ids and r['From'] in ids:
            m.passes.append((int(r['Start Frame']) // k, int(r['End Frame']) // k, ids.index(r['From']), ids.index(r['To'])))
    m.failed = sum(1 for r in csv.DictReader(open(os.path.join(folder, f'{name}_RawEventsData.csv'))) if r['Type'] == 'BALL LOST' and ('INTERCEPTION' in r['Subtype'] or r['Subtype'] in ('', 'HEAD', 'CROSS', 'GOAL KICK', 'DEEP BALL', 'THROUGH BALL-DEEP BALL')))
    m.label = name
    return m

def load_engine(track):
    lines = open(track).read().split('\n')
    actors = [tuple(map(int, x.split(':'))) for x in lines[0].split()[1:]]
    data = np.array([[float(v) for v in l.split(',')] for l in lines[1:] if l])
    k = 2  # 10 Hz -> 5 Hz
    n = (len(data) // k) * k; data = data[:n]
    m = Match()
    P = len(actors)
    pos = data[:, 8:8 + 2 * P].reshape(n, P, 2)
    m.pos = block_mean(pos, k); m.ball = block_mean(data[:, 5:7], k)
    m.period = data[::k, 1]; m.live = (data[::k, 2] > 0) & (data[1::k, 2] > 0)
    d0 = data[::k, 3]; m.attack = np.stack([d0, -d0], axis=1)
    m.team = np.array([a[0] for a in actors]); m.keeper = np.array([a[1] == 0 for a in actors])
    owner = data[:, 4].astype(int); clock = data[:, 0]; per = data[:, 1]
    row = {(per[i], round(clock[i], 1)): i for i in range(n)}
    m.passes = []; total = 0
    for l in open(track.replace('-tracking', '-events')):
        c = l.strip().split(',')
        if len(c) < 6 or c[2] not in ('pass', 'through', 'cross', 'switch', 'cutback'): continue
        total += 1
        i = row.get((float(c[1]), round(float(c[0]), 1)))
        if i is None: continue
        frm, to = int(c[4]), int(c[5])
        if frm < 0 or to < 0: continue
        for j in range(i + 1, min(n, i + 80)):   # arrivee : le receveur devient porteur (8 s au plus)
            if owner[j] == to: m.passes.append((i // k, j // k, frm, to)); break
            if owner[j] >= 0 and owner[j] != frm: break
    m.failed = total - len(m.passes)
    m.label = os.path.basename(track)
    return m

def pct(a, q): return float(np.nanpercentile(a, q)) if len(a) else float('nan')

def measure(m):
    r = {}
    T, P, _ = m.pos.shape
    field = ~m.keeper
    v = np.full((T, P, 2), np.nan); v[1:] = (m.pos[1:] - m.pos[:-1]) / DT
    cut = np.zeros(T, bool); cut[1:] = (m.period[1:] != m.period[:-1]); v[cut] = np.nan
    sp = np.linalg.norm(v, axis=2)
    sp[sp > 12] = np.nan  # saut de mesure ou remplacement
    live = m.live.copy(); live[1:] &= m.live[:-1]
    minutes_live = live.sum() * DT / 60
    r['jeu en cours (min)'] = minutes_live
    s = sp[live][:, field]; s = s[~np.isnan(s)]
    edges = [2, 4, 5.5, 7]
    band = np.histogram(s, [0] + edges + [99])[0] / len(s) * 100
    for nme, b in zip(['marche <2', 'trot 2-4', 'course 4-5,5', 'rapide 5,5-7', 'sprint >7'], band): r[f'vitesse, part du temps {nme} m/s (%)'] = b
    r['vitesse moyenne joueur de champ (m/s)'] = s.mean()
    r['vitesse p95 (m/s)'] = pct(s, 95); r['vitesse max p99,9 (m/s)'] = pct(s, 99.9)
    # distance par joueur de champ, ramenee a 90 min de presence (jeu et arrets)
    all_s = sp[:, field]; present = (~np.isnan(all_s)).sum() * DT
    r['distance par joueur de champ sur 90 min (km)'] = np.nansum(all_s) * DT / present * 5400 / 1000
    # accelerations le long de la vitesse
    acc = np.full((T, P), np.nan); acc[1:] = (sp[1:] - sp[:-1]) / DT
    a = acc[live][:, field]; a = a[~np.isnan(a)]
    r['acceleration p95 (m/s2)'] = pct(a, 95); r['acceleration p99 (m/s2)'] = pct(a, 99)
    r['freinage p95 (m/s2)'] = -pct(a, 5); r['freinage p99 (m/s2)'] = -pct(a, 1)
    r['part du temps a plus de 3 m/s2, acceleration ou freinage (%)'] = (np.abs(a) > 3).mean() * 100
    # changements d'allure : demi-cycles d'au moins 3 m/s en moins de 2,5 s (meme definition que --natural)
    half = 0; mins = 0
    for p in np.where(field)[0]:
        x = sp[:, p]; ok = live & ~np.isnan(x); mins += ok.sum() * DT / 60
        ext_v = None; ext_t = 0; up = None; last_t = -1e9
        for t in np.where(ok)[0]:
            val = x[t]
            if ext_v is None or t - ext_t > 2.5 * HZ + 60 * HZ: ext_v, ext_t, up = val, t, None
            if up is None:
                if abs(val - ext_v) >= .3: up = val > ext_v
                continue
            if (up and val >= ext_v) or (not up and val <= ext_v): ext_v, ext_t = val, t; continue
            if abs(val - ext_v) >= .6:  # retournement confirme
                # amplitude du demi-cycle precedent
                if getattr(measure, '_prev', None) is not None:
                    pv, pt = measure._prev
                    if abs(ext_v - pv) >= 3 and (ext_t - pt) * DT < 2.5: half += 1
                measure._prev = (ext_v, ext_t); ext_v, ext_t, up = val, t, not up
        measure._prev = None
    r['changements d allure >= 3 m/s en < 2,5 s, par joueur et 90 min de jeu en cours'] = half / mins * 90 if mins else float('nan')
    # possession : dernier joueur a moins de 1,5 m du ballon
    d = np.linalg.norm(m.pos - m.ball[:, None, :], axis=2); d[np.isnan(d)] = 1e9
    near = d.argmin(axis=1); nd = d.min(axis=1)
    holder = np.full(T, -1); side = np.full(T, -1); cur = -1
    for t in range(T):
        if not m.live[t]: cur = -1
        elif nd[t] < 1.5: cur = near[t]
        holder[t] = cur; side[t] = m.team[cur] if cur >= 0 else -1
    # durees de possession d'equipe et de joueur
    runs = []; t0 = 0
    for t in range(1, T + 1):
        if t == T or side[t] != side[t0]:
            if side[t0] >= 0: runs.append((t - t0) * DT)
            t0 = t
    runs = np.array(runs)
    r['possession d equipe : duree mediane (s)'] = pct(runs, 50); r['possession d equipe : duree moyenne (s)'] = runs.mean(); r['possession d equipe : p90 (s)'] = pct(runs, 90)
    r['possessions d equipe par 10 min de jeu'] = len(runs) / minutes_live * 10
    # ballon tenu de pres par un joueur (suite d'images ou il reste a moins de 1,5 m)
    holds = []; t0 = None
    for t in range(T):
        on = m.live[t] and nd[t] < 1.5
        if on and t0 is not None and near[t] == near[t0]: continue
        if t0 is not None: holds.append((t - t0) * DT); t0 = None
        if on: t0 = t
    holds = np.array([h for h in holds if h >= .4])
    r['ballon au pied d un joueur : duree mediane (s)'] = pct(holds, 50); r['ballon au pied : p90 (s)'] = pct(holds, 90)
    # forme des equipes : longueur, largeur, lignes (4 plus bas, 2 plus hauts, le reste), selon la possession
    out = {k: [] for k in ('len_def', 'wid_def', 'len_att', 'wid_att', 'dm_def', 'ma_def', 'dm_att', 'ma_att', 'line_def', 'line_att')}
    for t in range(0, T, 5):
        if not live[t] or side[t] < 0: continue
        for team in (0, 1):
            idx = np.where((m.team == team) & field & ~np.isnan(m.pos[t, :, 0]))[0]
            if len(idx) < 9: continue
            depth = np.sort(m.pos[t, idx, 0] * m.attack[t, team]); y = m.pos[t, idx, 1]
            k = 'att' if side[t] == team else 'def'
            out['len_' + k].append(depth[-1] - depth[0]); out['wid_' + k].append(y.max() - y.min())
            back, mid, front = depth[:4].mean(), depth[4:-2].mean(), depth[-2:].mean()
            out['dm_' + k].append(mid - back); out['ma_' + k].append(front - mid); out['line_' + k].append(back + 52.5)
    r['sans ballon : longueur du bloc (m)'] = np.mean(out['len_def']); r['sans ballon : largeur du bloc (m)'] = np.mean(out['wid_def'])
    r['sans ballon : ecart defense-milieu (m)'] = np.mean(out['dm_def']); r['sans ballon : ecart milieu-attaque (m)'] = np.mean(out['ma_def'])
    r['sans ballon : hauteur de la ligne de 4 (m du but)'] = np.mean(out['line_def'])
    r['avec ballon : longueur du bloc (m)'] = np.mean(out['len_att']); r['avec ballon : largeur du bloc (m)'] = np.mean(out['wid_att'])
    r['avec ballon : ecart defense-milieu (m)'] = np.mean(out['dm_att']); r['avec ballon : ecart milieu-attaque (m)'] = np.mean(out['ma_att'])
    r['avec ballon : hauteur de la ligne de 4 (m du but)'] = np.mean(out['line_att'])
    # courses sans ballon de l'equipe qui a le ballon
    hs = 0; sprints = 0; team_min = 0; moving = []
    for p in np.where(field)[0]:
        x = sp[:, p]; own = live & (side == m.team[p]) & (holder != p) & ~np.isnan(x)
        team_min += own.sum() * DT / 60
        fast = own & (x > 5.5); run = 0; peak = 0
        for t in range(T):
            if fast[t]: run += 1; peak = max(peak, x[t])
            else:
                if run >= HZ: hs += 1; sprints += peak > 7
                run = 0; peak = 0
    r['courses sans ballon > 5,5 m/s d au moins 1 s, par coequipier et 10 min de possession'] = hs / team_min * 10
    r['dont sprints > 7 m/s'] = sprints / team_min * 10
    att_sp = []; def_sp = []
    for team in (0, 1):
        cols = np.where((m.team == team) & field)[0]
        a_ = sp[live & (side == team)][:, cols]; d_ = sp[live & (side == 1 - team)][:, cols]
        att_sp.append(a_[~np.isnan(a_)]); def_sp.append(d_[~np.isnan(d_)])
    att_sp = np.concatenate(att_sp); def_sp = np.concatenate(def_sp)
    r['equipe avec ballon : vitesse moyenne (m/s)'] = att_sp.mean(); r['equipe avec ballon : part a l arret < 0,6 m/s (%)'] = (att_sp < .6).mean() * 100
    r['equipe sans ballon : vitesse moyenne (m/s)'] = def_sp.mean(); r['equipe sans ballon : part a l arret < 0,6 m/s (%)'] = (def_sp < .6).mean() * 100
    # pressing : adversaire le plus proche du ballon tenu, nombre d'adversaires a 5 et 10 m
    nearest = []; in5 = []; in10 = []
    for t in range(0, T, 2):
        if not live[t] or holder[t] < 0 or nd[t] > 1.5: continue
        opp = (m.team != m.team[holder[t]]) & field
        dd = d[t, opp]; dd = dd[dd < 1e8]
        if len(dd) == 0: continue
        nearest.append(dd.min()); in5.append((dd < 5).sum()); in10.append((dd < 10).sum())
    r['pressing : adversaire le plus proche du porteur, mediane (m)'] = pct(nearest, 50)
    r['pressing : porteur avec un adversaire a moins de 2 m (%)'] = (np.array(nearest) < 2).mean() * 100
    r['pressing : adversaires a moins de 5 m du porteur'] = np.mean(in5); r['pressing : adversaires a moins de 10 m du porteur'] = np.mean(in10)
    # passes reussies : longueur, direction, vitesse du ballon, delai reception -> passe
    L = []; ang = []; bs = []
    for (a0, a1, f, to) in m.passes:
        if a0 >= T or a1 >= T or a1 <= a0: continue
        p0 = m.pos[a0, f]; p1 = m.pos[a1, to]
        if np.isnan(p0).any() or np.isnan(p1).any(): continue
        dv = (p1 - p0); ln = np.linalg.norm(dv)
        if ln < 1: continue
        L.append(ln); ang.append(np.degrees(np.arctan2(abs(dv[1]), dv[0] * m.attack[a0, m.team[f]])))
        bs.append(ln / max((a1 - a0) * DT, .2))
    L = np.array(L); ang = np.array(ang)
    r['passes reussies par 10 min de jeu'] = len(L) / minutes_live * 10
    r['passes reussies (%) (ratees : pertes sur passe)'] = len(m.passes) / max(1, len(m.passes) + m.failed) * 100
    r['passe : longueur mediane (m)'] = pct(L, 50); r['passes courtes < 10 m (%)'] = (L < 10).mean() * 100
    r['passes moyennes 10-25 m (%)'] = ((L >= 10) & (L < 25)).mean() * 100; r['passes longues > 25 m (%)'] = (L >= 25).mean() * 100
    r['passes vers l avant, moins de 45 deg (%)'] = (ang < 45).mean() * 100; r['passes laterales 45-135 deg (%)'] = ((ang >= 45) & (ang <= 135)).mean() * 100
    r['passes en retrait (%)'] = (ang > 135).mean() * 100
    r['passe : vitesse moyenne du ballon, mediane (m/s)'] = pct(bs, 50)
    by = {}
    for (a0, a1, f, to) in sorted(m.passes): by.setdefault(f, []).append(a0)
    gaps = []
    for (a0, a1, f, to) in m.passes:
        nxt = [x for x in by.get(to, []) if x >= a1]
        if nxt and (nxt[0] - a1) * DT < 15 and m.live[a1:nxt[0] + 1].all(): gaps.append((nxt[0] - a1) * DT)
    gaps = np.array(gaps)
    r['reception -> passe suivante : mediane (s)'] = pct(gaps, 50); r['reception -> passe : p25 (s)'] = pct(gaps, 25); r['reception -> passe : p75 (s)'] = pct(gaps, 75)
    r['passes en une touche, moins de 0,6 s (%)'] = (gaps < .6).mean() * 100; r['conservation de plus de 4 s avant la passe (%)'] = (gaps > 4).mean() * 100
    return r

def average(rs): return {k: float(np.nanmean([r[k] for r in rs])) for k in rs[0]}

if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('--real'); ap.add_argument('--engine', action='append', default=[]); ap.add_argument('--tsv')
    a = ap.parse_args(); cols = []
    if a.real:
        rs = [measure(load_metrica(os.path.join(a.real, g))) for g in ('Sample_Game_1', 'Sample_Game_2')]
        cols.append(('reel (Metrica, 2 matchs)', average(rs))); cols.append(('reel match 1', rs[0])); cols.append(('reel match 2', rs[1]))
    for e in a.engine:
        rs = [measure(load_engine(f)) for f in sorted(glob.glob(os.path.join(e, '*-tracking.csv')))]
        cols.append((f'moteur {os.path.basename(e.rstrip("/"))} ({len(rs)} matchs)', average(rs)))
    keys = list(cols[0][1].keys())
    print('| Mesure | ' + ' | '.join(c[0] for c in cols) + ' |'); print('|---|' + '---:|' * len(cols))
    for k in keys: print(f'| {k} | ' + ' | '.join(f'{c[1][k]:.2f}' for c in cols) + ' |')
