# Estimation de pose 3D d'une video, sur CPU, avec MediaPipe Pose Landmarker (Apache 2.0).
# Usage : python pose_capture.py <video> <modele .task> <dossier de sortie> [debut_s fin_s]
# Sorties : <nom>.json (par image : temps, 33 points monde en metres autour du milieu des hanches, visibilite, points image),
#           <nom>-sheet.jpg (planche : images de la video avec le squelette detecte, et le squelette 3D vu de cote et de face).
import sys, os, json, cv2, numpy as np, mediapipe as mp
video, model, out = sys.argv[1], sys.argv[2], sys.argv[3]
t0 = float(sys.argv[4]) if len(sys.argv) > 4 else 0; t1 = float(sys.argv[5]) if len(sys.argv) > 5 else 1e9
name = os.path.splitext(os.path.basename(video))[0]; os.makedirs(out, exist_ok=True)
opt = mp.tasks.vision.PoseLandmarkerOptions(base_options=mp.tasks.BaseOptions(model_asset_path=model), running_mode=mp.tasks.vision.RunningMode.VIDEO, num_poses=1)
BONES = [(11,12),(11,13),(13,15),(12,14),(14,16),(11,23),(12,24),(23,24),(23,25),(25,27),(27,29),(29,31),(27,31),(24,26),(26,28),(28,30),(30,32),(28,32),(0,11),(0,12)]
cap = cv2.VideoCapture(video); fps = cap.get(cv2.CAP_PROP_FPS) or 30; frames = []; keep = []
with mp.tasks.vision.PoseLandmarker.create_from_options(opt) as lm:
    i = 0
    while True:
        ok, bgr = cap.read()
        if not ok: break
        t = i / fps; i += 1
        if t < t0 or t > t1: continue
        res = lm.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)), int(t * 1000))
        if not res.pose_world_landmarks: frames.append({'t': round(t, 4), 'world': None}); continue
        w = [[round(p.x, 4), round(p.y, 4), round(p.z, 4)] for p in res.pose_world_landmarks[0]]
        vis = [round(p.visibility, 3) for p in res.pose_world_landmarks[0]]
        img = [[round(p.x, 4), round(p.y, 4)] for p in res.pose_landmarks[0]]
        frames.append({'t': round(t, 4), 'world': w, 'vis': vis, 'image': img}); keep.append((len(frames) - 1, bgr))
        if len(keep) > 400: keep = keep[::2]
found = sum(1 for f in frames if f['world'])
json.dump({'video': os.path.basename(video), 'fps': fps, 'frames': frames}, open(os.path.join(out, name + '.json'), 'w'))
print('POSE %s : %d images, %d avec une pose (%.0f %%), %.1f i/s' % (name, len(frames), found, 100 * found / max(1, len(frames)), fps))
if keep:
    pick = [keep[int(k)] for k in np.linspace(0, len(keep) - 1, min(10, len(keep)))]; tiles = []
    for idx, bgr in pick:
        f = frames[idx]; h, w_ = bgr.shape[:2]; im = bgr.copy()
        for a, b in BONES:
            pa, pb = f['image'][a], f['image'][b]
            cv2.line(im, (int(pa[0] * w_), int(pa[1] * h)), (int(pb[0] * w_), int(pb[1] * h)), (0, 0, 255) if a % 2 == 0 and a > 10 else (255, 128, 0), max(2, h // 240))
        im = cv2.resize(im, (int(w_ * 300 / h), 300)); views = []
        for ax in (2, 0):  # vue de cote (profondeur), vue de face
            v = np.full((300, 220, 3), 255, np.uint8)
            for a, b in BONES:
                pa, pb = f['world'][a], f['world'][b]
                cv2.line(v, (int(110 + pa[ax] * 110), int(140 + pa[1] * 110)), (int(110 + pb[ax] * 110), int(140 + pb[1] * 110)), (0, 0, 255) if a % 2 == 0 and a > 10 else (255, 128, 0), 2)
            views.append(v)
        tile = np.hstack([im] + views); cv2.putText(tile, '%.2f s' % f['t'], (6, 20), cv2.FONT_HERSHEY_SIMPLEX, .6, (0, 255, 0), 2); tiles.append(tile)
    wmax = max(t.shape[1] for t in tiles); tiles = [cv2.copyMakeBorder(t, 0, 0, 0, wmax - t.shape[1], cv2.BORDER_CONSTANT, value=(0, 0, 0)) for t in tiles]
    rows = [np.hstack(tiles[k:k + 2]) for k in range(0, len(tiles) - len(tiles) % 2, 2)]
    cv2.imwrite(os.path.join(out, name + '-sheet.jpg'), np.vstack(rows), [cv2.IMWRITE_JPEG_QUALITY, 80])
