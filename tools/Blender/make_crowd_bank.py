"""Banque de sprites de spectateurs de Touchline (Blender bpy 5.x, Cycles CPU, rendu sans GPU).

Usage : python3 tools/Blender/make_crowd_bank.py <Resources/Rendering/CrowdBank/crowd_bank.bytes> [--samples N] [--preview apercu.png]

Chaque sprite est un spectateur assis, vu de face (camera orthographique legerement en plongee), cadre sur une "place"
de CrowdCards (0,575 m x 1,15 m, 64 x 128 px ici, soit 2 x la place de l'atlas). Deux passes par sprite :
  - masque (emission pure, sans lumiere) : R = tissu (maillot, casquette, echarpe), G = cheveux, B = peau, A = couverture ;
    ce qui n'est dans aucun canal (ombres, telephone) reste gris neutre ;
  - ombrage (lumiere douce du ciel + soleil, occlusion ambiante de Cycles) : niveau de gris normalise (percentile 90 = 1).
CrowdBank.cs recompose : couleur = ombrage x (R*maillot + G*cheveux + B*peau + reste*gris), donc les couleurs des clubs, de la
peau et des cheveux restent pilotees par le jeu. Aucune donnee tierce : modeles 100 % generes par ce script (graine fixe).
Format du fichier (gzip) : 'TLCB', 4 x int32 (colonnes, lignes, largeur, hauteur d'un sprite), puis
masque RGBA (colonnes*largeur x lignes*hauteur x 4 octets, origine en bas a gauche) puis ombrage (1 octet par pixel).
"""
import bpy, sys, os, math, gzip, struct, random, tempfile
import numpy as np

COLS, ROWS = 8, 4                 # 32 variantes
W, H = 64, 128                    # px d'un sprite (= 2 x une place de l'atlas 32 x 64)
SS = 4                            # sur-echantillonnage du rendu
PLACE_H = 1.15                    # m couverts en hauteur par un sprite (CrowdCards.CardHeight)
SEED = 4711
POSES = ['rest', 'rest', 'clap', 'cheer', 'one_arm', 'phone', 'lean', 'hands_face']


def material(name, color, emission=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    if emission:
        sh = nt.nodes.new('ShaderNodeEmission')
        sh.inputs['Color'].default_value = (*color, 1)
        sh.inputs['Strength'].default_value = 1.0
    else:
        sh = nt.nodes.new('ShaderNodeBsdfDiffuse')
        sh.inputs['Color'].default_value = (*color, 1)
    nt.links.new(sh.outputs[0], out.inputs['Surface'])
    return m


def ellipsoid(name, center, scale, mat, seg=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, location=center)
    o = bpy.context.object
    o.name = name
    o.scale = scale
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return o


def limb(name, a, b, radius, mat):
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    length = float(np.linalg.norm(d))
    bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=radius, depth=length, location=tuple((a + b) / 2))
    o = bpy.context.object
    o.name = name
    z = np.array([0, 0, 1.0])
    axis = np.cross(z, d / length)
    s = float(np.linalg.norm(axis))
    if s > 1e-6:
        ang = math.atan2(s, float(np.dot(z, d / length)))
        o.rotation_mode = 'AXIS_ANGLE'
        o.rotation_axis_angle = (ang, *(axis / s))
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return o


# Repere : x = droite du spectateur vu de face, y = profondeur (vers la camera = -y), z = haut ; la place couvre z de 0 a 1,15 m,
# le buste commence vers z = .20 m (cf. CrowdCards.DrawPlace).
def build_person(rng, pose, mats):
    shoulder = .19 + rng.random() * .05
    torso_h = .46 + rng.random() * .07
    z0 = .20
    lean = (rng.random() - .5) * .08
    head_r = (.088 + rng.random() * .012, .095, .115 + rng.random() * .01)
    hair_style = rng.choice(['short', 'short', 'long', 'bald', 'cap', 'curly'])
    ellipsoid('torso', (lean * .5, 0, z0 + torso_h * .5), (shoulder, .12, torso_h * .55), mats['cloth'])
    ellipsoid('shoulders', (lean * .8, 0, z0 + torso_h * .9), (shoulder * 1.02, .1, .07), mats['cloth'])
    neck = z0 + torso_h + .02
    limb('neck', (lean, 0, neck - .05), (lean, 0, neck + .06), .04, mats['skin'])
    hz = neck + head_r[2] * .95
    hx = lean + (rng.random() - .5) * .02
    ellipsoid('head', (hx, 0, hz), head_r, mats['skin'])
    if hair_style == 'short':
        ellipsoid('hair', (hx, .012, hz + .028), (head_r[0] * 1.06, head_r[1] * 1.04, head_r[2] * .82), mats['hair'])
    elif hair_style == 'curly':
        ellipsoid('hair', (hx, .01, hz + .035), (head_r[0] * 1.2, head_r[1] * 1.15, head_r[2] * .85), mats['hair'])
    elif hair_style == 'long':
        ellipsoid('hair', (hx, .02, hz + .02), (head_r[0] * 1.12, head_r[1] * 1.1, head_r[2] * 1.0), mats['hair'])
        ellipsoid('hair_back', (hx, .03, hz - .05), (head_r[0] * 1.1, head_r[1] * 1.0, head_r[2] * .9), mats['hair'])
    elif hair_style == 'cap':
        ellipsoid('cap', (hx, .0, hz + .035), (head_r[0] * 1.07, head_r[1] * 1.05, head_r[2] * .75), mats['cloth'])
        ellipsoid('brim', (hx, -.075, hz + .03), (head_r[0] * .9, .06, .012), mats['cloth'])
    sx = shoulder * .95
    sz = z0 + torso_h * .86
    arm_r, hand_r = .035, .032

    def arm(side, elbow, hand):
        sh = (side * sx, 0, sz)
        limb('upper', sh, elbow, arm_r, mats['cloth'])
        limb('fore', elbow, hand, arm_r * .85, mats['skin'])
        ellipsoid('hand', hand, (hand_r, hand_r * .9, hand_r * 1.1), mats['skin'], 12)

    for side in (-1, 1):
        rest = lambda: arm(side, (side * (sx + .04), -.03, z0 + torso_h * .4), (side * .1, -.14, z0 + .05))
        if pose == 'rest':
            rest()
        elif pose == 'clap':
            arm(side, (side * (sx + .02), -.06, z0 + torso_h * .45), (side * .035, -.14, z0 + torso_h * .62))
        elif pose == 'cheer':
            arm(side, (side * (sx + .08), -.02, sz + .16), (side * (sx + .13), 0, sz + .33))
        elif pose == 'one_arm':
            if side == 1:
                arm(side, (side * (sx + .09), -.02, sz + .15), (side * (sx + .12), 0, sz + .32))
            else:
                rest()
        elif pose == 'phone':
            if side == 1:
                arm(side, (side * (sx + .03), -.08, z0 + torso_h * .6), (side * .05, -.13, hz - .01))
                ellipsoid('phone', (.05, -.16, hz), (.03, .005, .055), mats['dark'], 8)
            else:
                rest()
        elif pose == 'lean':
            arm(side, (side * (sx + .03), -.05, z0 + torso_h * .35), (side * .06, -.17, z0 + .12))
        elif pose == 'hands_face':
            arm(side, (side * (sx + .02), -.07, z0 + torso_h * .55), (side * .045, -.14, hz - .06))
    if rng.random() < .25:
        ellipsoid('scarf', (lean, -.05, neck - .04), (shoulder * .78, .05, .035), mats['cloth'])


def setup_scene(samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = False
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = W * SS, H * SS
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    cam_data = bpy.data.cameras.new('cam')
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = PLACE_H
    cam = bpy.data.objects.new('cam', cam_data)
    bpy.context.collection.objects.link(cam)
    elev = math.radians(12)
    dist = 3
    cam.location = (0, -dist * math.cos(elev), PLACE_H / 2 + dist * math.sin(elev))
    cam.rotation_euler = (math.radians(90) - elev, 0, 0)
    sc.camera = cam
    return sc


def lighting(sc, shade):
    world = bpy.data.worlds.new('w')
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    if shade:
        bg.inputs['Color'].default_value = (.55, .62, .75, 1)
        bg.inputs['Strength'].default_value = .9
        sun = bpy.data.lights.new('sun', 'SUN')
        sun.energy = 2.2
        sun.angle = math.radians(12)
        so = bpy.data.objects.new('sun', sun)
        bpy.context.collection.objects.link(so)
        so.rotation_euler = (math.radians(50), 0, math.radians(-25))
    else:
        bg.inputs['Color'].default_value = (0, 0, 0, 1)
        bg.inputs['Strength'].default_value = 0


def render_variant(sc, seed, pose, shade, path):
    for o in list(bpy.data.objects):
        if o.type in ('MESH', 'LIGHT'):
            bpy.data.objects.remove(o, do_unlink=True)
    rng = random.Random(seed)
    if shade:
        g = material('g', (.62, .62, .62))
        mats = dict(cloth=g, skin=g, hair=material('hg', (.35, .35, .35)), dark=material('dg', (.2, .2, .2)))
    else:
        mats = dict(cloth=material('c', (1, 0, 0), True), hair=material('h', (0, 1, 0), True),
                    skin=material('s', (0, 0, 1), True), dark=material('d', (0, 0, 0), True))
    build_person(rng, pose, mats)
    lighting(sc, shade)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(H * SS, W * SS, 4)
    bpy.data.images.remove(img)
    return px


def downsample(a):
    h, w, c = a.shape
    return a.reshape(h // SS, SS, w // SS, SS, c).mean(axis=(1, 3))


def main():
    out = sys.argv[1]
    args = sys.argv[2:]
    samples = int(args[args.index('--samples') + 1]) if '--samples' in args else 24
    preview = args[args.index('--preview') + 1] if '--preview' in args else None
    sc = setup_scene(samples)
    tmp = tempfile.mkdtemp()
    mask = np.zeros((ROWS * H, COLS * W, 4), np.float32)
    shade = np.zeros((ROWS * H, COLS * W), np.float32)
    n = 0
    for r in range(ROWS):
        for c in range(COLS):
            seed = SEED * 100 + n
            pose = POSES[(n * 3 + r) % len(POSES)] if n % 3 else POSES[n % len(POSES)]
            sc.cycles.samples = max(4, samples // 3)
            m = downsample(render_variant(sc, seed, pose, False, os.path.join(tmp, 'm.png')))
            sc.cycles.samples = samples
            s = downsample(render_variant(sc, seed, pose, True, os.path.join(tmp, 's.png')))
            a = m[..., 3:4]
            rgb = np.where(a > 1e-4, m[..., :3] / np.maximum(a, 1e-4), 0)  # Blender renvoie des couleurs prémultipliées
            sl = (slice(r * H, (r + 1) * H), slice(c * W, (c + 1) * W))
            mask[sl[0], sl[1], :3] = np.clip(rgb, 0, 1)
            mask[sl[0], sl[1], 3] = a[..., 0]
            shade[sl] = s[..., :3].mean(axis=2)
            n += 1
            print('sprite', n, pose, flush=True)
    covered = shade[mask[..., 3] > .9]
    shade = np.clip(shade / max(1e-3, float(np.percentile(covered, 90))), 0, 1)
    mask8 = (np.clip(mask, 0, 1) * 255 + .5).astype(np.uint8)
    shade8 = (shade * 255 + .5).astype(np.uint8)
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    with gzip.open(out, 'wb', compresslevel=9) as f:
        f.write(b'TLCB' + struct.pack('<4i', COLS, ROWS, W, H))
        f.write(mask8.tobytes())
        f.write(shade8.tobytes())
    print('ecrit', out, os.path.getsize(out), 'octets')
    if preview:
        m = mask
        base = (m[..., 0:1] * np.array([.75, .15, .15]) + m[..., 1:2] * np.array([.25, .15, .08]) + m[..., 2:3] * np.array([.85, .62, .5])
                + np.clip(1 - m[..., 0:1] - m[..., 1:2] - m[..., 2:3], 0, 1) * .2)
        comp = base * shade[..., None] * m[..., 3:4] + np.array([.45, .45, .5]) * (1 - m[..., 3:4])
        img = bpy.data.images.new('prev', COLS * W, ROWS * H, alpha=False)
        buf = np.concatenate([np.clip(comp, 0, 1) ** (1 / 2.2), np.ones_like(comp[..., :1])], axis=2)
        img.pixels = buf.reshape(-1).tolist()
        img.filepath_raw = preview
        img.file_format = 'PNG'
        img.save()


main()
