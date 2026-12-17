"""Recorta los videos de Wikimedia Commons (CC0) a la pantalla del celular.   python videos.py <bajados> <salida>"""
import av, sys, os
A, B = sys.argv[1], sys.argv[2]
W, H = 336, 720
# salida, archivo, desde, hasta, centro x, centro y, zoom
L = [('clip_1', 'Moomin1', 0, 14, .42, .55, 1.15), ('clip_2', 'Three', 0, 13, .62, .5, 1), ('clip_3', 'Howling', 26, 39, .66, .5, 1),
     ('clip_4', 'Drilling', 27, 41, .36, .5, 1), ('clip_5', 'Red_fox', 14, 27, .52, .5, 2.2), ('clip_6', 'Black_cat', 46, 59, .45, .5, 1), ('clip_7', 'Pr_par', 8.2, 15, .5, .55, 1)]
for sal, arch, a, b, cx, cy, z in L:
    f = next(x for x in os.listdir(A) if x.startswith(arch))
    c = av.open(f'{A}/{f}'); o = av.open(f'{B}/{sal}.mp4', 'w'); s = o.add_stream('libx264', rate=25)
    s.width, s.height, s.pix_fmt = W, H, 'yuv420p'; s.options = {'crf': '24', 'preset': 'slow', 'profile': 'main'}
    n = 0
    for fr in c.decode(video=0):
        if fr.time < a: continue
        if fr.time > b: break
        while a + n / 25 <= fr.time:
            im = fr.to_image(); h = im.height / z; w = min(h * W / H, im.width); h = w * H / W
            x = min(max(cx * im.width - w / 2, 0), im.width - w); y = min(max(cy * im.height - h / 2, 0), im.height - h)
            q = av.VideoFrame.from_image(im.resize((W, H), 3, (x, y, x + w, y + h)))
            q.pts = n; n += 1
            for p in s.encode(q): o.mux(p)
    for p in s.encode(): o.mux(p)
    o.close(); print(sal, n / 25, 's', os.path.getsize(f'{B}/{sal}.mp4') // 1024, 'KB')
