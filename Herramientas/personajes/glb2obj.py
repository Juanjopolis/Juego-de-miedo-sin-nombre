import json, struct, sys, numpy as np
src, out = sys.argv[1], sys.argv[2]
b = open(src, 'rb').read()
n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); off = 20 + n + 8; bin_ = b[off:]
def acc(i):
    a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]
    cnt = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
    dt = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]
    s = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.frombuffer(bin_, dt, a['count'] * cnt, s).reshape(-1, cnt)
p = j['meshes'][0]['primitives'][0]; at = p['attributes']
V, N, T, I = acc(at['POSITION']), acc(at['NORMAL']), acc(at['TEXCOORD_0']), acc(p['indices']).ravel()
node = j['nodes'][0]; print('node', {k: v for k, v in node.items() if k != 'mesh'})
print('min', V.min(0), 'max', V.max(0), 'tris', len(I) // 3)
with open(out + '.obj', 'w') as o:
    o.write('mtllib gato.mtl\nusemtl gato\n')
    for v in V: o.write('v %.5f %.5f %.5f\n' % tuple(v))
    for t in T: o.write('vt %.5f %.5f\n' % (t[0], 1 - t[1]))
    for v in N: o.write('vn %.4f %.4f %.4f\n' % tuple(v))
    for k in range(0, len(I), 3):
        a, c, d = I[k] + 1, I[k + 1] + 1, I[k + 2] + 1
        o.write('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (a, a, a, c, c, c, d, d, d))
for k, im in enumerate(j['images']):
    bv = j['bufferViews'][im['bufferView']]; s = bv.get('byteOffset', 0)
    open(f'{out}_tex{k}.jpg', 'wb').write(bin_[s:s + bv['byteLength']])
