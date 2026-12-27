"""Rendu de la cinematique de but (Cycles, CPU). Voir README.md.

  python render_goal.py still <sortie.png> [--tau 0.07] [--shot a|b] [--samples 96] [--size 960x540] [--day]
  python render_goal.py frames <dossier> [--from N --to N] [--samples 64] [--size 960x540] [--day]
Chaque image est rendue deux fois : beaute (<n>.png) et masque de teinte (<n>_m.png, rouge = couleur principale,
vert = couleur secondaire), a assembler par assemble.sh.
"""
import argparse, math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
import cine_scene as S

FPS = 24
# plans : (duree en images, camera, fonction image -> tau en secondes par rapport a l'impact)
SHOTS = {
    # plan serre au teleobjectif depuis le terrain, ralenti x5 autour de l'impact
    "a": dict(frames=48, pos=(-3.55, -2.05, 1.23), target=(1.95, 1.4, 1.5), lens=135, fstop=2.0,
              tau=lambda f: -0.10 + f / FPS / 5.0),
    # derriere le but, au ras de la pelouse, vitesse reelle : le ballon retombe et s'arrete, le filet ondule
    "b": dict(frames=40, hair=True, pos=(3.3, 4.4, 0.16), target=(2.3, 1.2, 0.36), lens=85, fstop=2.0,
              tau=lambda f: 0.42 + f / FPS),
    # lucarne nette, tribune qui exulte en flou derriere
    "c": dict(frames=36, pos=(1.2, -4.2, 1.1), target=(3.58, 0.08, 2.42), lens=135, fstop=2.0,
              tau=lambda f: 1.3 + f / FPS),
}
ORDER = ["a", "b", "c"]


def shot_of(frame):
    for name in ORDER:
        if frame < SHOTS[name]["frames"]:
            return name, frame
        frame -= SHOTS[name]["frames"]
    raise SystemExit("image hors de la cinematique")


def total():
    return sum(SHOTS[n]["frames"] for n in ORDER)


def mask_materials():
    """Remplace chaque matiere par une emission : rouge (teinte 1), vert (teinte 2) ou noir."""
    for m in bpy.data.materials:
        t = m.get("tint", 0)
        nt = m.node_tree; nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission")
        if t == -1:
            a = nt.nodes.new("ShaderNodeAttribute"); a.attribute_name = "teinte"
            nt.links.new(a.outputs["Color"], em.inputs["Color"])
        else:
            em.inputs["Color"].default_value = (1, 0, 0, 1) if t == 1 else (0, 1, 0, 1) if t == 2 else (0, 0, 0, 1)
        nt.links.new(em.outputs[0], out.inputs["Surface"])
    w = bpy.context.scene.world.node_tree
    w.nodes["Background"].inputs["Strength"].default_value = 0
    for o in bpy.data.objects:
        if o.type == "LIGHT":
            o.hide_render = True
    sc = bpy.context.scene
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"; sc.view_settings.exposure = 0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("mode", choices=["still", "frames"]); ap.add_argument("out")
    ap.add_argument("--tau", type=float, default=0.07); ap.add_argument("--shot", default="a")
    ap.add_argument("--samples", type=int, default=64); ap.add_argument("--size", default="960x540")
    ap.add_argument("--from", dest="first", type=int, default=0); ap.add_argument("--to", dest="last", type=int, default=-1)
    ap.add_argument("--day", action="store_true"); ap.add_argument("--mask", action="store_true")
    ap.add_argument("--no-hair", action="store_true"); ap.add_argument("--exposure", type=float, default=None)
    a = ap.parse_args()
    w, h = (int(x) for x in a.size.split("x"))
    t0 = time.time()
    sc, net, crowd, ball = S.build(night=not a.day, hair=not a.no_hair)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.image_settings.file_format = "PNG"
    if a.exposure is not None:
        sc.view_settings.exposure = a.exposure
    cams = {n: None for n in ORDER}
    cam = S.setup_camera((0, -10, 1), (0, 0, 1), 100, 2.8)

    def use(shot):
        s = SHOTS[shot]
        cam.location = s["pos"]; cam.rotation_euler = S._look(s["pos"], s["target"])
        cam.data.lens = s["lens"]; cam.data.dof.aperture_fstop = s["fstop"]
        cam.data.dof.focus_distance = float(np.linalg.norm(np.array(s["target"]) - np.array(s["pos"])))

    if a.mask:
        mask_materials(); sc.cycles.samples = max(16, a.samples * 3 // 4)   # flou de profondeur : le masque demande presque autant d'echantillons
    else:
        sc.cycles.samples = a.samples
    print("scene construite en %.1f s" % (time.time() - t0), flush=True)
    if a.mode == "still":
        brins = bpy.data.objects.get("Brins")
        if brins is not None:
            brins.modifiers["brins"].show_render = SHOTS[a.shot].get("hair", False)
        use(a.shot); S.pose(net, crowd, ball, a.tau)
        sc.render.filepath = a.out
        t1 = time.time(); bpy.ops.render.render(write_still=True)
        print("image rendue en %.1f s (%d echantillons, %dx%d)" % (time.time() - t1, sc.cycles.samples, w, h), flush=True)
        return
    os.makedirs(a.out, exist_ok=True)
    last = total() - 1 if a.last < 0 else a.last
    for f in range(a.first, last + 1):
        path = os.path.join(a.out, "%04d%s.png" % (f, "_m" if a.mask else ""))
        if os.path.exists(path):
            continue
        shot, local = shot_of(f)
        brins = bpy.data.objects.get("Brins")     # brins de pelouse : seulement pour le plan au ras du sol (memoire, temps)
        if brins is not None:
            brins.modifiers["brins"].show_render = SHOTS[shot].get("hair", False)
        use(shot); S.pose(net, crowd, ball, SHOTS[shot]["tau"](local))
        sc.render.filepath = path
        t1 = time.time(); bpy.ops.render.render(write_still=True)
        print("image %d (%s) : %.1f s" % (f, shot, time.time() - t1), flush=True)


if __name__ == "__main__":
    main()
