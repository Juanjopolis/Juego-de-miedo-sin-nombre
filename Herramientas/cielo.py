"""Dibuja los dos cielos del juego (noche despejada con luna, y tormenta). Uso: python Herramientas/cielo.py"""
import os
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Juego", "Texturas", "Propias")
W, H = 4096, 2048
rng = np.random.default_rng(7)

# Dirección de cada punto, igual que la lee el material "Skybox/Panoramic" de Unity
u = (np.arange(W) + 0.5) / W
v = 1 - (np.arange(H) + 0.5) / H
lon = (0.5 - u) * 2 * np.pi
lat = (1 - v) * np.pi
LON, LAT = np.meshgrid(lon, lat)
X, Y, Z = np.sin(LAT) * np.cos(LON), np.cos(LAT), np.sin(LAT) * np.sin(LON)


def noise(scale, octaves, seed):
    """Nubes: ruido suave en 3D, así no se nota la costura."""
    g = np.random.default_rng(seed).random((32, 32, 32))
    out, amp, tot = np.zeros((H, W)), 1.0, 0.0
    for o in range(octaves):
        s = scale * 2 ** o
        c = [np.mod((a * k) * s + 11.3 * o, 32) for a, k in ((X, 1), (Y, 2.2), (Z, 1))]
        i = [np.floor(a).astype(int) % 32 for a in c]
        f = [a - np.floor(a) for a in c]
        f = [a * a * (3 - 2 * a) for a in f]
        r = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    w = (f[0] if dx else 1 - f[0]) * (f[1] if dy else 1 - f[1]) * (f[2] if dz else 1 - f[2])
                    r = r + w * g[(i[0] + dx) % 32, (i[1] + dy) % 32, (i[2] + dz) % 32]
        out += r * amp
        tot += amp
        amp *= 0.5
    return out / tot


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def save(img, name):
    img = img + (rng.random(img.shape) - 0.5) / 255  # sin esto se ven escalones en los degradés
    Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name))


def c(*rgb):
    return np.array(rgb)[None, None, :]


up = np.clip(Y, 0, 1)[..., None]
base = c(0.075, 0.08, 0.115) * (1 - up) ** 3 + c(0.022, 0.032, 0.07) * (1 - (1 - up) ** 3)
base = base + c(0.05, 0.028, 0.01) * np.exp(-up * 14)  # el resplandor de la ciudad

# La luna, en la dirección de donde viene la luz de luna del juego (28 grados de alto, 75 de rumbo)
a, b = np.radians(28), np.radians(75)
m = -np.array([np.cos(a) * np.sin(b), -np.sin(a), np.cos(a) * np.cos(b)])
ang = np.degrees(np.arccos(np.clip(X * m[0] + Y * m[1] + Z * m[2], -1, 1)))

cl = smooth(0.5, 0.72, noise(2.2, 5, 3)) * smooth(0.02, 0.2, Y)
night = base.copy()
n = 5200
sy = rng.random(n) ** 0.8
sl = rng.random(n) * 2 * np.pi
mag = rng.random(n) ** 5
px = ((0.5 - (sl / (2 * np.pi))) % 1 * W).astype(int)
py = (np.arccos(sy) / np.pi * H).astype(int)
for x, y, k in zip(px, py, mag):
    col = np.array([1, 0.95, 0.85]) if rng.random() < 0.3 else np.array([0.8, 0.88, 1])
    wide = max(1, int(round(1 / max(0.15, np.sin(y / H * np.pi)))))
    if y < H and cl[y, x] < 0.3:
        for d in range(wide):
            night[y, (x + d) % W] += col * (0.1 + 0.75 * k)
glow = np.exp(-ang / 9)[..., None] * 0.14 + np.exp(-ang / 2.2)[..., None] * 0.22
night = night * (1 - cl[..., None] * 0.7) + cl[..., None] * (c(0.04, 0.046, 0.07) + glow * c(0.9, 0.95, 1))
night += glow * c(0.6, 0.72, 1) * 0.55
disc = smooth(0.92, 0.84, ang)[..., None]
spots = smooth(0.42, 0.62, noise(42, 3, 9))[..., None]
night = night * (1 - disc) + disc * c(0.98, 0.96, 0.88) * (1 - 0.28 * spots)
save(night, "Cielo_Noche.png")

k = noise(2.6, 6, 21)
storm = c(0.03, 0.036, 0.055) + (smooth(0.3, 0.75, k) * 0.055)[..., None] * c(0.85, 0.95, 1.2)
storm += c(0.03, 0.018, 0.008) * np.exp(-up * 9)
save(storm, "Cielo_Tormenta.png")
