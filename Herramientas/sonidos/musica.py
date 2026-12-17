"""La música y los sustos: una orquesta real (VSCO 2) tocando cosas que no debería."""
import numpy as np
from audio import *
import audio as A
from recetas import receta, bombos, corta, golpe_en


def racimo(carpeta, notas, seg, fuerte=True):
    """Muchas cuerdas sosteniendo notas pegadas: suena a que algo está mal."""
    L = []
    for i, n in enumerate(notas):
        x = estira(nota(carpeta, n, fuerte)[int(.15 * SR):int(5.2 * SR)], seg, 1.0)
        L.append((0, pan(x, -.7 + 1.4 * i / max(1, len(notas) - 1)), -3))
    return mezcla(*L, largo=seg)


def ola(seg, periodo, fase=0, piso=.25):
    t = np.arange(int(seg * SR)) / SR
    return (piso + (1 - piso) * (.5 - .5 * np.cos(2 * np.pi * (t / periodo + fase))))[:, None].astype('float32')


# ---------- El pasillo: cinco capas que duran lo mismo, arrancan juntas y se van sumando ----------

LP = 32.0


@receta('pasillo_1', -22, 1)
def _():
    """Grave: dos contrabajos casi en la misma nota, que se pelean."""
    x = mezcla((0, racimo('SusNV', [28, 29], LP + 2, False), 0), (0, estira(filtro(S('dron_oscuro', 8, 28), None, 400), LP + 2, 2), -6))
    return loop(x * ola(LP + 2, LP / 4, 0, .5), 2)


@receta('pasillo_2', -20, .5)
def _():
    """Pulso: el contrabajo raspado que empuja, como un corazón que no es tuyo."""
    L = []; paso = .5; b = bombos()
    for k in range(int(LP / paso)):
        n = [28, 28, 29, 28, 28, 28, 31, 29][k % 8]
        L.append((k * paso, nota('Contrabass__Spic', n, True, .45, k), 0 if k % 4 == 0 else -6))
        if k % 4 == 0: L += [(k * paso, filtro(tono(b[k // 4 % 2], -3), None, 150), -2), (k * paso + .25, filtro(tono(b[1], -4), None, 130), -8)]
    return eco(mezcla(*L, largo=LP), .9, .2, 2500)[:int(LP * SR)]


@receta('pasillo_3', -18, 1)
def _():
    """Violas y chelos temblando."""
    a = racimo('Cello Section__trem', [48, 49, 54], LP + 2); b = racimo('Viola Section__trem', [59, 60, 61, 65], LP + 2)
    return loop(mezcla((0, a * ola(LP + 2, LP / 2), 0), (0, b * ola(LP + 2, LP / 4, .5, .15), 0)), 2)


@receta('pasillo_4', -15, 1)
def _():
    """Violines que suben y suben, desafinando, y no llegan nunca."""
    L = []
    for k in range(4):
        for i, n in enumerate((76, 77, 78, 82)):
            x = estira(nota('Violin Section__Trem', n + k % 2)[int(.1 * SR):int(5 * SR)], 11.5, 1)
            L.append((k * 8, pan(fade(gliss(x, 0, 3.5, 1.6), 3.5, 2.5), -.8 + .5 * i), -3))
    x = mezcla(*L, largo=LP + 2)
    x[:2 * SR] += x[-2 * SR:]
    return x[:int(LP * SR)]


@receta('pasillo_5', -13, .5)
def _():
    """Lo último: chirridos, susurros y arcos que raspan. No deja pensar."""
    c = [S('contrabajo_grito'), S('contrabajo_baja'), S('contrabajo_ball'), fade(S('platillo', .1, 6), .5, 2), fade(S('platillo2', .1, 6), .5, 2)]
    r = np.random.default_rng(11); L = []; t = 0.0; k = 0
    while t < LP - 3:
        L.append((t, pan(tono(c[k % 5], float(r.integers(-4, 5))), float(r.uniform(-.9, .9))), -2 - 4 * (k % 5 > 2)))
        t += float(r.uniform(.7, 1.5)); k += 1
    for b in range(64):
        L.append((b * .5, pan(nota('Solo Violin__spic', 88 + (b * 5) % 4, True, .25, b), .6 * (-1) ** b), -7 if b % 2 else -4))
    L.append((0, estira(S('susurro', 0, 11), LP, 1), -2))
    return eco(mezcla(*L, largo=LP), 1.4, .25)[:int(LP * SR)]


# ---------- Fondos ----------

@receta('tension', -20, 1)
def _():
    """Fondo de inquietud para caminar solo por la casa."""
    x = mezcla((0, racimo('SusNV', [28, 34], 26, False), -2), (0, estira(S('dron_eerie', 2, 22), 26, 2), -4), (0, racimo('Violin Section__Trem', [83, 84], 26, False) * ola(26, 13, 0, .02), -6))
    return loop(x, 2)


@receta('dron_noche', -26, 1)
def _(): return loop(mezcla((0, filtro(S('dron_oscuro', 5, 45), None, 900), 0), (0, filtro(S('dron_caldera', 5, 45), None, 500), -4)), 4)


@receta('dron_presencia', -22, 1)
def _(): return loop(mezcla((0, S('dron_presencia', 4, 34), 0), (0, filtro(S('dron_pulso', 4, 34), None, 1500), -6)), 3)


@receta('suspenso', -17, .5)
def _():
    """Sube unos segundos y se corta: lo que pasa después es el susto."""
    x = S('sube_cuerda', 1.5, 5.45); y = S('sube_secc', 2.5, 8.1)
    return fade(mezcla((max(0, len(y) - len(x)) / SR, x, 2), (0, y, -2)), .6, .01)


@receta('violonchelo', -8, .1)
def _():
    """Golpe grave de chelos y contrabajos."""
    return [eco(mezcla((0, S('golpe_cello', 0, 7), 0), (0, filtro(tono(bombos()[0], -5), None, 200), 2)), 2, .2), eco(mezcla((0, S('golpe_bajo', .15, 6), 0), (0, nota('Contrabass__Trem', 28, True, 5), 0)), 2, .2)]


@receta('piano_roto', -16, .2)
def _(): return [eco(nota('Piano__Player_dyn1', n, True, 6), 3, .4) for n in (39, 40, 46)]


@receta('musica_tele', -17, .5)
def _():
    """Tango de película vieja: violín, piano y contrabajo de verdad, pasados por el parlantito de una tele."""
    mel = [76, 77, 76, 75, 76, 81, 79, 77, 76, 74, 72, 71, 72, 74, 76, 69, 76, 77, 76, 75, 76, 84, 83, 81, 79, 77, 76, 74, 76, 72, 69, 69]
    bajo = [45, 45, 52, 45, 41, 41, 48, 41, 43, 43, 50, 43, 40, 40, 47, 40]
    ac = [(57, 60, 64), (57, 60, 65), (59, 62, 67), (56, 59, 64)]
    L = []; T = .5
    for k, n in enumerate(mel): L.append((k * T, gliss(nota('Solo Violin__Arco Vib', n, True, T * 1.15), -.35, 0, .15), 0))
    for b in range(8):
        for k, t in enumerate((0, .75, 1, 1.5)): L.append((b * 2 + t, nota('Contrabass__Pizz', bajo[b % 4 * 4 + k], True, .45, b), 0))
        for t in (0, .5, 1, 1.5, 1.75):
            for n in ac[b % 4]: L.append((b * 2 + t, nota('Piano__Player_dyn2', n, True, .3 if t else .45), -9))
    x = eco(mezcla(*L, largo=16.0), .8, .3)[:16 * SR]
    x = satura(filtro(mono(x), 260, 3600, 3) * 3, 1.6)
    r = np.random.default_rng(2); n = len(x); c = np.zeros((n, 1), 'float32'); c[r.integers(0, n, 240), 0] = r.uniform(-.5, .5, 240)
    t = np.arange(n) / SR; y = np.interp(np.arange(n) + 28 * np.sin(2 * np.pi * t * 1.25), np.arange(n), x[:, 0])  # el disco gira torcido
    y = np.stack([y, y], 1).astype('float32')
    return y + filtro(np.repeat(c, 2, 1), 900, 6000) * .6 + filtro(r.standard_normal((n, 2)).astype('float32'), 700, 4000) * .006


# ---------- Los videitos del celular: música alegre de fondo, tocada con los mismos instrumentos ----------

def parlantito(x, bajo=300): return filtro(satura(x * 1.5, 1.3), bajo, 7000)


@receta('clip_musica_1', -17, .5)
def _():
    """Pizzicato travieso: el de los videos de gatos."""
    mel = [72, 0, 76, 79, 0, 76, 72, 0, 71, 0, 74, 77, 0, 74, 71, 0, 72, 0, 76, 79, 84, 0, 83, 81, 79, 77, 76, 74, 72, 0, 72, 0]
    baj = [48, 55, 48, 55, 43, 50, 43, 50, 48, 55, 45, 52, 43, 50, 48, 48]; T = .21; L = []
    for k, n in enumerate(mel):
        if n: L.append((k * T, pan(nota('Solo Violin__spic', n, True, .3, k), .3), 0))
    for k, n in enumerate(baj): L.append((k * 2 * T, nota('Contrabass__Pizz', n - 12, True, .5, k), 0))
    return parlantito(eco(mezcla(*L, largo=32 * T), .5, .15))[:int(32 * T * SR)]


@receta('clip_musica_2', -17, .5)
def _():
    """Valsecito de piano, tierno."""
    mel = [76, 79, 84, 83, 79, 76, 77, 81, 86, 84, 81, 77, 79, 83, 86, 89, 86, 83, 84, 88, 91, 84, 0, 0]
    ac = [(48, 64, 67), (53, 65, 69), (43, 62, 65), (48, 64, 67)]; T = .24; L = []
    for k, n in enumerate(mel * 2):
        if n: L.append((k * T, nota('Piano__Player_dyn2', n, True, .8), 0))
    for b in range(16):
        a = ac[(b // 2) % 4]
        L.append((b * 3 * T, nota('Piano__Player_dyn2', a[0], True, .7), -4))
        for j in (1, 2):
            for n in a[1:]: L.append(((b * 3 + j) * T, nota('Piano__Player_dyn1', n, True, .35), -4))
    return parlantito(eco(mezcla(*L, largo=48 * T), .9, .2))[:int(48 * T * SR)]


@receta('clip_musica_3', -16, .5)
def _():
    """Ritmo movido: bombo, aplauso de madera y contrabajo."""
    b = bombos(); T = .125; L = []
    r = np.random.default_rng(1).standard_normal((int(.12 * SR), 2)).astype('float32')
    pal = fade(filtro(r, 900, 5000) * np.exp(-np.linspace(0, 7, len(r)))[:, None].astype('float32'), .001, .03); hat = fade(filtro(r[:int(.04 * SR)], 6000), .001, .02)
    for k in range(64):
        if k % 8 in (0, 3, 6): L.append((k * T, fade(filtro(b[k % 2], None, 220)[:int(.3 * SR)], .001, .1), 2))
        if k % 8 == 4: L.append((k * T, pal, -8))
        if k % 2 == 0: L.append((k * T, hat, -20))
        n = [33, 0, 0, 33, 0, 36, 38, 0][k % 8]
        if n: L.append((k * T, nota('Contrabass__Pizz', n + (0, 0, -4, -2)[k // 16], True, .35, k), 0))
        m = [69, 0, 72, 0, 76, 0, 74, 72][k % 8]
        if m and k // 16 % 2: L.append((k * T, nota('Piano__Player_dyn3', m, True, .25), -5))
    return parlantito(mezcla(*L, largo=64 * T), 120)[:int(64 * T * SR)]


@receta('clip_musica_4', -20, .5)
def _():
    """Piano para dormir. Casi. Hay una nota que no va."""
    L = []; T = .55
    for k, n in enumerate([57, 64, 69, 72, 76, 72, 69, 64, 53, 60, 65, 69, 72, 69, 65, 60, 55, 62, 67, 71, 74, 71, 67, 62, 52, 59, 64, 68, 70, 68, 64, 59]):
        L.append((k * T, nota('Piano__Player_dyn1', n, True, 2.5), 0))
    return eco(mezcla(*L, largo=32 * T), 2.5, .4)[:int(32 * T * SR)]


# ---------- Sustos: cada uno distinto, todos al palo ----------

def chirrido(notas, seg, cae=-1.5):
    """Todos los violines de golpe, en las cuerdas más agudas."""
    L = []
    for i, n in enumerate(notas):
        L.append((0, pan(gliss(nota('Violin Section__Trem', n, True, seg), 0, cae), -.8 + 1.6 * i / len(notas)), 0))
        L.append((0, pan(nota('Solo Violin__spic', n + 1, True, .5, i), .5), 2))
    return fade(mezcla(*L), .001, seg * .5)


def base(i=0): return mezcla((0, filtro(tono(bombos()[i % 2], -6), None, 180), 4), (0, tono(S('thud', .1, 3), -2), 2))


def susto(nombre, capas, sat=1.4, cola=2.6):
    @receta(nombre, -4, .08)
    def _(): return eco(satura(mezcla(*capas()), sat), cola, .33)


susto('susto_sombra', lambda: ((0, S('golpe_cuerda'), 4), (0, chirrido((86, 87, 88, 92), 2.2), 2), (0, S('contrabajo_grito'), 2), (0, base(), 2), (0, S('whoosh_f'), 0)))
susto('susto_ventana', lambda: ((0, S('golpe_h14', .05), 4), (0, chirrido((83, 84, 89, 90), 3.2, 2), 2), (0, golpe_en('vidrio_puerta', 8, .5), 4), (0, base(1), 2), (.3, fade(S('vidrio_rub', 15.4, 17.2), .05, .5), -6)))
susto('susto_campera', lambda: ((0, S('golpe_alto'), 3), (0, S('golpe_bajo', .15), 3), (0, chirrido((81, 82, 88), 2.5), 0), (.1, S('risa2', 0, 1.0), -12), (0, base(), 1)))
susto('susto_gordito', lambda: ((0, S('golpe_alto'), 2), (0, S('bufido', .25, 1.9), 2), (.05, gliss(S('gato3', 2.1, 3.3), 5, -3), 5), (0, chirrido((85, 86, 91), 1.8), 0), (0, base(), 0)), 1.4, 2)
susto('susto_atras', lambda: ((0, S('golpe_h22', .5), 3), (0, S('golpe_cello', 0, 6), 2), (0, chirrido((80, 81, 87), 2.2), 0), (0, base(1), 2), (0, S('suspiro', .1, .9), 0)), 1.3)
susto('susto_pasillo', lambda: ((0, S('golpe_zenith', .25), 2), (0, S('golpe_sine', .2), 0), (0, chirrido((84, 85, 86, 91), 3, 3), 0), (0, base(), 3), (.2, S('grito6'), -10)), 1.4, 3)


@receta('susto_cama', -5, .1)
def _():
    """La cama vacía: no es un grito, es que se te cae el alma."""
    x = mezcla((0, S('golpe_dioses', 0, 7), 2), (0, S('golpe_gong', 1.65, 9), 0), (0, gliss(racimo('Violin Section__Trem', [76, 77, 82, 83], 6), 0, -5), -2))
    return eco(fade(x, .002, 3), 3, .3)


@receta('susto_corto', -6, .05)
def _(): return [eco(mezcla((0, S('golpe_cuerda'), 2), (0, base(), -2)), 2, .3), eco(mezcla((0, chirrido((87, 88, 93), .9), 0), (0, base(1), 0)), 2, .35)]


def alarido(i):
    g = [S('grito1', .5, 5.9), S('grito4', .15, 4), S('grito2', 0, 3.4), S('grito3'), S('grito5', .4)]
    x = mezcla((0, satura(g[0], 3), 4), (0, satura(g[1], 3), 2), (0, satura(tono(g[3], -2), 2), 1), (.25, satura(tono(g[2], -3), 3), 1), (1.1, satura(tono(g[4], -5 + i), 3), 0), (.9, satura(gliss(g[1], 2, -5), 3), 0),
               (0, chirrido((86, 87, 88, 93), 4, 4), 3), (0, S('golpe_h14', .05), 4), (0, S('golpe_musical', .1, 8), 2), (0, base(), 5), (1.0, base(1), 3), (0, S('contrabajo_grito'), 2), (1.8, S('contrabajo_baja'), 2))
    return eco(satura(nivel(x, -7, .1), 2.2), 2.5, .2)


@receta('screamer', -2.5, .1)
def _(): return alarido(0)


@receta('screamer_final', -2.5, .1)
def _(): return mezcla((0, alarido(2), 0), (0, satura(S('susto_voz', .15, 2.2), 3), 0))
