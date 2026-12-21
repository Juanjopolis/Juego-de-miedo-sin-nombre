"""El Gordito: toma el gato CC0 de Mint (tuxedo-cat.glb ya pasado a .obj) y lo engorda: panza y lomo anchos y bajos,
cuello grueso, cola más corta; lo lleva a metros con los pies en el piso. python gordo.py <obj> <salida.obj>"""
import sys, numpy as np
src, out = sys.argv[1], sys.argv[2]
V, VT, F, FT = [], [], [], []
for l in open(src):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': VT.append([float(x) for x in p[1:3]])
    elif p[0] == 'f':
        q = [x.split('/') for x in p[1:]]; F.append([int(x[0]) - 1 for x in q]); FT.append([int(x[1]) - 1 for x in q])
V, VT, F, FT = np.array(V), np.array(VT), np.array(F), np.array(FT)
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
x, y, z = V.T.copy()
piso = y.min()
# ventana del tronco: del cuello a la cadera, sin las patas (que están abajo) ni la cabeza
# un huevo gordo: el peso máximo está en la panza, abajo y al medio; el lomo y el pecho se redondean
dz = (z + 0.12) / 0.62
wz = np.clip(1 - dz * dz, 0, 1) ** 0.7
wy = ss(-0.62, -0.28, y)
w = wz * wy
y0 = 0.03                                   # centro del tronco
# Cada corte del cuerpo se agranda como un óvalo, parejo arriba y abajo: de atrás se ve redondo, no una pera
x2 = x * (1 + 0.72 * w)
y2 = y0 + (y - y0) * (1 + 0.30 * w) - 0.045 * w
# La panza que cuelga baja casi hasta el piso: acortar un poco el tramo de las patas visibles
# Cuello y cachetes un poco más gruesos
wc = ss(0.15, 0.4, z) * ss(-0.1, 0.25, y) * (1 - ss(0.62, 0.8, y))
x2 = x2 * (1 + 0.18 * wc)
# Cola un poco más corta
z2 = z.copy()
V2 = np.stack([x2, y2, z2], 1)
V2[:, 1] -= V2[:, 1].min()
V2 *= 0.30                                    # el modelo viene en un tamaño de 1,9 de largo: gato de ~55 cm
print('alto', V2[:, 1].max(), 'largo', np.ptp(V2[:, 2]), 'ancho', np.ptp(V2[:, 0]))
# normales: promedio por posición, así no se ven costuras
key = np.round(V2, 5); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel()
N = np.zeros_like(V2)
fn = np.cross(V2[F[:, 1]] - V2[F[:, 0]], V2[F[:, 2]] - V2[F[:, 0]])
for k in range(3): np.add.at(N, F[:, k], fn)
acc = np.zeros((inv.max() + 1, 3)); np.add.at(acc, inv, N); N = acc[inv]
N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
with open(out, 'w') as o:
    o.write('mtllib gato.mtl\nusemtl gato\n')
    for v in V2: o.write('v %.5f %.5f %.5f\n' % tuple(v))
    for t in VT: o.write('vt %.5f %.5f\n' % tuple(t))
    for n in N: o.write('vn %.4f %.4f %.4f\n' % tuple(n))
    for f, ft in zip(F, FT): o.write('f ' + ' '.join(f'{a + 1}/{b + 1}/{a + 1}' for a, b in zip(f, ft)) + '\n')
