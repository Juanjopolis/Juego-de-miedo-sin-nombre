"""La mano de Luis: toma el cuerpo base de MakeHuman (CC0), recorta la mano derecha con el antebrazo, la hace agarrar
el celular y pinta la piel.   python mano.py <carpeta mh> <salida>

mh: base.obj, default.mhskel, default_weights.mhw y los .target (github.com/makehumancommunity/makehuman, CC0).
Salida: mano_celular.bytes (lo lee Editor/ManoLuis.cs), Mano_Color.png, Mano_Normal.png y vistas de control.
Coordenadas del celular, en metros: x derecha, y arriba, la pantalla mira hacia -z."""
import sys, json, struct
import numpy as np
from scipy.optimize import least_squares
from scipy.spatial.transform import Rotation as Rot
from scipy.ndimage import gaussian_filter, distance_transform_edt
from PIL import Image, ImageDraw

MH, OUT = sys.argv[1], sys.argv[2]
LARGO = 0.176            # de la muñeca a la punta del mayor: un chico de 14
CAJA = np.array([.0366, .0756, .0042])
MUNECA = np.array([.064, -.106, .036]); CODO = np.array([.15, -.42, .13])

# ---------- leer ----------
V, VT, F, FT, grupo = [], [], [], [], ''
for l in open(f'{MH}/base.obj'):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': VT.append([float(x) for x in p[1:3]])
    elif p[0] == 'g': grupo = p[1]
    elif p[0] == 'f' and grupo == 'body':
        q = [x.split('/') for x in p[1:]]
        if len(q) == 3: q.append(q[2])
        F.append([int(x[0]) - 1 for x in q]); FT.append([int(x[1]) - 1 for x in q])
V, VT, F, FT = np.array(V), np.array(VT), np.array(F), np.array(FT)
for nombre, k in (('caucasian-male-young', .75), ('caucasian-male-child', .25)):
    for l in open(f'{MH}/{nombre}.target'):
        if l[0] in '#\n' or not l.strip(): continue
        p = l.split(); V[int(p[0])] += k * np.array([float(x) for x in p[1:4]])
V[:, 0] *= -1; F, FT = F[:, ::-1], FT[:, ::-1]      # de mano derecha a mano izquierda (Unity)
sk = json.load(open(f'{MH}/default.mhskel')); pesos = json.load(open(f'{MH}/default_weights.mhw'))['weights']
J = {k: V[i].mean(0) for k, i in sk['joints'].items()}
cab = lambda b: J[sk['bones'][b]['head']]
cola = lambda b: J[sk['bones'][b]['tail']]
esc = LARGO / np.linalg.norm(cola('finger3-3.R') - cab('wrist.R')); org = cab('wrist.R').copy()
V = (V - org) * esc; J = {k: (p - org) * esc for k, p in J.items()}

HUESOS = ['lowerarm02.R', 'wrist.R'] + [f'finger{d}-{i}.R' for d in range(1, 6) for i in (1, 2, 3)]
W = np.zeros((len(V), len(HUESOS)))
for b, l in pesos.items():
    if not b.endswith('.R'): continue
    k = 'wrist.R' if b.startswith('metacarpal') else 'lowerarm02.R' if b.startswith('lowerarm') else b
    if k in HUESOS:
        for i, w in l: W[i, HUESOS.index(k)] += w
brazo = cab('lowerarm01.R'); eje = -brazo / np.linalg.norm(brazo)
usa = (W.sum(1) > .5) & (V @ eje > -.115)
ok = usa[F].all(1); F, FT = F[ok], FT[ok]
ids, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 4)
V, W = V[ids], W[ids]; W /= W.sum(1, keepdims=True)
print('mano base', len(V), 'puntos', len(F), 'caras')

# ---------- huesos ----------
nud = {d: cab(f'finger{d}-1.R') for d in range(1, 6)}
largo = nud[3] / np.linalg.norm(nud[3])
ancho = nud[2] - nud[5]; ancho -= largo * (ancho @ largo); ancho /= np.linalg.norm(ancho)   # hacia el pulgar
palma = np.cross(ancho, largo)
yema = cola('finger1-3.R') - nud[3]
if palma @ (cola('finger2-3.R') * .5 + cola('finger4-3.R') * .5 - nud[3] - largo * .05) < 0: palma = -palma  # los dedos en reposo se doblan hacia la palma
print('palma', palma.round(2), 'ancho', ancho.round(2), 'largo', largo.round(2))


def ejes(d):
    a, b = cab(f'finger{d}-1.R'), cab(f'finger{d}-2.R')
    dir_ = (b - a) / np.linalg.norm(b - a)
    if d == 1:
        c = cola('finger1-3.R'); n = np.cross(b - a, c - b); n /= np.linalg.norm(n)     # plano en que se dobla el pulgar
        if np.cross(n, dir_) @ (nud[5] - a) < 0: n = -n
        return n, np.cross(n, dir_), dir_
    flex = np.cross(dir_, palma); flex /= np.linalg.norm(flex)
    if np.cross(flex, dir_) @ palma < 0: flex = -flex
    return flex, palma, dir_


EJ = {d: ejes(d) for d in range(1, 6)}
# yemas: puntos de la piel de la última falange, del lado de la palma
def zona(d, desde, lado):
    b = HUESOS.index(f'finger{d}-3.R'); a, c = cab(f'finger{d}-3.R'), cola(f'finger{d}-3.R')
    u = (c - a) / np.linalg.norm(c - a); adentro = np.cross(EJ[d][0], u)
    q = V - a; s = q @ u / np.linalg.norm(c - a); m = (W[:, b] > .6) & (s > desde) & (s < 1.05)
    r = q @ adentro; return np.where(m & (lado * r > np.percentile(lado * r[m], 60)))[0]
YEMA = {d: zona(d, .45, 1) for d in range(1, 6)}


def pose(x):
    R0 = Rot.from_rotvec(x[:3]); t0 = x[3:6]
    T = {'wrist.R': (R0, t0)}
    dirb = CODO - t0; dirb /= np.linalg.norm(dirb)
    act = R0.apply(brazo / np.linalg.norm(brazo)); c = np.cross(act, dirb); s = np.linalg.norm(c)
    doble = np.arctan2(s, act @ dirb)
    T['lowerarm02.R'] = (Rot.from_rotvec(c / max(s, 1e-9) * doble) * R0, t0)
    k = 6
    for d in range(1, 6):
        f, ab, di = EJ[d]
        if d == 1:
            r1 = Rot.from_rotvec(f * x[k]) * Rot.from_rotvec(ab * x[k + 1]) * Rot.from_rotvec(di * x[k + 2]); fl = [x[k + 3], x[k + 4]]; k += 5
        else:
            r1 = Rot.from_rotvec(ab * x[k]) * Rot.from_rotvec(f * x[k + 1]); fl = [x[k + 2], x[k + 2] * .62 + x[k + 3]]; k += 4
        padre, tp = T['wrist.R']
        for i in (1, 2, 3):
            b = f'finger{d}-{i}.R'; h = cab(b)
            loc = r1 if i == 1 else Rot.from_rotvec(f * fl[i - 2])
            R = padre * loc; t = padre.apply(h) + tp - R.apply(h)
            T[b] = (R, t); padre, tp = R, t
    return T, doble


def piel(T, v=None, w=None):
    v = V if v is None else v; w = W if w is None else w
    return sum(w[:, [i]] * (T[b][0].apply(v) + T[b][1]) for i, b in enumerate(HUESOS))


def caja(p, radio=.0035):
    q = np.abs(p) - CAJA + radio
    return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - radio


# dónde va cada yema: los cuatro dedos rodean el borde izquierdo, el pulgar descansa en el borde derecho
META = {1: (.0352, .012, -.0046), 2: (-.0368, .030, -.0015), 3: (-.0368, .009, -.0020), 4: (-.0368, -.012, -.0015), 5: (-.0366, -.032, .0000)}
dedos = np.where(W[:, 2:].sum(1) + W[:, 1] > .5)[0]
x0 = np.zeros(6 + 5 + 16); lim = np.full(len(x0), np.inf)
# arranque: palma mirando a la pantalla desde atrás (-z), dedos hacia la izquierda y arriba
L_ = np.array([-.80, .60, 0.]); L_ /= np.linalg.norm(L_); P_ = np.array([0, 0, -1.]); A_ = np.cross(L_, P_) * np.sign(np.cross(largo, palma) @ ancho)
R0, _ = Rot.align_vectors(np.array([L_, P_, A_]), np.array([largo, palma, ancho]))
x0[:3] = R0.as_rotvec(); x0[3:6] = MUNECA
for i in range(4): x0[11 + i * 4 + 1:11 + i * 4 + 3] = (.6, .9)
x0[9] = .3
lo, hi = np.full(len(x0), -np.inf), np.full(len(x0), np.inf)
lo[3:6], hi[3:6] = MUNECA - .035, MUNECA + .035
lo[6:11], hi[6:11] = (-.6, -.7, -.7, -.35, -.3), (.8, .7, .9, 1.0, 1.1)
for i in range(4): s = slice(11 + i * 4, 15 + i * 4); lo[s], hi[s] = (-.25, -.25, .0, -.25), (.25, 1.55, 1.75, .25)
x0 = np.clip(x0, lo + 1e-4, hi - 1e-4); r_ini = x0.copy()


apoyo = [int(np.argmax(np.where(W[:, HUESOS.index(f'finger{d}-1.R')] > .7, V @ palma, -9))) for d in (2, 3, 4, 5)]
apoyo += [int(np.argmin(((V - c) ** 2).sum(1) - .02 * (V @ palma))) for c in (nud[2] * .85, nud[5] * .85, nud[3] * .8)]


def costo(x):
    T, doble = pose(x); p = piel(T)
    r = [np.minimum(caja(p[dedos]) - .0002, 0) * 420]
    for d in range(1, 6):
        c = p[YEMA[d]].mean(0); r.append((c - np.array(META[d])) * (60, 25, 60))
        r.append([max(caja(p[YEMA[d]]).min(), 0) * 120])
    a = np.arange(11, 27); r.append(x[a[::4]] * .10); r.append(x[a[3::4]] * .12)
    r.append(np.diff(x[a[1::4]]) * .06); r.append(np.diff(x[a[2::4]]) * .06)                  # dedos parejos
    r.append((x[6:11] - r_ini[6:11]) * .06)
    r.append(np.maximum(caja(p[apoyo]) - .004, 0) * 14)      # la palma y las primeras falanges se apoyan atrás
    r.append((x[3:6] - MUNECA) * 5); r.append([max(doble - .55, 0) * 1.5, doble * .05])
    return np.concatenate([np.atleast_1d(np.asarray(q, float)).ravel() for q in r])


s = least_squares(costo, x0, bounds=(lo, hi), x_scale=np.r_[np.full(3, .3), np.full(3, .02), np.full(21, .4)], max_nfev=150)
x = s.x; T, doble = pose(x); p = piel(T)
print('costo', round(s.cost, 4), 'penetra', round(caja(p[dedos]).min() * 1000, 2), 'mm  muñeca doblada', round(np.degrees(doble)), 'grados')
for d in range(1, 6): print(d, 'yema', (p[YEMA[d]].mean(0) * 1000).round(1), 'angulos', np.degrees(x[6:11] if d == 1 else x[11 + (d - 2) * 4:15 + (d - 2) * 4]).round())
# lo poco que quede adentro del celular se empuja afuera
def afuera(p):
    for _ in range(3):
        d = caja(p); m = d < .0002
        if not m.any(): break
        e = 1e-5; g = np.stack([(caja(p[m] + e * a) - caja(p[m] - e * a)) / (2 * e) for a in np.eye(3)], 1)
        p[m] += g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-6) * (.0002 - d[m])[:, None]
    return p


# ---------- subdividir (Catmull-Clark) ----------
def subdividir(v, f, ft, vt, extra):
    n = len(v); cara = v[f].mean(1)
    ar = np.sort(np.stack([f, np.roll(f, -1, 1)], 2).reshape(-1, 2), 1)
    u, inv, cnt = np.unique(ar, axis=0, return_inverse=True, return_counts=True); inv = inv.reshape(-1, 4)
    sc = np.zeros((len(u), v.shape[1])); np.add.at(sc, inv.ravel(), np.repeat(cara, 4, 0))
    medio = v[u].mean(1); arista = np.where((cnt == 2)[:, None], (medio * 2 + sc) / 4, medio)
    val = np.zeros(n); np.add.at(val, f.ravel(), 1)
    Q = np.zeros_like(v); np.add.at(Q, f.ravel(), np.repeat(cara, 4, 0)); Q /= val[:, None]
    ne = np.zeros(n); np.add.at(ne, u.ravel(), 1); E = np.zeros_like(v); np.add.at(E, u.ravel(), np.repeat(medio, 2, 0)); E /= ne[:, None]
    nv = (Q + 2 * E + (val - 3)[:, None] * v) / val[:, None]
    b = np.zeros(n, bool); b[u[cnt == 1].ravel()] = True; nv[b] = v[b]
    tot = np.vstack([nv, arista, cara]); ia, ic = n + inv, n + len(u) + np.arange(len(f))[:, None].repeat(4, 1)
    nf = np.stack([f, ia, ic, np.roll(ia, 1, 1)], 2).reshape(-1, 4)
    ex = [np.vstack([e, e[u].mean(1), e[f].mean(1)]) for e in extra]
    ar2 = np.sort(np.stack([ft, np.roll(ft, -1, 1)], 2).reshape(-1, 2), 1)
    u2, i2 = np.unique(ar2, axis=0, return_inverse=True); i2 = i2.reshape(-1, 4)
    tvt = np.vstack([vt, vt[u2].mean(1), vt[ft].mean(1)]); ja, jc = len(vt) + i2, len(vt) + len(u2) + np.arange(len(ft))[:, None].repeat(4, 1)
    nft = np.stack([ft, ja, jc, np.roll(ja, 1, 1)], 2).reshape(-1, 4)
    return tot, nf, nft, tvt, ex


it, FT = np.unique(FT, return_inverse=True); FT = FT.reshape(-1, 4); VT = VT[it]
v, f, ft, vt, (rep, we) = p, F, FT, VT, [V.copy(), W.copy()]
for _ in range(2): v, f, ft, vt, (rep, we) = subdividir(v, f, ft, vt, [rep, we])
v = afuera(v)
tri = np.vstack([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); trt = np.vstack([ft[:, [0, 1, 2]], ft[:, [0, 2, 3]]])
g = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
N = np.zeros_like(v)
for i in range(3): np.add.at(N, tri[:, i], g)
N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
if np.einsum('ij,ij->i', N, v - v.mean(0)).mean() < 0: N = -N; tri, trt = tri[:, ::-1], trt[:, ::-1]
# uv del recorte, a todo el cuadrado
a, b = vt.min(0), vt.max(0); print('uv', a, b); vt = (vt - a) / (b - a).max() * .98 + .01
pares, idx = np.unique(np.stack([tri.ravel(), trt.ravel()], 1), axis=0, return_inverse=True); tri2 = idx.reshape(-1, 3)
print('final', len(pares), 'puntos', len(tri2), 'triangulos')

# ---------- pintar la piel ----------
TAM = 1024; pos = np.zeros((TAM, TAM, 3)); hay = np.zeros((TAM, TAM), bool)
for t_, u_ in zip(rep[tri], vt[trt] * TAM - .5):
    lo_, hi_ = np.floor(u_.min(0)).astype(int), np.ceil(u_.max(0)).astype(int) + 1
    xs, ys = np.meshgrid(np.arange(max(lo_[0], 0), min(hi_[0], TAM)), np.arange(max(lo_[1], 0), min(hi_[1], TAM)))
    (ax, ay), (bx, by), (cx, cy) = u_; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-9: continue
    w0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / den; w1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / den; w2 = 1 - w0 - w1
    m = (w0 > -.02) & (w1 > -.02) & (w2 > -.02)
    pos[ys[m], xs[m]] = w0[m][:, None] * t_[0] + w1[m][:, None] * t_[1] + w2[m][:, None] * t_[2]; hay[ys[m], xs[m]] = True
ii = distance_transform_edt(~hay, return_distances=False, return_indices=True); pos = pos[ii[0], ii[1]]
q = pos.reshape(-1, 3); rng = np.random.default_rng(3)


def ruido(frec, sem):
    """Ruido suave en el espacio: no se notan las costuras."""
    r = np.random.default_rng(sem); d = r.normal(size=(24, 3)) * frec; fa = r.uniform(0, 6.28, 24)
    return np.sin(q @ d.T + fa).mean(1) * 2.2


def gauss(c, s): return np.exp(-((q - c) ** 2).sum(1) / (2 * s * s))
dorso = np.clip(-(q - largo * (q @ largo)[:, None]) @ palma / .012 * .5 + .5, 0, 1)
rojo = .22 + .12 * ruido(160, 1) + .08 * ruido(500, 2)
alto = .10 * ruido(2600, 4) + .16 * ruido(1500, 5)         # poros
una = np.zeros(len(q)); surco = np.zeros(len(q))
for d in range(1, 6):
    for i in (1, 2, 3):
        h = cab(f'finger{d}-{i}.R'); sig = cola(f'finger{d}-{i}.R'); u = (sig - h) / np.linalg.norm(sig - h)
        if i > 1 or d > 1:
            rojo += (.34 if i > 1 else .26) * gauss(h - np.cross(EJ[d][0], u) * .006, .0065 if i > 1 else .009)
            s_ = (q - h) @ u; cerca = ((q - h) ** 2).sum(1) < .013 ** 2
            alto -= cerca * (.9 if i > 1 else .3) * np.exp(-(s_ / .0042) ** 2) * (.5 + .5 * np.cos(s_ * 6.283 / .0017 + 1.2 * ruido(300, 9)))   # arruguitas
    a_, c_ = cab(f'finger{d}-3.R'), cola(f'finger{d}-3.R'); L = np.linalg.norm(c_ - a_); u = (c_ - a_) / L; f_ = EJ[d][0]; arr = -np.cross(f_, u)
    rojo += .42 * gauss(c_ - arr * .003, .006)
    r_ = q - a_; s_ = r_ @ u / L; lado = r_ @ f_; up = r_ @ arr
    b3 = W[:, HUESOS.index(f'finger{d}-3.R')] > .9; an = np.ptp(V[b3] @ f_) * .5; cl = (V[b3] @ f_).max() - an - a_ @ f_
    e = (np.abs((s_ - .74) / .27) ** 3 + np.abs((lado - cl) / (an * .74)) ** 3) ** (1 / 3); e = np.where((up > 0) & (np.abs(s_ - .7) < .5), e, 9)
    una = np.maximum(una, np.clip((1 - e) * 9, 0, 1)); surco = np.maximum(surco, np.exp(-((e - 1.03) / .07) ** 2))
    luna = una * np.clip(1 - np.hypot((s_ - .5) / .11, (lado - cl) / (an * .55)), 0, 1)
    rojo -= luna * .5
vena = np.zeros(len(q))
for d in (2, 3, 4):
    a_, b_ = (nud[d] + nud[d + 1]) / 2 * .97, (nud[3] + nud[4]) / 2 * .35; k = np.clip((q - a_) @ (b_ - a_) / ((b_ - a_) @ (b_ - a_)), 0, 1)
    dist = np.linalg.norm(q + .0016 * np.stack([ruido(90, 20 + d)] * 3, 1) - a_ - k[:, None] * (b_ - a_), axis=1); vena = np.maximum(vena, dorso * np.exp(-(np.maximum(dist - .008, 0) / .0022) ** 2) * (k > 0) * (k < 1))
pal, roj, uni, ven = (np.array(c) for c in ((.80, .60, .485), (.74, .40, .335), (.86, .64, .57), (.60, .52, .50)))
rojo = np.clip(rojo, 0, 1)[:, None]; col = pal * (1 - rojo) + roj * rojo
col = col * (1 - .22 * vena[:, None]) + ven * .22 * vena[:, None]
col = col * (1 - una[:, None] * .75) + (uni * (1 - rojo * .25)) * una[:, None] * .75
col *= (1 + .035 * ruido(900, 6) - .22 * surco)[:, None]
lunar = np.zeros(len(q))
for c in V[rng.choice(len(V), 14)]: lunar = np.maximum(lunar, gauss(c, rng.uniform(.0004, .0009)))
col *= (1 - .35 * lunar[:, None])
Image.fromarray((np.clip(col, 0, 1).reshape(TAM, TAM, 3)[::-1] * 255).astype('uint8')).save(f'{OUT}/Mano_Color.png')
alto = alto * (1 - una) - .7 * surco + una * .5 + vena * .5
H = gaussian_filter(alto.reshape(TAM, TAM), .7); gy, gx = np.gradient(H); gx[~hay] = gy[~hay] = 0
n = np.stack([-gx * 1.1, -gy * 1.1, np.ones_like(H)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n[::-1] * .5 + .5) * 255).astype('uint8')).save(f'{OUT}/Mano_Normal.png')

with open(f'{OUT}/mano_celular.bytes', 'wb') as o:
    o.write(struct.pack('<ii6f', len(pares), len(tri2), *x[3:6], *CODO)); o.write(v[pares[:, 0]].astype('<f4').tobytes()); o.write(N[pares[:, 0]].astype('<f4').tobytes())
    o.write(vt[pares[:, 1]].astype('<f4').tobytes()); o.write(tri2.astype('<i4').tobytes())

# ---------- vistas de control ----------
cc = col.reshape(TAM, TAM, 3); hoja = Image.new('RGB', (1560, 620), (40, 42, 48))
tc = cc[np.clip((vt[trt].mean(1)[:, 1] * TAM).astype(int), 0, TAM - 1), np.clip((vt[trt].mean(1)[:, 0] * TAM).astype(int), 0, TAM - 1)]
bx = np.array([[i, j, k] for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]) * CAJA
bf = [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]
for n_, (yaw, pit) in enumerate(((0, 0), (180, 0), (-60, 15), (60, 10))):
    R = Rot.from_euler('yx', [yaw, pit], degrees=True); A = R.apply(v); B = R.apply(bx); im = Image.new('RGB', (390, 620), (40, 42, 48)); dr = ImageDraw.Draw(im)
    xy = lambda a: np.stack([195 + a[..., 0] * 2300, 230 - a[..., 1] * 2300], -1)
    gg = np.cross(A[tri[:, 1]] - A[tri[:, 0]], A[tri[:, 2]] - A[tri[:, 0]]); gg /= np.maximum(np.linalg.norm(gg, axis=1, keepdims=True), 1e-12)
    ver = -gg[:, 2]; luz = np.clip(gg @ np.array([-.45, .6, -.66]), 0, 1) * .85 + .25
    L = [(A[tri[i], 2].mean(), xy(A[tri[i]]), tuple((np.clip(tc[i] * luz[i], 0, 1) * 255).astype(int))) for i in np.where(ver > 0)[0]]
    for c in bf:
        # el celular, en cuadraditos para que el orden de dibujado salga bien
        P = B[list(c)]
        for i in range(14):
            for j in range(14):
                z = [P[0] + (P[1] - P[0]) * a_ + (P[3] - P[0]) * b_ for a_, b_ in ((i / 14, j / 14), ((i + 1) / 14, j / 14), ((i + 1) / 14, (j + 1) / 14), (i / 14, (j + 1) / 14))]
                z = np.array(z); L.append((z[:, 2].mean(), xy(z), (18, 20, 26)))
    for _, pts, c in sorted(L, key=lambda t_: -t_[0]): dr.polygon([tuple(a_) for a_ in pts], fill=c)
    hoja.paste(im, (n_ * 390, 0))
hoja.save(f'{OUT}/control.png')
