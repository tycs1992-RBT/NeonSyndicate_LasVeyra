"""Proof of the crystal letters of the title: reads the stroke table of TitleLetters.cs and draws the name the way
TitleStage.DrawName does (shadow, dark edge, body by the facet rule, lit upper half), over a dusk coloured ground.
blender -b --factory-startup -P title_name_show.py -- <UI folder> <out png>"""
import sys, re, os, math
import numpy as np
import OpenImageIO as oiio

ui, out = sys.argv[sys.argv.index('--') + 1:][:2]
src = open(os.path.join(ui, 'TitleLetters.cs'), encoding='utf-8').read()
tab = {m.group(1): [float(v.rstrip('f')) for v in m.group(2).split(',')] for m in re.finditer(r'float\[\] (\w) = \{([^}]*)\}', src)}
name = re.search(r'Name = "([^"]*)"', src).group(1); place = re.search(r'Place = "([^"]*)"', src).group(1)
W, H = 1920, 420
yy, xx = np.mgrid[0:H, 0:W].astype(float)
img = np.zeros((H, W, 3)); img[:] = np.array([.16, .10, .26]) * (1 - yy[..., None] / H * .5) + np.array([.55, .28, .20]) * (yy[..., None] / H) * .6
wide = lambda c: 2.4 if c == ' ' else 1. if c == 'I' else 4.


def strokes(text, high, gap, y):
    unit = high / 6.; total = sum(wide(c) + (gap if i else 0) for i, c in enumerate(text)) * unit; x = (W - total) / 2; res = []
    for c in text:
        s = tab.get(c, [])
        for k in range(0, len(s), 4): res.append(((x + s[k] * unit, y + s[k + 1] * unit), (x + s[k + 2] * unit, y + s[k + 3] * unit)))
        x += (wide(c) + gap) * unit
    return res


def lay(mask, col, a=1.):
    global img
    m = (np.clip(mask, 0, 1) * a)[..., None]; img = img * (1 - m) + np.array(col) * m


def bar(a, b, thick, grow=0., off=(0, 0)):
    """the bar with a point at each end, as coverage; also the coordinate across it"""
    ax, ay = a[0] + off[0], a[1] + off[1]; d = np.array(b) - np.array(a); L = np.hypot(*d); u = d / L; h = thick / 2 + grow
    px = (xx - ax) * u[0] + (yy - ay) * u[1]; py = -(xx - ax) * u[1] + (yy - ay) * u[0]
    over = np.maximum(np.maximum(-px, px - L), 0)
    return np.clip(h - np.abs(py) - over + .5, 0, 1), px, py, L, u


for text, high, gap, y, thick, pale in ((name, 104., 1.15, 60., 15., False), (place, 30., 2.6, 190., 5., True)):
    S = strokes(text, high, gap, y)
    for a, b in S: lay(bar(a, b, thick + 4, 0, (3, 5))[0], (0, 0, 0), .55)
    for a, b in S: lay(bar(a, b, thick, 2.5)[0], (.10, .04, .22))
    for a, b in S:
        m, px, py, L, u = bar(a, b, thick); nx, ny = -u[1], u[0]; lit = .35 + .65 * abs(nx * -.6 + ny * -.8)
        body = (.62, .52, .90) if pale else tuple(np.array([.30, .15, .62]) * (1 - lit) + np.array([.62, .40, .98]) * lit); lay(m, body)
    for a, b in S:
        m, px, py, L, u = bar(a, b, thick); nx, ny = -u[1], u[0]; lit = .35 + .65 * abs(nx * -.6 + ny * -.8); h = thick / 2
        inside = (px > 0) & (px < L)
        lay(m * inside * (py < -h * .1), (.90, .86, 1.) if pale else (.80, .68, 1.), .30 + .45 * lit)
        lay(m * inside * (np.abs(py + h * .07) < max(.75, thick * .05)), (1, .96, 1), .35)
o = oiio.ImageOutput.create(out); o.open(out, oiio.ImageSpec(W, H, 3, 'uint8')); o.write_image((np.clip(img, 0, 1) * 255 + .5).astype(np.uint8)); o.close(); print('NAME', out)
