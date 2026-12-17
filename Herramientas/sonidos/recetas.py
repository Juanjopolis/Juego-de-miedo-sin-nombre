"""Cómo se arma cada sonido de la casa a partir de grabaciones reales. Cada función devuelve uno o varios audios (variantes)."""
import glob
import numpy as np
from scipy import signal
from audio import *
import audio as A

R = {}


def receta(nombre, fuerte=-14.0, win=0.1, canales=2):
    def d(f): R[nombre] = (f, fuerte, win, canales); return f
    return d


def bombos(): return [leer(f) for f in sorted(glob.glob(f'{A.VS}/*bdrum_fff*'))]


def misc(n): return leer(f'{A.VS}/Miscellania Raw__Misc 1__{n}.wav')


def corta(k, a, b, fi=.003, fo=.05): return fade(S(k, a, b), fi, fo)


def golpe_en(k, i, dur, antes=.01, umbral=-18, hueco=.12, fo=.08):
    """El golpe número i de una grabación con muchos."""
    x = S(k); g = golpes(x, umbral, hueco); t = max(0, g[i % len(g)] - antes)
    return fade(x[int(t * SR):int((t + dur) * SR)], .001, fo)


# ---------- Puertas ----------

@receta('puerta_abrir', -19)
def _():
    h = golpe_en('picaporte2', 0, .35)
    return [fade(mezcla((0, h, -4), (.12, tono(corta('puerta_dormitorio', 2.0, 2.9), p), 0), (.2, tono(corta('puerta_hogar', a, b), p), -7)), .002, .25)
            for p, a, b in ((0, 5.0, 6.0), (-1.5, 9.0, 9.6), (1, 6.1, 7.2))]


@receta('puerta_cerrar', -17)
def _(): return [fade(mezcla((0, corta('puerta_hogar', a, a + .7), -10), (.45, corta('puerta_dormitorio', b, b + .6), 0)), .01, .2) for a, b in ((8.6, 7.6), (10.6, 13.0), (5.4, 7.6))]


@receta('picaporte', -19)
def _(): return [corta('picaporte', a, b, .005, .1) for a, b in ((.05, 1.05), (2.65, 3.3), (5.55, 6.25))]


@receta('puerta_chirrido', -17, .3)
def _(): return fade(eco(filtro(tono(S('puerta_chirrido', 1.0, 7.6), -2), 70), 1.2, .18), .05, .5)


@receta('puerta_empujon', -15, .3)
def _(): return fade(eco(tono(corta('puerta_wood03', .45, 2.2), -1), .9, .15), .02, .4)


def hulk(i):
    """Un golpe como para tirar la puerta abajo: madera que cruje, un grave que se siente en el pecho y el marco que tiembla."""
    sl = [0.0, 2.2, 6.1, 8.5, 11.1, 12.9][i % 6]
    b = bombos()
    x = mezcla(
        (0, golpe_en('puerta_puno', i + 1, .5), 5),
        (0, corta('puerta_slam3', sl, sl + .6, .001, .2), 3),
        (.005, golpe_en('puerta_swing', i, .7, fo=.3), 1),
        (0, filtro(golpe_en('hammer', i, .9, fo=.4), None, 900), 4),
        (0, tono(corta('thud', .1, 1.6, .001, .7), -3), 3),
        (0, filtro(tono(b[i % 2][:int(1.4 * SR)], -5), None, 220), 6),
        (.03, filtro(S('puerta_rattle', .2, 1.1), 500), -8),
        (.01, corta('cuerpo', 0, .5, .001, .2), -2))
    return fade(satura(nivel(x, -9, .05), 1.8), .001, .25)


# Cuándo cae cada golpe: el juego usa los mismos tiempos para sacudir la puerta y la cámara (DoorBang.cs)
TIEMPOS = ((0, .55, 1.05, 1.5), (0, .36, .72, 1.08, 1.5, 1.95), (0, .8, 1.1, 1.4, 1.7, 2.0, 2.6))


@receta('golpes_puerta', -5, .08)
def _(): return [eco(mezcla(*[(t, hulk(i), 2 if i == len(ts) - 1 else -2 * (i % 3 == 1)) for i, t in enumerate(ts)]), 1.6, .22, 2500, 60) for ts in TIEMPOS]


@receta('golpe_solo', -5, .08)
def _(): return eco(mezcla((0, hulk(0), 0), (.004, hulk(3), 0)), 2.2, .3, 2200, 50)


@receta('golpes_ventana', -13, .05)
def _():
    return [eco(mezcla(*[(t, golpe_en('vidrio_puerta', i + k, .4), 0) for k, t in enumerate(ts)]), .8, .15) for i, ts in ((0, (0, .28, .56)), (4, (0, .5)), (7, (0, .2, .4, .95)))]


@receta('roce_vidrio', -16, .3)
def _(): return [fade(eco(corta('vidrio_rub', a, b, .02, .2), .8, .2), .01, .3) for a, b in ((.8, 3.2), (15.4, 17.2), (46.6, 49.7))]


# ---------- Vidrio, loza, cocina ----------

@receta('vaso', -6, .05)
def _():
    """El vaso que se rompe solo: estalla, y los pedazos siguen cayendo."""
    v = [leer(f) for f in sorted(glob.glob(f'{A.VS}/*glass_break*'))]
    x = mezcla((0, S('vidrio_pint', .05, 2.0), 6), (0, S('vidrio_shards16', 4.15, 5.4), 4), (0, v[0], 2), (.06, v[2], -2), (.22, S('vidrio_shards', 3.25, 4.2), -5), (.55, S('vidrio_shards', 7.6, 8.4), -8), (.9, S('vidrio_shards', 9.1, 9.8), -10))
    return eco(x, 1.5, .25, 8000, 300)


@receta('vidrio_pisar', -16, .05)
def _(): return [corta('vidrio_shards', a, a + .5) for a in (5.15, 7.65, 10.55)]


@receta('loza', -20, .05)
def _(): return [corta('platos', .05, .7), corta('platos', 5.45, 6.0), corta('dishes', .05, .7), corta('dishes', .9, 1.8), corta('taza', 2.65, 3.2)]


@receta('bowl', -5, .05)
def _():
    g = [S('bandeja', a, a + 1.6) for a in (.15, 4.45, 8.15, 11.95)]
    m = [misc(f'metal_hit{i}') for i in (1, 5)]
    x = mezcla((0, g[0], 4), (0, m[0], 2), (.02, tono(m[1], -3), 0), (.45, g[1], -2), (.8, g[2], -5), (1.1, g[3], -8), (1.3, S('bowl_metal', 46.0, 47.6), -8), (1.5, tono(S('bowl_metal', 61.2, 63.4), 4), -14))
    return eco(x, 1.8, .25, 6000, 150)


@receta('canilla', -22, .3)
def _(): return loop(S('canilla', 9.9, 15.3), .8)


@receta('agua', -18, .3)
def _(): return fade(mezcla((0, S('canilla', 3.2, 5.8), 0), (0, filtro(gliss(S('canilla_corta', 2, 4.6), -4, 5), 400), -3)), .08, .25)


@receta('trago', -18, .05)
def _():
    g = corta('trago', .45, 1.0)
    return mezcla((0, g, 0), (.62, tono(g, -.7), -1), (1.2, tono(g, .4), -1), (1.85, tono(g, -1.1), -2))


@receta('heladera', -26, .5)
def _(): return loop(S('heladera', 8, 30), 2)


@receta('heladera_abrir', -18)
def _(): return fade(S('heladera_abre', .05, 1.2), .002, .3)


@receta('heladera_cerrar', -16)
def _(): return corta('heladera_cierra', 3.15, 4.0, .002, .2)


@receta('cisterna', -15, .3)
def _(): return mezcla((0, fade(S('inodoro', 4.0, 12), .05, 4), 0), (0, corta('inodoro', .15, .5), -3))


@receta('gota', -15, .03)
def _():
    g = [golpe_en('gota_sangre', i, .35, fo=.15) for i in range(6)]
    return eco(mezcla((.1, g[0], 0), (1.45, tono(g[3], 1), -1), (2.9, tono(g[4], -1), 0), (4.2, g[5], -2), largo=5.4), .7, .25)[:int(5.4 * SR)]


@receta('gota_bowl', -15, .03)
def _():
    x = S('gota_metal'); g = golpes(x, -8, .25)
    k = [fade(x[int(max(0, t - .01) * SR):int((t + .45) * SR)], .001, .2) for t in g[:5]]
    return mezcla(*[(.1 + 1.4 * i + .12 * (i % 2), k[i % len(k)], 0) for i in range(4)], largo=5.6)


# ---------- Pasos, telas, casa ----------

@receta('paso', -22, .05, 1)
def _(): return [tono(golpe_en('paso_media', i, .3, hueco=.4), -1) for i in (0, 3, 8, 9, 5)]


@receta('paso_madera', -20, .05, 1)
def _():
    s = [golpe_en('paso_escalera', i, .32, hueco=.45) for i in range(0, 12, 2)]
    m = [golpe_en('paso_media', i, .3, hueco=.4) for i in (0, 3, 8, 9, 5, 2)]
    return [mezcla((0, filtro(a, None, 1400), 0), (.01, b, 0)) for a, b in zip(s, m)]


@receta('pasos_corriendo', -8, .05)
def _():
    """Alguien que pasa corriendo por el pasillo, descalzo y pesado."""
    s = [tono(golpe_en('paso_escalera', i, .4, hueco=.45), -3) for i in range(9)]
    b = bombos(); L = []
    for k in range(9):
        t = .17 * k; p = -1 + 2 * k / 8; g = -abs(k - 4) * 1.6
        L += [(t, pan(s[k], p * .9), g), (t, pan(filtro(tono(b[k % 2][:SR // 2], -2), None, 160), p * .9), g - 6)]
    return eco(mezcla(*L), 1.1, .3, 3000, 60)


@receta('crujido', -19, .1)
def _(): return [corta('crujido_piso', a, b, .01, .2) for a, b in ((0, 1.6), (6.3, 7.2), (10.8, 12.6), (17.3, 18.9), (22.4, 24.6))] + [corta('crujido_madera', 1.0, 2.6, .05, .3)]


@receta('cama', -20, .1)
def _(): return [fade(mezcla((0, tono(S('tela1', .1, .8), -2), 0), (.15, corta('crujido_piso', a, b, .01, .2), -8)), .01, .2) for a, b in ((6.3, 7.1), (10.9, 12))]


@receta('tela', -20, .05)
def _(): return [corta('tela1', .15, .8, .005, .1), corta('tela1', 1.65, 2.3, .005, .1), corta('tela2', .05, .95, .005, .1), corta('tela3', .05, .5, .005, .1)]


@receta('toalla', -18, .05)
def _(): return mezcla((0, S('tela3', .05, .55), 0), (.22, S('tela1', .1, .9), 2), (.5, tono(S('tela2', 1.35, 2.1), -3), -2))


@receta('cortina', -17, .1)
def _(): return [corta('cortina1', .3, 1.0, .01, .15), corta('cortina1', 7.4, 8.0, .01, .15), corta('cortina1', 14.1, 14.8, .01, .15), corta('cortina2', 7.1, 7.8, .01, .15)]


@receta('cortina_viento', -24, .3)
def _(): return loop(mezcla(*[(i * 1.1, tono(corta('tela2', .05, .95, .2, .3), -5 + i % 3), -(i % 2) * 3) for i in range(8)], largo=8.8), 1)


@receta('click', -18, .02, 1)
def _(): return [S('luz_doble', 0, .3), tono(S('luz_doble', 0, .3), .7)]


@receta('interruptor', -15, .02)
def _(): return [S('luz_click'), S('luz_doble', 0, .35)]


@receta('reloj', -22, .02)
def _(): return S('reloj', 0, 8.0)


@receta('reloj_campana', -16, .3)
def _(): return fade(S('reloj_pie', 17.0, 28.5), .01, 2)


@receta('foco_quemado', -6, .05)
def _(): return eco(mezcla((0, S('foco'), 4), (0, S('fusible', 0, 1.4), 0), (.02, misc('glass_break5'), -6)), 1.2, .2)


@receta('corte_luz', -10, .1)
def _(): return eco(mezcla((0, S('foco', 0, .5), 0), (.03, gliss(S('zumbido', 1, 3.2), 0, -14, .6), 12), (0, filtro(tono(bombos()[0], -4), None, 200), 2), (0, golpe_en('puerta_slam3', 1, .6), -8)), 2.0, .3, 2500)


@receta('zumbido_tele', -30, .3)
def _(): return loop(S('zumbido', 1, 9), 1)


@receta('estatica', -18, .1)
def _(): return loop(filtro(S('estatica', 1.2, 3.2), 150, 7000), .2)


@receta('estatica_fuerte', -7, .1)
def _(): return fade(mezcla((0, S('estatica', 1.0, 3.3), 3), (0, satura(S('radio', 7.7, 8.6), 3), 0), (.9, satura(S('radio', 1.5, 1.8), 3), 0), (0, gliss(S('zumbido', 1, 3), 12, -6), 6)), .001, .15)


@receta('tele_off', -15, .05)
def _(): return mezcla((0, S('luz_click'), 0), (.01, fade(S('estatica', 1.2, 1.5), 0, .25), -6), (.01, gliss(fade(S('zumbido', 1, 1.8), 0, .7), 18, -8), 4))


@receta('perro', -20, .1)
def _(): return [fade(S('perro', a, b), .01, .3) for a, b in ((.0, 3.7), (8.6, 10.2), (15.9, 20.2))]


@receta('moto', -18, .3)
def _(): return fade(filtro(S('moto', 3.5, 14.5), None, 2500), 2, 3)


@receta('grillos', -24, .5)
def _(): return loop(mezcla((0, S('grillos', 30, 62), 0), (0, filtro(S('viento_silbido', 12, 44), None, 900), -24)), 3)


@receta('viento', -20, .5)
def _(): return loop(S('viento_silbido', 14, 46), 3)


@receta('lluvia', -22, .5)
def _(): return loop(mezcla((0, S('lluvia_vidrio', .5, 30), 0), (0, S('lluvia_gotas', 1, 30.5), -8)), 3)


@receta('trueno', -6, .2)
def _(): return [fade(S('trueno_cerca', 1.0, 11), .002, 4), fade(S('trueno_crack', 6.7, 19), .005, 5)]


@receta('trueno2', -10, .3)
def _(): return [fade(S('trueno_int', 2.2, 14), .05, 4), fade(S('trueno_lejos', .6, 13), .05, 4)]


@receta('trueno_encima', -4, .1)
def _(): return fade(mezcla((0, S('trueno_cerca2', 1.95, 8), 3), (0, S('trueno_cerca', 1.05, 9), 2), (0, filtro(tono(bombos()[0], -6), None, 180), 4)), .001, 3)


# ---------- Gordito ----------

@receta('maullido', -17, .1)
def _(): return [corta('gato3', .05, 1.2, .01, .1), corta('gato3', 2.15, 3.3, .01, .1), tono(corta('gato31', 0, 1.0, .01, .1), -1)]


@receta('maullido_corto', -18, .1)
def _(): return [corta('gato14', .25, 1.1, .01, .1), corta('gato63', .35, 1.1, .01, .1), corta('gato63', 2.65, 3.3, .01, .1)]


@receta('gato_bufido', -8, .1)
def _(): return eco(mezcla((0, S('bufido', .25, 1.9), 0), (.1, gliss(S('gato3', 2.1, 3.3), 3, -2), 3)), .8, .2)


@receta('ronroneo', -26, .3)
def _():
    n = int(6 * SR); t = np.arange(n) / SR
    b = filtro(np.random.default_rng(3).standard_normal((n, 2)).astype('float32'), 40, 420)
    e = (.5 + .5 * signal.sawtooth(2 * np.pi * 25 * t, .3)) ** 2 * (.45 + .55 * np.abs(np.sin(np.pi * t / 1.5)))
    return loop(b * e[:, None].astype('float32'), .4)


@receta('pis_chorro', -17, .2)
def _(): return fade(filtro(S('pis', 3.05, 9.2), 250), .1, .4)


@receta('pis_pisar', -12, .05)
def _(): return mezcla((0, S('pisada_mojada', .05, 1.0), 0), (.03, S('barro', .05, .9), -6))


@receta('media_mojada', -15, .05)
def _(): return mezcla((0, S('barro', .9, 2.2), 0), (.25, S('gota_sangre', 10.4, 10.9), -3), (.1, S('tela2', .05, .9), -8))


@receta('gato_salto', -20, .05)
def _(): return mezcla((0, golpe_en('paso_media', 0, .3, hueco=.4), 0), (.05, golpe_en('paso_media', 8, .3, hueco=.4), -4))


# ---------- Luis ----------

def pum():
    g = golpes(S('latido2'), -10, .5); b = S('latido2', max(0, g[1] - .03), g[1] + .8)
    return mezcla((0, fade(b, .005, .2), 0), (0, filtro(b, None, 90), 6))


@receta('latido', -12, .1)
def _(): return mezcla((0, pum(), 0), (1.0, pum(), 0), (2.0, pum(), -1))


@receta('latido_loop', -14, .1)
def _(): return mezcla((0, pum(), 0), (1.0, pum(), 0), largo=2.0)


@receta('respiracion', -17, .2)
def _(): return fade(S('respira_tiembla', 3, 13), .2, 1)


@receta('respira_susto', -13, .1)
def _(): return [fade(S('suspiro', .1, .9), .005, .2), fade(S('respira_12', 0, 1.1), .005, .2)]


@receta('respira_agitado', -18, .2)
def _(): return loop(S('respira_tiembla', 12, 25), 1)


@receta('bostezo', -18, .2)
def _(): return corta('bostezo', 6.8, 9.2, .05, .2)


@receta('acorde', -16, .1)
def _():
    g = S('guitarra'); return [fade(g, .002, .4), fade(tono(g, -2), .002, .4), fade(tono(g, 3), .002, .4)]


@receta('notificacion', -15, .05)
def _(): return mezcla((0, S('notif'), 0), (0, filtro(S('vibra', .05, .75), 60, 1200), -6))


@receta('vibra', -16, .05)
def _(): return filtro(mezcla((0, S('vibra', .05, .75), 0), (1.0, S('vibra', 1.0, 1.7), 0)), 60, 2500)


# ---------- Voces (provisorias hasta grabar actores) ----------

def voz(k, a, b, semis=0, techo=1000, seg_eco=.25):
    """Gente de verdad hablando, pero como a través de una pared: se oye la voz y no las palabras."""
    x = leer(f'{A.VOZ}/{k}.mp3', a, b)
    x = tono(x, semis) if semis else x
    n = int(.03 * SR); m = np.abs(x).max(1); e = signal.oaconvolve(m, np.ones(n) / n, 'same')
    x = x[signal.fftconvolve((e > e.max() * .05).astype('float32'), np.ones(int(.35 * SR)), 'same') > .5]  # saca los silencios largos
    return eco(filtro(x, 120, techo, 3), seg_eco, .15, 1200)


@receta('voz_mujer', -20, .3, 1)
def _(): return voz('bible_rva_01_genesis_v_2_1806_librivoxa', 40, 85)


@receta('voz_abu', -20, .3, 1)
def _(): return filtro(tono(voz('labarraca_2002_librivox', 40, 80, 0, 1500), 1.2), 300, 1900)


@receta('voz_grave', -20, .3, 1)
def _(): return voz('gerona_1105_librivox', 35, 75, -3)


@receta('voz_hombre_extrana', -9, .2)
def _():
    """Pegada a la oreja: un hombre que susurra algo que casi se entiende."""
    s = mezcla((0, S('susurro', .85, 3.3), 0), (.06, tono(S('susurro', .85, 3.3), -5), -2))
    v = filtro(tono(leer(f'{A.VOZ}/flordesantidad_2004_librivox.mp3', 60, 62.6), -4), 90, 700)
    return fade(eco(pan(mezcla((0, s, 2), (.1, v, 2)), -.75), 1.4, .25, 3500), .02, .6)


@receta('balbuceo', -16, .2)
def _(): return fade(tono(S('lenguas', 10, 19), -4), .1, 1)


@receta('llanto', -20, .3)
def _(): return fade(eco(filtro(tono(S('llanto', 0, 18), -1), 150, 3000), 2.2, .5), .3, 2)


@receta('chistido', -9, .05)
def _():
    n = int(.55 * SR); r = np.random.default_rng(5).standard_normal((n, 2)).astype('float32')
    e = np.interp(np.arange(n) / SR, [0, .03, .1, .42, .55], [0, .8, 1, .7, 0]).astype('float32')
    h = filtro(r, 2200, 8500) * e[:, None]
    return eco(pan(mezcla((0, h, 0), (0, S('respira_mal', .5, 1.1), -4)), -.8), 1.6, .3, 6000)


@receta('susurros', -24, .3)
def _(): return loop(eco(mezcla((0, pan(S('susurro', 0, 11), -.8), 0), (1.7, pan(tono(S('susurro', 0, 11), -3), .8), -2), (4, S('susurro3', 1.4, 4.6), -2), (0, pan(S('lenguas', 5, 18), .3), -8), largo=13), 2, .6), 1.5)


@receta('risa', -14, .1)
def _(): return eco(pan(tono(S('risa'), -2), .5), 2.5, .5, 4000)


@receta('respira_ella', -14, .3)
def _(): return fade(eco(mezcla((0, tono(S('respira_mal'), -4), 0), (3.6, tono(S('respira_mal'), -6), 0), (7.6, tono(S('respira_fantasma', 2.5, 7.5), -5), 2)), 1.4, .25), .2, 1)


@receta('paso_ella', -11, .05)
def _():
    """Arrastra los pies."""
    return [eco(mezcla((0, tono(golpe_en('paso_escalera', i, .5, hueco=.45), -6), 0), (.12, tono(S('raspa', 0, .9), -6), -8), (0, filtro(tono(bombos()[0][:SR], -4), None, 120), -6)), .9, .25) for i in (0, 4, 9)]


@receta('roce', -14, .1)
def _(): return eco(mezcla((0, S('paso_ente'), 0), (0, S('whoosh_m'), -2)), 1.6, .3)
