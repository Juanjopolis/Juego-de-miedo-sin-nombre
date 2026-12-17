"""Herramientas chicas de edición de sonido: cortar, afinar, mezclar, reverberar, hacer loops."""
import glob, os, re
import numpy as np, soundfile as sf
from scipy import signal

SR = 44100
RAW = VS = VOZ = None  # carpetas de lo bajado
_c = {}


def leer(path, a=0.0, b=None):
    k = (path, a, b)
    if k not in _c:
        if path.endswith('.mp3'):  # saltar adentro de un mp3 cuelga la librería: se lee de corrido
            with sf.SoundFile(path) as f: sr = f.samplerate; x = f.read(int((b or 120) * sr), always_2d=True, dtype='float32')[int(a * sr):]
        else:
            i = sf.info(path)
            x, sr = sf.read(path, start=int(a * i.samplerate), frames=-1 if b is None else int((b - a) * i.samplerate), always_2d=True, dtype='float32')
        x = x[:, :2] if x.shape[1] >= 2 else np.repeat(x, 2, 1)
        if sr != SR:
            g = np.gcd(sr, SR)
            x = signal.resample_poly(x, SR // g, sr // g, axis=0).astype('float32')
        _c[k] = x
    return _c[k].copy()


def S(k, a=0.0, b=None): return leer(f'{RAW}/{k}.wav', a, b)


def mono(x): return np.repeat(x.mean(1, keepdims=True), 2, 1)


def db(x, g): return x * 10 ** (g / 20)


def rms(x, win=0.1):
    """El momento más fuerte (promedio en ventanas cortas), en dB."""
    m = (x ** 2).mean(1); w = max(1, int(win * SR))
    k = np.cumsum(np.concatenate([[0.], m.astype('float64')]))
    c = (k[w:] - k[:-w]) / w if len(m) > w else np.array([m.mean()])
    return 10 * np.log10(c.max() + 1e-12)


def lim(x, techo=0.94, k=1.0):
    """Limitador suave: más fuerte sin que raspe."""
    x = x * k
    a = np.abs(x).max(1)
    w = int(.004 * SR)
    from scipy.ndimage import maximum_filter1d, uniform_filter1d
    e = uniform_filter1d(maximum_filter1d(a, 2 * w + 1), w)
    g = np.minimum(1, techo / np.maximum(e, 1e-6))
    return np.clip(x * g[:, None], -techo, techo).astype('float32')


def nivel(x, objetivo, win=0.1, techo=0.94): return lim(db(x, objetivo - rms(x, win)), techo)


def fade(x, a=0.003, b=0.03):
    n = len(x); e = np.ones(n, 'float32')
    i, j = min(n, int(a * SR)), min(n, int(b * SR))
    if i: e[:i] *= np.linspace(0, 1, i)
    if j: e[-j:] *= np.linspace(1, 0, j) ** 1.5
    return x * e[:, None]


def tono(x, semis):
    """Más grave o más agudo (y más lento o más rápido), como una cinta."""
    r = 2 ** (semis / 12); n = int(len(x) / r)
    t = np.arange(n) * r
    return np.stack([np.interp(t, np.arange(len(x)), x[:, c]) for c in (0, 1)], 1).astype('float32')


def gliss(x, s0, s1, curva=1.0):
    n = len(x); k = np.linspace(0, 1, n) ** curva
    t = np.cumsum(2 ** ((s0 + (s1 - s0) * k) / 12)); t = t[t < n - 1]
    return np.stack([np.interp(t, np.arange(n), x[:, c]) for c in (0, 1)], 1).astype('float32')


def filtro(x, lo=None, hi=None, orden=2):
    if lo: x = signal.sosfilt(signal.butter(orden, lo, 'hp', fs=SR, output='sos'), x, axis=0)
    if hi: x = signal.sosfilt(signal.butter(orden, min(hi, SR * .49), 'lp', fs=SR, output='sos'), x, axis=0)
    return x.astype('float32')


def satura(x, k): return (np.tanh(x * k) / np.tanh(k)).astype('float32')


def eco(x, seg=1.5, mojado=0.3, hi=5000, lo=150, pre=0.01, semilla=1):
    r = np.random.default_rng(semilla); n = int(seg * SR)
    ir = r.standard_normal((n, 2)) * np.exp(-6.9 * np.arange(n) / n)[:, None]
    ir = filtro(ir.astype('float32'), lo, hi); ir /= np.sqrt((ir ** 2).sum(0)).max()
    x2 = np.vstack([x, np.zeros((n, 2), 'float32')])
    w = np.stack([signal.fftconvolve(x2[:, c], ir[:, c])[:len(x2)] for c in (0, 1)], 1)
    d = int(pre * SR); w = np.vstack([np.zeros((d, 2)), w])[:len(x2)]
    return (x2 + w * mojado).astype('float32')


def pan(x, p):
    """-1 izquierda, 1 derecha."""
    a = (p + 1) * np.pi / 4
    return x * np.array([np.cos(a), np.sin(a)], 'float32') * 1.414


def mezcla(*capas, largo=None):
    """capas: (segundo, sonido, dB)."""
    n = int(largo * SR) if largo else max(int(t * SR) + len(x) for t, x, g in capas)
    o = np.zeros((n, 2), 'float32')
    for t, x, g in capas:
        i = int(t * SR); m = min(len(x), n - i)
        if m > 0: o[i:i + m] += db(x[:m], g)
    return o


def loop(x, cruce=1.0):
    """El final se funde con el principio: se repite sin que se note."""
    n = int(cruce * SR); k = np.linspace(0, 1, n)[:, None] ** .5; q = np.linspace(1, 0, n)[:, None] ** .5
    o = x[:-n].copy(); o[:n] = x[:n] * k + x[-n:] * q
    return o.astype('float32')


def estira(x, seg, cruce=0.5):
    """Repite un sonido sostenido hasta cubrir tantos segundos."""
    n = int(cruce * SR); o = x.copy(); L = int(seg * SR)
    k = np.linspace(0, 1, n)[:, None] ** .5
    while len(o) < L:
        a = o[-n:] * k[::-1] + x[:n] * k
        o = np.vstack([o[:-n], a, x[n:]])
    return o[:L].astype('float32')


def golpes(x, umbral=-18, hueco=0.12):
    """Segundos donde empieza cada golpe."""
    m = np.abs(x).max(1); w = int(.005 * SR); e = m[:len(m) // w * w].reshape(-1, w).max(1)
    th = e.max() * 10 ** (umbral / 20); r = []; last = -9
    for i, v in enumerate(e):
        t = i * .005
        if v > th:
            if t - last > hueco: r.append(t)
            last = t
    return r


PC = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
_ix = {}


def nota(carpeta, midi, fuerte=True, dur=None, rr=0):
    """Una nota de la orquesta (VSCO 2): busca la muestra más cercana y la afina."""
    if carpeta not in _ix:
        L = []
        for f in glob.glob(f'{VS}/*{carpeta}*.wav'):
            m = re.search(r'_([A-G]#?)(\d)(?:_|\.)', f[len(VS):]) if 'Piano' not in carpeta else None
            if m: p = PC[m[1]] + 12 * (int(m[2]) + 2)
            elif 'Piano' in carpeta:
                m = re.search(r'_(\d{3})\.wav', f); p = 21 + int(m[1]) * 2 if m else None
            else: continue
            v = re.search(r'_v(\d)', f)
            L.append((p, int(v[1]) if v else 2, f))
        _ix[carpeta] = L
    L = _ix[carpeta]; top = max(v for _, v, _ in L)
    c = [(abs(p - midi), p, f) for p, v, f in L if (v == top) == fuerte] or [(abs(p - midi), p, f) for p, v, f in L]
    m = min(c)[0]; c = sorted(x for x in c if x[0] == m)
    _, p, f = c[rr % len(c)]
    x = leer(f); g = golpes(x, -30)
    if g: x = x[int(max(0, g[0] - .01) * SR):]
    x = tono(x, midi - p) if midi != p else x
    if dur: x = fade(x[:int(dur * SR)], .002, min(.12, dur / 3))
    return x
