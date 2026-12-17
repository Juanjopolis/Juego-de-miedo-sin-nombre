"""python armar.py <carpeta de lo bajado> <salida> [nombres...]   Arma los sonidos del juego."""
import sys, os, glob, traceback
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, soundfile as sf
import audio as A
B, OUT, solo = sys.argv[1], sys.argv[2], sys.argv[3:]
A.RAW, A.VS, A.VOZ = B + '/raw', B + '/vs', B + '/voz'
import recetas, musica
os.makedirs(OUT, exist_ok=True)
mal = 0
for k, (f, d, w, ch) in recetas.R.items():
    if solo and k not in solo: continue
    if not solo and (os.path.exists(f'{OUT}/{k}.ogg') or os.path.exists(f'{OUT}/{k}_1.ogg')): continue  # ya está
    print('>', k, flush=True)
    try:
        r = f(); r = r if isinstance(r, list) else [r]
        for i, x in enumerate(r):
            assert len(x) > 500 and np.isfinite(x).all(), 'vacio'
            x = A.nivel(x, d, w)
            if ch == 1: x = x.mean(1, keepdims=True)
            n = k if len(r) == 1 else f'{k}_{i + 1}'
            with sf.SoundFile(f'{OUT}/{n}.ogg', 'w', A.SR, ch, format='OGG', subtype='VORBIS') as o:
                for j in range(0, len(x), 8192): o.write(x[j:j + 8192])
            print(f'{n:22s} {len(x) / A.SR:5.1f}s fuerte {A.rms(x):6.1f} pico {abs(x).max():.2f}', flush=True)
    except Exception as e:
        mal += 1; print('MAL', k, repr(e)); traceback.print_exc(limit=-2)
print('errores:', mal)
