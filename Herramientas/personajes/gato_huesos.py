"""Esqueleto del Gordito (en metros, pies en y=0, mirando a +z). python gato_huesos.py <salida.json>"""
import json, sys
def l(n, p, h, t, r): return dict(name=n, parent=p, head=h, tail=t, radius=r)
H = [l('Hips', None, [0, .27, -.13], [0, .27, -.02], .16), l('Spine', 'Hips', [0, .27, -.02], [0, .27, .12], .17),
     l('Neck', 'Spine', [0, .29, .14], [0, .36, .21], .085), l('Head', 'Neck', [0, .36, .21], [0, .41, .27], .1),
     l('Tail1', 'Hips', [0, .27, -.17], [0, .24, -.21], .04), l('Tail2', 'Tail1', [0, .24, -.21], [0, .2, -.25], .035), l('Tail3', 'Tail2', [0, .2, -.25], [0, .155, -.29], .035)]
for s, n in ((1, 'L'), (-1, 'R')):
    H += [l('FrontUpper' + n, 'Spine', [.06 * s, .24, .12], [.055 * s, .13, .115], .06), l('FrontLower' + n, 'FrontUpper' + n, [.055 * s, .13, .115], [.05 * s, .05, .12], .045),
          l('FrontPaw' + n, 'FrontLower' + n, [.05 * s, .05, .12], [.045 * s, 0, .15], .04),
          l('HindUpper' + n, 'Hips', [.07 * s, .25, -.14], [.06 * s, .14, -.11], .075), l('HindLower' + n, 'HindUpper' + n, [.06 * s, .14, -.11], [.055 * s, .06, -.13], .05),
          l('HindPaw' + n, 'HindLower' + n, [.055 * s, .06, -.13], [.05 * s, 0, -.1], .04)]
json.dump(H, open(sys.argv[1], 'w'), indent=1)
