# Videos libres de Wikimedia Commons pour tools/PoseCapture (le poste des agents n'atteint pas Commons : lance par la CI).
#   python commons.py search <rapport> "<recherche>" ...   liste des videos trouvees : licence, auteur, duree, taille, vignette
#   python commons.py fetch <sources.json> <dossier>       telecharge les fichiers de sources.json dont la licence est admise
# Licences admises : domaine public, CC0, CC BY (toutes versions). Tout le reste est refuse (CC BY-SA compris : partage a l'identique).
import sys, os, json, re, time, shutil, urllib.request, urllib.parse, urllib.error
API = 'https://commons.wikimedia.org/w/api.php'
UA = {'User-Agent': 'TouchlinePoseCapture/1.0 (GitHub Actions; python-urllib)'}
def allowed(short):
    s = (short or '').strip().lower()
    return s in ('cc0', 'public domain', 'pd') or s.startswith('cc0') or (s.startswith('cc by ') and not s.startswith('cc by-') ) or re.fullmatch(r'cc by \d\.\d( \w+)?', s) is not None
def call(params):
    params = dict(params, format='json', formatversion='2')
    for wait in (2, 20, 60, 0):  # Commons limite le debit (429) : pause entre les appels, nouvel essai
        time.sleep(2)
        try:
            with urllib.request.urlopen(urllib.request.Request(API + '?' + urllib.parse.urlencode(params), headers=UA), timeout=60) as r: return json.load(r)
        except urllib.error.HTTPError as e:
            if e.code != 429 or not wait: raise
            time.sleep(wait)
def info(titles):
    out = []
    for i in range(0, len(titles), 20):
        d = call({'action': 'query', 'titles': '|'.join(titles[i:i + 20]), 'prop': 'videoinfo', 'viprop': 'url|size|extmetadata|mime', 'viurlwidth': '320'})
        for p in d.get('query', {}).get('pages', []):
            ii = (p.get('videoinfo') or [None])[0]
            if not ii: continue
            m = ii.get('extmetadata', {})
            g = lambda k: re.sub(r'<[^>]+>', '', m.get(k, {}).get('value', '')).strip()
            out.append({'title': p['title'], 'url': ii['url'], 'mime': ii.get('mime'), 'width': ii.get('width'), 'height': ii.get('height'), 'duration': ii.get('duration'),
                        'size': ii.get('size'), 'thumb': ii.get('thumburl'), 'license': g('LicenseShortName'), 'author': g('Artist')[:120], 'credit': g('Credit')[:120],
                        'page': ii.get('descriptionurl'), 'ok': allowed(g('LicenseShortName'))})
    return out
done = {}
def get(url, path):
    if url in done: shutil.copyfile(done[url], path); return  # un meme fichier decoupe en plusieurs extraits n'est telecharge qu'une fois
    for wait in (30, 90, 180, 0):
        time.sleep(3)
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=300) as r, open(path, 'wb') as f: f.write(r.read())
            done[url] = path; return
        except urllib.error.HTTPError as e:
            if e.code != 429 or not wait: raise
            time.sleep(wait)
if sys.argv[1] == 'search':
    report = sys.argv[2]; os.makedirs(report, exist_ok=True); titles = []
    for q in sys.argv[3:]:
        if q.startswith('Category:'):  # membres d'une categorie (fichiers)
            d = call({'action': 'query', 'list': 'categorymembers', 'cmtitle': q, 'cmtype': 'file', 'cmlimit': '300'}); hits = d.get('query', {}).get('categorymembers', [])
        else:
            d = call({'action': 'query', 'list': 'search', 'srsearch': q + ' filetype:video', 'srnamespace': '6', 'srlimit': '40'}); hits = d.get('query', {}).get('search', [])
        print(q, ':', len(hits))
        for h in hits:
            if h['title'] not in titles and h['title'].lower().endswith(('.webm', '.ogv', '.mp4', '.mov')): titles.append(h['title'])
    print('titres trouves', len(titles)); rows = info(titles); print('avec informations', len(rows)); rows = [r for r in rows if (r['mime'] or '').startswith('video') and (r['duration'] or 0) < 240]
    lines = ['| # | Fichier | Licence | Admise | Duree (s) | Taille | Auteur |', '|---|---|---|---|---:|---|---|']
    for i, r in enumerate(rows):
        lines.append('| %d | [%s](%s) | %s | %s | %.0f | %sx%s | %s |' % (i, r['title'], r['page'], r['license'], 'oui' if r['ok'] else 'non', r['duration'] or 0, r['width'], r['height'], r['author']))
        if r['ok'] and r['thumb']:
            try: get(r['thumb'], os.path.join(report, 'thumb-%03d.jpg' % i))
            except Exception as e: print('vignette', i, e)
    try:  # planche des vignettes admises, numerotees comme le tableau
        import cv2, numpy as np, glob
        tiles = []
        for f in sorted(glob.glob(os.path.join(report, 'thumb-*.jpg'))):
            im = cv2.imread(f)
            if im is None: continue
            im = cv2.resize(im, (240, 135)); cv2.putText(im, f[-7:-4], (4, 22), cv2.FONT_HERSHEY_SIMPLEX, .7, (0, 255, 255), 2); tiles.append(im); os.remove(f)
        while len(tiles) % 6: tiles.append(np.zeros((135, 240, 3), np.uint8))
        if tiles: cv2.imwrite(os.path.join(report, 'thumbs.jpg'), np.vstack([np.hstack(tiles[k:k + 6]) for k in range(0, len(tiles), 6)]), [cv2.IMWRITE_JPEG_QUALITY, 70])
    except Exception as e: print('planche', e)
    open(os.path.join(report, 'search.md'), 'w').write('\n'.join(lines) + '\n'); print('\n'.join(lines))
else:
    src = json.load(open(sys.argv[2])); out = sys.argv[3]; os.makedirs(out, exist_ok=True); credits = []
    rows = {r['title']: r for r in info([s['title'] for s in src if s.get('title')])}
    for s in src:
        r = rows.get(s.get('title'))
        if not r: print('introuvable', s.get('title')); continue
        if not r['ok']: print('REFUSE (licence %s) %s' % (r['license'], r['title'])); continue
        path = os.path.join(out, s['name'] + os.path.splitext(urllib.parse.urlparse(r['url']).path)[1]); get(r['url'], path)
        credits.append('%s : %s, %s, %s, %s' % (s['name'], r['title'], r['author'], r['license'], r['page'])); print('ok', path, r['license'])
    open(os.path.join(out, 'credits.txt'), 'w').write('\n'.join(credits) + '\n')
