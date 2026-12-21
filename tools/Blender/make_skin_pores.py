"""Pores de peau des joueurs de Touchline (Blender bpy 5.x, rendu Workbench/emission, sans GPU).

Usage : python3 tools/Blender/make_skin_pores.py <Resources/Models/skin-pores.bytes> [apercu.png]

Hauteur 128 x 128 (1 octet par pixel, repetable) : alveoles de Voronoi (pores) + bruit fin, rendues par Blender en emission pure,
puis rendues repetables en fondu avec leur copie decalee. Le jeu en tire une carte de normales de detail (PlayerMaterials.PoreNormal).
Graine fixe ; aucune donnee tierce.
"""
import bpy, sys, os, numpy as np

N = 128
out = sys.argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'  # CPU, pas de contexte GL
scene.render.resolution_x = scene.render.resolution_y = N
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'OPEN_EXR'
scene.render.image_settings.color_depth = '32'
scene.view_settings.view_transform = 'Raw'
if scene.render.engine == 'CYCLES':
    scene.cycles.samples = 1; scene.cycles.device = 'CPU'

# Plan orthographique cadre sur [0,1]^2, matiere en emission = hauteur.
mesh = bpy.data.meshes.new('p'); mesh.from_pydata([(0,0,0),(1,0,0),(1,1,0),(0,1,0)], [], [(0,1,2,3)])
uv = mesh.uv_layers.new(name='UV')
for i, c in enumerate([(0,0),(1,0),(1,1),(0,1)]): uv.data[i].uv = c
obj = bpy.data.objects.new('p', mesh); scene.collection.objects.link(obj)
mat = bpy.data.materials.new('h'); mat.use_nodes = True
nt = mat.node_tree; nt.nodes.clear()
coord = nt.nodes.new('ShaderNodeTexCoord')
vor = nt.nodes.new('ShaderNodeTexVoronoi'); vor.feature = 'F1'; vor.distance = 'EUCLIDEAN'; vor.inputs['Scale'].default_value = 26; vor.inputs['Randomness'].default_value = 1
noise = nt.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 90; noise.inputs['Detail'].default_value = 3
ramp = nt.nodes.new('ShaderNodeMapRange'); ramp.inputs['From Min'].default_value = 0.0; ramp.inputs['From Max'].default_value = 0.55; ramp.inputs['To Min'].default_value = 0.0; ramp.inputs['To Max'].default_value = 1.0
mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'FLOAT'; mix.inputs[0].default_value = 0.22
emit = nt.nodes.new('ShaderNodeEmission'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(coord.outputs['UV'], vor.inputs['Vector']); nt.links.new(coord.outputs['UV'], noise.inputs['Vector'])
nt.links.new(vor.outputs['Distance'], ramp.inputs['Value'])
nt.links.new(ramp.outputs['Result'], mix.inputs[2]); nt.links.new(noise.outputs['Fac'], mix.inputs[3])
nt.links.new(mix.outputs[0], emit.inputs['Color']); nt.links.new(emit.outputs['Emission'], outn.inputs['Surface'])
obj.data.materials.append(mat)
cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = 1.0
co = bpy.data.objects.new('c', cam); co.location = (0.5, 0.5, 2); scene.collection.objects.link(co); scene.camera = co
path = os.path.join(bpy.app.tempdir, 'h.exr'); scene.render.filepath = path
bpy.ops.render.render(write_still=True)
img = bpy.data.images.load(path); a = np.array(img.pixels[:], dtype=np.float32).reshape(N, N, 4)[:, :, 0]
a = (a - a.min()) / max(1e-6, a.max() - a.min())
# Repetable : fondu avec la copie decalee d'un demi-motif, poids en cosinus (nul sur les bords).
y, x = np.mgrid[0:N, 0:N] / N
w = (np.sin(np.pi * x) * np.sin(np.pi * y)) ** 2
shifted = np.roll(np.roll(a, N // 2, 0), N // 2, 1)
t = a * w + shifted * (1 - w)
t = (t - t.min()) / (t.max() - t.min())
open(out, 'wb').write(bytes((t * 255).astype(np.uint8).ravel()))
print('ecrit', out, N * N, 'octets')
if len(sys.argv) > 2:
    from PIL import Image; Image.fromarray((t * 255).astype(np.uint8)).resize((384, 384)).save(sys.argv[2])
