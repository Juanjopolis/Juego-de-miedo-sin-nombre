"""Mariana: una mujer de unos 45 años armada con el cuerpo base de MakeHuman y su ropa, pelo, cejas, pestañas y ojos
(todo CC0, ver Herramientas/ORIGEN.md).   python mariana.py <carpeta mh> <carpeta assets> <salida>

mh: base.obj y los .target de makehuman/data/targets/macrodetails.
assets: lo que trae makehuman_system_assets_cc0.zip (clothes/, hair/, skins/, eyes/, eyebrows/, eyelashes/).
Salida: un .obj por parte (en metros, pies en y=0) con su textura, listos para que Unity los lea."""
import sys, os, shutil
import numpy as np
from PIL import Image, ImageFilter

MH, AS, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(OUT, exist_ok=True)

# ---------- cuerpo ----------
V, VT, F, FT, grupo = [], [], [], [], ''
for l in open(f'{MH}/base.obj'):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': VT.append([float(x) for x in p[1:3]])
    elif p[0] == 'g': grupo = p[1]
    elif p[0] == 'f' and grupo == 'body':
        q = [x.split('/') for x in p[1:]]
        F.append([int(x[0]) - 1 for x in q]); FT.append([int(x[1]) - 1 for x in q])
V, VT = np.array(V), np.array(VT)

def target(nombre, k):
    for l in open(f'{MH}/{nombre}.target'):
        if l[0] in '#\n' or not l.strip(): continue
        p = l.split(); V[int(p[0])] += k * np.array([float(x) for x in p[1:4]])

# Edad: 25 años es "young", 90 es "old"; a los 45 queda un 31 % de vieja. Un poco de kilos de más.
VIEJA, KILOS = (45 - 25) / 65, 0.3
target('caucasian-female-young', 1 - VIEJA); target('caucasian-female-old', VIEJA)
target('universal-female-young-averagemuscle-maxweight', (1 - VIEJA) * KILOS)
target('universal-female-old-averagemuscle-maxweight', VIEJA * KILOS)

def escala(l, eje):
    a, b, s = int(l[1]), int(l[2]), float(l[3])
    return abs(V[a][eje] - V[b][eje]) / s

def proxy(carpeta, nombre):
    """Lee un .mhclo y su .obj y lo acomoda sobre el cuerpo."""
    ref, borrar, esc, obj = [], set(), [1., 1., 1.], None
    modo = ''
    for l in open(f'{carpeta}/{nombre}.mhclo'):
        p = l.split()
        if not p or p[0][0] == '#': continue
        if p[0] in ('x_scale', 'y_scale', 'z_scale'): esc['xyz'.index(p[0][0])] = escala(p, 'xyz'.index(p[0][0])); continue
        if p[0] == 'obj_file': obj = p[1]; continue
        if p[0] == 'verts': modo = 'v'; continue
        if p[0] == 'delete_verts': modo = 'd'; continue
        if modo == 'v' and len(p) in (1, 9) and p[0].lstrip('-').isdigit() and (len(p) == 1 or '.' in p[3]):
            ref.append([int(p[0])] if len(p) == 1 else [int(x) for x in p[:3]] + [float(x) for x in p[3:]]); continue
        if modo == 'd' and p[0].isdigit():
            i = 0
            while i < len(p):
                if i + 2 < len(p) and p[i + 1] == '-': borrar.update(range(int(p[i]), int(p[i + 2]) + 1)); i += 3
                else: borrar.add(int(p[i])); i += 1
            continue
    pv, pvt, pf = [], [], []
    for l in open(f'{carpeta}/{obj}'):
        p = l.split()
        if not p: continue
        if p[0] == 'vt': pvt.append([float(x) for x in p[1:3]])
        elif p[0] == 'f': pf.append([[int(y) - 1 if y else -1 for y in (x.split('/') + [''])[:2]] for x in p[1:]])
    pos = np.zeros((len(ref), 3))
    for i, r in enumerate(ref):
        if len(r) == 1: pos[i] = V[r[0]]
        else: pos[i] = r[3] * V[r[0]] + r[4] * V[r[1]] + r[5] * V[r[2]] + np.array(r[6:9]) * esc
    return pos, np.array(pvt) if pvt else np.zeros((1, 2)), pf, borrar

def guardar(nombre, pos, uv, caras, textura):
    """caras: listas de (índice de vértice, índice de uv). En metros, pies en el piso."""
    with open(f'{OUT}/{nombre}.obj', 'w') as o:
        o.write(f'mtllib {nombre}.mtl\nusemtl {nombre}\n')
        for p in pos: o.write(f'v {(p[0]) * .1:.5f} {(p[1] - PISO) * .1:.5f} {p[2] * .1:.5f}\n')
        for t in uv: o.write(f'vt {t[0]:.5f} {t[1]:.5f}\n')
        for c in caras: o.write('f ' + ' '.join(f'{v + 1}/{t + 1}' for v, t in c) + '\n')
    with open(f'{OUT}/{nombre}.mtl', 'w') as o: o.write(f'newmtl {nombre}\nKd 1 1 1\nmap_Kd {textura}\n')

PISO = V[np.array(F).ravel()][:, 1].min()
print('altura', (V[np.array(F).ravel()][:, 1].max() - PISO) * .1)

borrar_cuerpo = set()
partes = [('Ropa', f'{AS}/clothes/female_casualsuit01', 'female_casualsuit01', 'Mariana_Ropa.png'),
          ('Pelo', f'{AS}/hair/ponytail01', 'ponytail01', 'Mariana_Pelo.png'),
          ('Cejas', f'{AS}/eyebrows/eyebrow001', 'eyebrow001', 'Mariana_Cejas.png'),
          ('Pestanas', f'{AS}/eyelashes/eyelashes01', 'eyelashes01', 'Mariana_Pestanas.png'),
          ('Ojos', f'{AS}/eyes/high-poly', 'high-poly', 'Mariana_Ojos.png')]
for parte, carpeta, nombre, tex in partes:
    pos, uv, caras, borrar = proxy(carpeta, nombre)
    borrar_cuerpo |= borrar
    if parte == 'Ropa':
        # La ropa se infla 14 mm hacia afuera para que el cuerpo no asome por la tela (manchas oscuras)
        nrm = np.zeros_like(pos)
        for f in caras:
            ids = [c[0] for c in f]
            for k in range(1, len(ids) - 1):
                a, b, c = pos[ids[0]], pos[ids[k]], pos[ids[k + 1]]
                n = np.cross(b - a, c - a)
                for i in (ids[0], ids[k], ids[k + 1]): nrm[i] += n
        nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-9)
        pos = pos + nrm * 0.14   # 1 unidad = 10 cm, así que son 14 mm
    guardar('Mariana_' + parte, pos, uv, [[(c[0], c[1]) for c in f] for f in caras], tex)
def bajo_pecho(f):
    """Cara del cuerpo que toca tela en el pecho: se saca entera para que no asome por la remera."""
    m = V[list(f)].mean(axis=0)
    ym, xm = (m[1] - PISO) * .1, m[0] * .1
    return 1.0 < ym < 1.3 and abs(xm) < .17 and any(v in borrar_cuerpo for v in f)
cuerpo = [list(zip(f, t)) for f, t in zip(F, FT) if not all(v in borrar_cuerpo for v in f) and not bajo_pecho(f)]
# Sólo los vértices que usa el cuerpo, renumerados
usados = sorted({v for c in cuerpo for v, _ in c}); nuevo = {v: i for i, v in enumerate(usados)}
guardar('Mariana_Cuerpo', V[usados], VT, [[(nuevo[v], t) for v, t in c] for c in cuerpo], 'Mariana_Piel.png')

# ---------- texturas ----------
shutil.copy(f'{AS}/skins/middleage_caucasian_female/middleage_lightskinned_female_diffuse.png', f'{OUT}/Mariana_Piel.png')
shutil.copy(f'{AS}/hair/ponytail01/ponytail01_diffuse.png', f'{OUT}/Mariana_Pelo.png')
shutil.copy(f'{AS}/eyebrows/eyebrow001/eyebrow001.png', f'{OUT}/Mariana_Cejas.png')
shutil.copy(f'{AS}/eyelashes/eyelashes01/eyelashes01.png', f'{OUT}/Mariana_Pestanas.png')
shutil.copy(f'{AS}/eyes/materials/brown_eye.png', f'{OUT}/Mariana_Ojos.png')

# Ropa de casa: la remera azul con el logo pasa a una remera vieja color ciruela lavado, el jean a un jogging gris
im = np.asarray(Image.open(f'{AS}/clothes/female_casualsuit01/female_casualsuit01_diffuse.png').convert('RGB')).astype(float) / 255
h, w, _ = im.shape
fondo = (np.abs(im - im[2, 2]).sum(2) < .04)
lum = im @ np.array([.3, .59, .11])
# Cada pedazo del molde por separado: los de arriba y las mangas (abajo a la derecha) son la remera
from scipy import ndimage
pedazos, n = ndimage.label(ndimage.binary_opening(~fondo, iterations=2))
remera = np.zeros((h, w), bool)
for i in range(1, n + 1):
    ys, xs = np.nonzero(pedazos == i)
    if len(ys) < 2000: continue
    if ys.min() < h * .3 or (xs.mean() > w * .7 and ys.mean() > h * .6): remera |= pedazos == i
remera &= ~fondo
jean = ~fondo & ~remera
# Lo que no es azul (el logo naranja, el aro gris, los bordes naranjas) se rellena con la tela de alrededor
azul = (im[..., 2] > im[..., 0] + .12) & (im[..., 2] > im[..., 1])
malo = ndimage.binary_dilation(remera & ~azul, iterations=16) & remera
bueno = (remera & ~malo).astype(float)
borr = lambda a: ndimage.gaussian_filter(a, 18)
liso = borr(lum * bueno) / np.maximum(borr(bueno), 1e-4)
tela = lum.copy()
tela[malo] = liso[malo]
detalle = tela - np.asarray(Image.fromarray((tela * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))).astype(float) / 255
out = im.copy()
ciruela, gris = np.array([.42, .30, .34]), np.array([.30, .30, .31])
out[remera] = np.clip(ciruela * (1 + 1.6 * detalle[remera, None]) * (.85 + .3 * (tela[remera, None] / max(tela[remera].mean(), 1e-3) - 1)), 0, 1)
out[jean] = np.clip(gris * (1 + 1.2 * detalle[jean, None]) * (.8 + .5 * (lum[jean, None] / max(lum[jean].mean(), 1e-3) - 1)), 0, 1)
Image.fromarray((out * 255).astype(np.uint8)).save(f'{OUT}/Mariana_Ropa.png')
print('listo', OUT)

# ---------- esqueleto (para animarla): huesos con sus puntas, en metros, y cuánto influye cada uno ----------
import json
sk = json.load(open(f'{MH}/default.mhskel'))
J = {k: V[i].mean(0) for k, i in sk['joints'].items()}
cab = lambda b: J[sk['bones'][b]['head']]
cola = lambda b: J[sk['bones'][b]['tail']]
m = lambda p: [round(float(p[0]) * .1, 4), round(float((p[1] - PISO) * .1), 4), round(float(p[2]) * .1, 4)]
huesos = [('Hips', None, cab('root'), cab('spine05'), .17), ('Spine', 'Hips', cab('spine05'), cola('spine03'), .16),
          ('Chest', 'Spine', cab('spine02'), cola('spine01'), .17), ('Neck', 'Chest', cab('neck01'), cola('neck03'), .06),
          ('Head', 'Neck', cab('head'), cola('head'), .12)]
for lado, ml in (('L', '.L'), ('R', '.R')):
    huesos += [('Clavicle' + lado, 'Chest', cab('clavicle' + ml), cola('clavicle' + ml), .06),
               ('UpperArm' + lado, 'Clavicle' + lado, cab('upperarm01' + ml), cab('lowerarm01' + ml), .065),
               ('LowerArm' + lado, 'UpperArm' + lado, cab('lowerarm01' + ml), cab('wrist' + ml), .05),
               ('Hand' + lado, 'LowerArm' + lado, cab('wrist' + ml), cola('wrist' + ml), .06),
               ('UpperLeg' + lado, 'Hips', cab('upperleg01' + ml), cab('lowerleg01' + ml), .11),
               ('LowerLeg' + lado, 'UpperLeg' + lado, cab('lowerleg01' + ml), cab('foot' + ml), .075),
               ('Foot' + lado, 'LowerLeg' + lado, cab('foot' + ml), cab('toe1-1' + ml), .07)]
json.dump([dict(name=n, parent=p, head=m(h), tail=m(t), radius=r) for n, p, h, t, r in huesos], open(f'{OUT}/Mariana_huesos.json', 'w'), indent=1)
print('huesos', len(huesos))
