"""The second dressing of Rimehollow and the Veilwell (sprint F5, maker places2): what the first dressing left bare.
Rime: a ragged skirt of wind carved snow round the whole plinth, drifts and ice shards, icicles and two frozen banners at
the hole in the fall with a red pointed window deep inside, ribs of ice with dark shapes frozen behind panes in the hollow,
pillars, a frozen waterfall, and two hearths of black stone whose fire burns in a cage of ice.
Well: the eye over the gate with lashes of crystal and a needle of light, a well mouth with turning steps and four
leaning stones of the four families, walls in low relief, roots of crystal through the vaults, water along the walls.
  blender -b --factory-startup -t 4 -P place_two.py -- <kit folder to read> <kit folder to write> <picture folder or -> <PlaceMore.Data.cs or -> [+tools=<tools/look/blender>]
Writes place_rime_more.bytes and place_well_more.bytes (near and far level), the table of solid boxes, and one sheet
(old beside new). Frame of each place: origin = gate, x across, y up, z in. Faces look out of their piece (tris())."""
import bpy, sys, os, math, glob, numpy as np
TOOLS = next((x[7:] for x in sys.argv if x.startswith('+tools=')), os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, TOOLS)
import kitlib, place_base as PB, place_dress as PD, place_rime as RI, place_well as WE
from place_dress import UP, V3, nz, Bf, cone, box, sweep, fan, band, rings, circle, wallpt, kite, icicles, near

ICE = (.22, .45, .85, .15); ICE2 = (.03, .10, .32, .3); RED = (1., .16, .04, .85); REDC = (1., .5, .12, .95)
VIO = (.62, .2, 1., .9); VIOD = (.2, .05, .42, .92); WATER = (.16, .1, .4, .4)
FAM = {'ember': (1., .3, .05, .8), 'storm': (.1, .85, .8, .8), 'glass': (.3, .6, 1., .8), 'void': (.6, .2, 1., .8)}
SOLID = {'rime': [], 'well': []}
PATH = {'rime': [(0, 0), (0, 55.5), (0, 62), (0, 90), (0, 119.4), (0, 147.4), (0, 150.4), (0, 154.2)],
        'well': [(-9.3, -33.5), (0, -11.5), (0, -1), (0, 45.75), (0, 75), (0, 108.5), (0, 114), (12, 114)]}


class Dress2(PD.Dress):
    SLOTS = ('stone', 'dark', 'pale', 'crystal', 'light', 'snow', 'ember', 'storm', 'glass', 'void')
    def fam(s, name, fn):
        """runs fn and gives the crystal it made to the surface of one family (the corners keep root to tip)"""
        n0 = len(s.S); fn(); k = s.SLOTS.index(name)
        for i in range(n0, len(s.S)):
            if len(s.S[i]) and s.S[i][0] == 3: s.S[i] = np.full(len(s.S[i]), k)
    def both(s, V, F, slot, n):
        V = np.asarray(V, float); n = nz(n); s.tris(V + n * .02, F, slot, face=n); s.tris(V - n * .02, F, slot, face=-n)


def solid(place, name, c, size): SOLID[place].append((name, float(c[0]), float(c[1]), float(c[2]), float(size[0]), float(size[1]), float(size[2]), 0.))
def slab(D, foot, lean, X, w, h, d, slot, taper=.75):
    """a standing stone that leans along lean (a flat direction) by its length"""
    foot = np.asarray(foot, float); X = nz(X); U = nz(UP + np.asarray(lean, float)); Z = nz(np.cross(X, U)); V = []
    for y, k in ((-2., 1.), (h, taper)):
        for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)): V.append(foot + U * y + X * sx * w / 2 * k + Z * sz * d / 2 * k)
    D.tris(V, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], slot, centre=foot + U * h / 2)
def lancet(o, t, w, y0, ys, ya, n=5):
    """the outline of a pointed window: foot left, up, over the point, down"""
    o = np.asarray(o, float); P = [o - t * w / 2 + UP * y0, o - t * w / 2 + UP * ys]
    for i in range(1, n): f = i / n; P.append(o - t * w / 2 * (1 - f) ** .6 + UP * (ys + (ya - ys) * math.sin(f * math.pi / 2)))
    P.append(o + UP * ya)
    for i in range(n - 1, 0, -1): f = i / n; P.append(o + t * w / 2 * (1 - f) ** .6 + UP * (ys + (ya - ys) * math.sin(f * math.pi / 2)))
    return P + [o + t * w / 2 + UP * ys, o + t * w / 2 + UP * y0]
def stage(D, centre, spawn, R, col, floor=0.):
    """the keeper's place as PlaceMore.Stage builds it in the game: a low disc with a lit rim, two pointed windows of light beside the door behind him"""
    c = V3(centre[0], floor, centre[1]); s = V3(spawn[0], floor, spawn[1]); d = nz(s - c); t = V3(-d[2], 0, d[0])
    cone(D, s, UP, 2.4, 2.3, .1, 24, 'stone'); col = np.array(col); dim = col * (1, 1, 1, 0)
    band(D, circle((s[0], s[2]), floor + .12, 2.05, 24), circle((s[0], s[2]), floor + .12, 2.3, 24), dim, col, closed=True)
    band(D, circle((s[0], s[2]), floor + .03, 2.4, 24), circle((s[0], s[2]), floor + .03, 3.3, 24), col * (1, 1, 1, .6), dim, closed=True)
    for sg in (-1, 1):
        a = math.asin(3.9 / R) * sg; dd = d * math.cos(a) + t * math.sin(a); tt = V3(-dd[2], 0, dd[0]); o = c + dd * (R - .22)
        P = lancet(o, tt, 3., floor + .5, floor + 4.6, floor + 6.6); fan(D, P, col, -dd, mid=o + UP * (floor + 2.6), midcol=col * (.45, .45, .45, .75))
def beam(D, at, col, h=6.):
    col = np.array(col); A = [np.asarray(at, float) + V3(math.cos(a) * .55, 0, math.sin(a) * .55) for a in np.arange(6) * math.pi / 3]
    Bq = [np.asarray(at, float) + UP * h + V3(math.cos(a) * .22, 0, math.sin(a) * .22) for a in np.arange(6) * math.pi / 3]
    for i in range(6): j = (i + 1) % 6; D.tris([A[i], A[j], Bq[j], Bq[i]], [(0, 1, 2, 3)], 'light', centre=np.asarray(at, float) + UP * h / 2, col=np.array([col * (1, 1, 1, .5)] * 2 + [col * (1, 1, 1, 0)] * 2))
def gem(D, at, size, slot='crystal'):
    cone(D, np.asarray(at, float), UP, size * .5, size * .5, .001, 6, slot, tip=size * .6); cone(D, np.asarray(at, float), -UP, size * .5, size * .5, .001, 6, slot, tip=size * .6)


# ---------------------------------------------------------------- Rimehollow
def zf(y):
    try: return float(RI.zf(y))
    except Exception: return RI.FZ
def skirt(D, x0, x1, z0, z1):
    g = D.g; step = 1.5; per = []
    def corner(x, z, a0):
        for a in (22.5, 45., 67.5): r = math.radians(a0 + a); per.append((x, z, math.cos(r), math.sin(r)))
    for x in np.arange(x0, x1, step): per.append((x, z0, 0., -1.))
    corner(x1, z0, -90)
    for z in np.arange(z0, z1, step): per.append((x1, z, 1., 0.))
    corner(x1, z1, 0)
    for x in np.arange(x1, x0, -step): per.append((x, z1, 0., 1.))
    corner(x0, z1, 90)
    for z in np.arange(z1, z0, -step): per.append((x0, z, -1., 0.))
    corner(x0, z0, 180)
    rows = []
    for i, (x, z, nx, nzz) in enumerate(per):
        t = i * step; w = float(np.clip(4.5 + 1.2 * math.sin(t * .37) + 1.0 * math.sin(t * .9 + 2.) + (g.random() - .5) * 1.6, 3., 6.))
        lip = .04 + .2 * max(0., math.sin(t * .23 + .7)) * g.random(); front = nzz < -.9 and abs(x) < 7.
        if front: lip = .02
        o = V3(x, 0, z); n = V3(nx, 0, nzz); wob = (g.random() - .5) * .7
        rows.append([o - n * (1.7 + wob) + UP * .025, o - n * .15 + UP * lip, o + n * w * .45 + UP * (-.3 - .25 * g.random()), o + n * w + UP * -2.3, o + n * (w + .8) + UP * -7.])
    m = len(rows)
    for i in range(m):
        a, b = rows[i], rows[(i + 1) % m]
        for k in range(4): D.tris([a[k], b[k], b[k + 1], a[k + 1]], [(0, 1, 2, 3)], 'snow', face=UP + (a[k + 1] - a[k]) * (0 if k < 3 else .2))
    return per
def drift(D, c, d, L, W, H):
    """a ridge the wind cut: a long gentle back, a sharp crest, a short steep nose"""
    c = np.asarray(c, float); d = nz(d); s = V3(-d[2], 0, d[0]); a = c - d * L * .62; b = c + d * L * .38; l = c + s * W / 2; r = c - s * W / 2; top = c + d * L * .2 + UP * H + s * W * .12
    D.tris([a, l, b, r, top], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'snow', face=UP)
def rime(D):
    g = D.g; x0, x1, z0, z1 = -35., 35., -1., 159.
    D.floor = 0.; D.keep = True; per = skirt(D, x0, x1, z0, z1); D.keep = False
    wind = V3(1., 0, .35); n = 0
    while n < 150:                                       # drifts on the rim of the plinth, never where he walks in or climbs
        side = g.integers(4); u = g.random(); inn = .6 + 3.6 * g.random()
        x, z = ((x0 + inn, z0 + u * (z1 - z0)), (x1 - inn, z0 + u * (z1 - z0)), (x0 + u * (x1 - x0), z0 + inn), (x0 + u * (x1 - x0), z1 - inn))[side]
        if (abs(x) < 9. and z < 14.) or (-32. < x < -6. and z < 28.): continue
        drift(D, (x, .02, z), wind + V3(g.random() - .5, 0, g.random() - .5) * .5, 2. + 3.2 * g.random(), .8 + .9 * g.random(), .09 + .17 * g.random()); n += 1
    for i in range(0, len(per), 5):                      # shards of ice stand in the skirt, outside the edge
        x, z, nx, nzz = per[i]
        if nzz < -.9 and abs(x) < 9.: continue
        q = g.random(4); b = V3(x + nx * (.9 + 1.5 * q[0]), -.5, z + nzz * (.9 + 1.5 * q[0])); h = .8 + 1.5 * q[1]
        D.keep = q[1] > .6; cone(D, b, UP + V3(nx, 0, nzz) * .35 + V3(q[2] - .5, 0, q[3] - .5) * .4, .2 + .1 * h, .1, h * .7, 5, 'crystal', tip=h * .3, rot=q[2] * 6); D.keep = False
    # the hole in the fall: icicles under its lintel, two frozen banners beside it, and a red pointed window deep inside
    hx, sill, top = RI.HOLE; D.floor = sill; zt = zf(top - .1)
    icicles(D, [V3(x, top - .05, zt + .3) for x in np.arange(-hx + .3, hx, .42)], .7, 2.4)
    D.keep = True
    for sg in (-1, 1):
        xc = sg * (hx + 2.4); ys = np.linspace(top - .4, sill - .2, 11); L = []; Rr = []
        for k, y in enumerate(ys):
            v = k / 10.; zz = zf(y) - 1.1 - .32 * math.sin(v * 5.2 + sg) * v - .5 * v * v; sway = .35 * v * v * sg
            L.append(V3(xc - 1.2 + sway, y, zz + .12 * math.sin(v * 9.))); Rr.append(V3(xc + 1.2 + sway, y, zz - .12 * math.sin(v * 9.)))
        L[-1] = L[-1] + UP * .9; Q = [(k, k + 1, 12 + k, 11 + k) for k in range(10)]
        D.both(L[:7] + [L[6]] * 4 + Rr[:7] + [Rr[6]] * 4, Q[:6], 'dark', V3(0, 0, -1)); D.both(L[6:] + [L[-1]] * 6 + Rr[6:] + [Rr[-1]] * 6, Q[:4], 'pale', V3(0, 0, -1))
        box(D, V3(xc, top - .3, zf(top - .3) - 1.1), (2.9, .2, .2), 'dark'); box(D, V3(xc, top - .3, zf(top - .3) - .5), (.2, .2, 1.4), 'dark'); icicles(D, [V3(xc + x, top - .4, zf(top - .3) - 1.1) for x in (-.9, -.3, .4, .95)], .3, .9)
        D.keep = False; icicles(D, [(L[-1] + Rr[-1]) / 2 + V3(x, -.5, 0) for x in (-.5, 0., .45)], .4, 1.1); D.keep = True
    zw = RI.GZ[1] - .28; o = V3(0, 0, zw); t = V3(1, 0, 0); y0 = RI.GY[2] + 5.5
    P = lancet(o, t, 4.2, y0, y0 + 4.2, min(y0 + 7.2, RI.GROOF - .3)); fan(D, P, RED, V3(0, 0, -1), mid=o + UP * (y0 + 3.), midcol=REDC)
    Pi = lancet(o - V3(0, 0, .04), t, 1.5, y0 + .5, y0 + 3.4, y0 + 5.2); fan(D, Pi, REDC, V3(0, 0, -1), mid=o + UP * (y0 + 2.4), midcol=(1., .82, .4, 1.))
    sweep(D, P, V3(0, 0, -1), .32, .22, 'stone', .1)
    oh = V3(0, 0, 62.4); Ph = lancet(oh, t, 3.2, sill + 2.6, sill + 5., top - .35); fan(D, Ph, RED, V3(0, 0, -1), mid=oh + UP * (sill + 4.4), midcol=REDC)
    D.keep = False
    Pw, tw, nw = wallpt(RI.HC, RI.HR - .14, 90); fan(D, lancet(Pw, tw, 2.6, 5.35, 6.1, 6.85), RED, nw, mid=Pw + UP * 6., midcol=REDC)
    # the hollow: ribs of ice, dark shapes frozen behind panes, pillars, the frozen waterfall
    D.floor = 0.; c = RI.HC; R = RI.HR - .04; wall = RI.HWALL
    man = [(-.45, .3), (.45, .3), (.62, 1.6), (.36, 2.6), (.24, 3.), (0., 3.4), (-.24, 3.), (-.36, 2.6), (-.62, 1.6)]
    for k in range(20):
        a = 18 * k + 9
        if near(a, 90, 20) or near(a, 270, 20): continue
        P, t, n = wallpt(c, R, a); fall = near(a, 0, 10)
        if not fall:
            cone(D, P + n * .05, UP, .34, .2, wall, 6, 'crystal', tip=.5, rot=k)
            cone(D, P + n * .05, UP + n * .1, .5, .3, .5, 6, 'snow')
        b = a + 9
        if near(b, 90, 20) or near(b, 270, 20) or near(b, 0, 12): continue
        P, t, n = wallpt(c, R * math.cos(math.radians(9)), b); w = 2 * R * math.sin(math.radians(9)) - .8
        if k % 2 == 0:
            s = 1.15 + .35 * g.random(); lean = (g.random() - .5) * .5; V = [P + t * (x * s + lean * y * .2) + UP * (y * s + .2) + n * .04 for x, y in man]
            D.tris(V, [(0, 1, 2), (0, 2, 8), (8, 2, 3), (8, 3, 7), (7, 3, 4), (7, 4, 6), (6, 4, 5)], 'dark', face=n)
        band(D, [P - t * w / 2 + UP * .25 + n * .1, P + t * w / 2 + UP * .25 + n * .1], [P - t * w / 2 + UP * 5.6 + n * .1, P + t * w / 2 + UP * 5.6 + n * .1], ICE2, ICE, face=n)
        if k % 4 == 1:
            Q = P + n * .7; cone(D, Q, UP, .5, .42, wall + .4, 8, 'stone'); box(D, Q + UP * .25, (1.2, .5, 1.2), 'stone', t, n); box(D, Q + UP * (wall - .2), (1.15, .4, 1.15), 'stone', t, n)
            icicles(D, [Q + UP * (wall - .45) + t * x + n * z for x, z in ((-.5, 0), (.5, 0), (0, .5))], .5, 1.3); solid('rime', 'hollow pillar', Q + UP * wall / 2, (1.2, wall, 1.2))
    P, t, n = wallpt(c, R, 0)
    for j in range(11):
        u = (j - 5) / 5.; q = g.random(3); foot = P + t * u * 1.7 + n * (.2 + .5 * (1 - u * u) * (.6 + .4 * q[0])); head = P + t * u * 1.5 + n * .1 + UP * (wall + .3)
        cone(D, foot, head - foot, .3 + .16 * q[1], .16 + .1 * q[2], float(np.linalg.norm(head - foot)), 5, 'crystal', rot=q[0] * 6)
    band(D, [P - t * 1.9 + UP * .2 + n * .08, P + t * 1.9 + UP * .2 + n * .08], [P - t * 1.7 + UP * wall + n * .08, P + t * 1.7 + UP * wall + n * .08], (.15, .4, .9, .25), (.05, .15, .4, .12), face=n)
    cone(D, P + n * .5 - UP * .05, UP, 2., .9, .4, 10, 'snow'); solid('rime', 'frozen fall', P + n * .45 + UP * 1.3, (1.3, 2.6, 3.8))
    # the shrine: a hearth of black stone round each bowl, its fire in a cage of ice
    for sg in (-1, 1):
        o = V3(sg * 3.2, 0, 156.); D.floor = 0.
        box(D, o + V3(0, 1.7, .72), (2., 3.4, .3), 'dark'); box(D, o + V3(0, 3.25, .35), (2.3, .34, 1.1), 'dark')
        for s2 in (-1, 1): box(D, o + V3(s2 * .86, .8, .1), (.3, 1.6, 1.3), 'dark'); box(D, o + V3(s2 * .86, 1.75, .1), (.42, .3, 1.42), 'dark')
        box(D, o + V3(0, .12, -.1), (2.2, .24, 1.9), 'dark')
        apex = o + UP * 2.75
        for i in range(6):
            a = i * math.pi / 3 + .52; f = o + V3(math.cos(a) * .62, .82, math.sin(a) * .62 - .05); cone(D, f, apex - f, .075, .04, float(np.linalg.norm(apex - f)) * .97, 4, 'crystal', rot=i)
        for y, r in ((1.3, .47), (1.9, .29)): sweep(D, circle((o[0], o[2] - .05), y, r, 6), UP, .07, .035, 'crystal', .035, closed=True)
        gem(D, apex + UP * .1, .34)
        kite(D, o + V3(0, 1.45, -.05), 1.05, .44, V3(1, 0, 0), V3(0, 0, 1), (1., .32, .04, .9), (1., .75, .3, 1.))
        solid('rime', 'shrine hearth', o + V3(0, 1.7, .1), (2.2, 3.4, 1.6))


# ---------------------------------------------------------------- the Veilwell
def relief(D, P, t, n):
    for sg in (1, -1): sweep(D, [P + t * x + UP * (3.5 + sg * 1.05 * (1 - (x / 1.7) ** 2)) for x in np.linspace(-1.7, 1.7, 9)], n, .17, .1, 'stone', .04)
    sweep(D, [P + t * math.cos(a) * .5 + UP * (3.5 + math.sin(a) * .5) for a in np.arange(10) * math.pi / 5], n, .15, .12, 'stone', .04, closed=True)
    box(D, P + UP * 3.5 + n * .03, (.16, .7, .1), 'dark', t, n)
    for x in (-1.2, -.4, .4, 1.2):
        sweep(D, [P + t * x + UP * .7, P + t * x + UP * 1.9, P + t * (x + .22 * np.sign(x)) + UP * 2.3], n, .2, .08, 'stone', .04)
    for x in np.linspace(-1.8, 1.8, 7): box(D, P + t * x + UP * 5.3 + n * .05, (.3, .3, .14), 'stone', t, n)
    sweep(D, [P - t * 2.1 + UP * 4.95, P + t * 2.1 + UP * 4.95], n, .14, .08, 'stone', .04)
def well(D):
    g = D.g; D.floor = 0.
    # the eye over the gate, seen from far: lids of dark stone, an iris of light, lashes of crystal, a needle above it
    D.keep = True; E = V3(0, 19.5, 2.7); t = V3(1, 0, 0); n = V3(0, 0, -1); U = np.linspace(-1, 1, 15)
    out = [E + t * 4.6 * u + UP * 2.2 * (1 - u * u) ** .8 for u in U] + [E + t * 4.6 * u - UP * 2.2 * (1 - u * u) ** .8 for u in U[::-1][1:-1]]
    inn = [E + (p - E) * .74 for p in out]; m = len(out)
    D.both(out + inn, [(i, (i + 1) % m, m + (i + 1) % m, m + i) for i in range(m)], 'dark', n)
    fan(D, [p - n * .0 for p in inn], (.34, .1, .6, .5), n, mid=E, midcol=(.5, .2, .9, .6))
    iris = [E + n * .06 + t * math.cos(a) * 1.55 + UP * math.sin(a) * 1.55 for a in np.arange(16) * math.pi / 8]; fan(D, iris, VIO, n, mid=E + n * .06, midcol=(.9, .6, 1., 1.))
    D.both([E + UP * 1.4, E + t * .36, E - UP * 1.4, E - t * .36], [(0, 1, 2, 3)], 'dark', n)
    for i in range(0, m, 2):
        d = nz(out[i] - E); h = 1.2 + 1.7 * g.random(); cone(D, E + (out[i] - E) * .9, d + n * (g.random() - .5) * .2, .26, .12, h * .6, 5, 'crystal', tip=h * .4, rot=i)
    kite(D, E + UP * 10.5, 13., 1.2, t, n, VIO, (.9, .7, 1., 1.))
    # the well mouth beside the way in: a curb, steps that turn down into the dark, four leaning stones of the four families
    M = V3(11., 0, -12.)
    for k in range(12): a = math.radians(30 * k); d = V3(math.cos(a), 0, math.sin(a)); box(D, M + d * 1.95 + UP * (.3 + .06 * (k % 3)), (1.06, .7 + .12 * (k % 3), .5), 'stone', V3(-d[2], 0, d[0]), d)
    for k, f in enumerate(('ember', 'storm', 'glass', 'void')):
        a = math.radians(45 + 90 * k); d = V3(math.cos(a), 0, math.sin(a)); foot = M + d * 3.8; tt = V3(-d[2], 0, d[0])
        slab(D, foot, -d * .2 + tt * .06 * (k - 1.5), tt, 1.35, 4.6 + .5 * (k % 2), .85, 'stone')
        def grow(foot=foot, d=d, tt=tt, k=k):
            for j in range(5): q = g.random(4); cone(D, foot - d * (.5 + .3 * q[0]) + tt * (q[1] - .5) * 1.3, UP - d * .5 * q[2] + tt * (q[3] - .5), .13 + .06 * q[0], .08, .4 + .7 * q[1], 5, 'crystal', tip=.35, rot=j)
            cone(D, foot - d * .52 + UP * 1.4 - d * .2 * 1.4 * .2, UP - d * .2, .16, .09, 2.2, 4, 'crystal', tip=.5, rot=k)
        D.fam(f if f != 'void' else 'crystal', grow)
        solid('well', 'family stone ' + f, foot + UP * 2.4 - d * .4, (1.5, 4.8, 1.5))
    D.keep = False
    D.tris([M + UP * .05 + V3(math.cos(a) * 1.72, 0, math.sin(a) * 1.72) for a in np.arange(12) * math.pi / 6] + [M + UP * .05], [(12, (i + 1) % 12, i) for i in range(12)], 'dark', face=UP)
    for k in range(9):
        a0, a1 = math.radians(38 * k), math.radians(38 * k + 34); y = .56 - .058 * k; V = []
        for yy in (.06, y):
            for a, r in ((a0, .55), (a0, 1.68), (a1, 1.68), (a1, .55)): V.append(M + V3(math.cos(a) * r, yy, math.sin(a) * r))
        D.tris(V, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], 'stone', centre=np.mean(V, 0))
    fan(D, [M + UP * .08 + V3(math.cos(a) * .5, 0, math.sin(a) * .5) for a in np.arange(6) * math.pi / 3], VIO, UP, mid=M + UP * .08, midcol=(.95, .7, 1., 1.))
    kite(D, M + UP * 1.5, 2.6, .34, V3(1, 0, 0), V3(0, 0, 1), (.6, .2, 1., .5), (.8, .5, 1., .7))
    solid('well', 'well mouth', M + UP * .45, (4.4, .9, 4.4))
    # the two halls: walls in low relief, roots of crystal through the vault, water along the walls
    for c, R, wall, top, r0 in ((WE.BC, WE.BR, WE.BW, WE.BT, 4.2), (WE.GC, WE.GR, WE.GW, WE.GT, 3.)):
        for k in range(12):
            a = 30 * k + 15
            if near(a, 90, 20) or near(a, 270, 20): continue
            P, t, n = wallpt(c, R * math.cos(math.radians(8.5)) - .06, a); relief(D, P, t, n)
        for k in range(16):
            a = g.random() * 6.283; r = r0 + (R - 2. - r0) * g.random() ** .7; yc = wall + (top - wall) * (1 - (r / R) ** 2) + .4; L = min(1.6 + 3. * g.random(), yc - 4.7)
            if L < 1.: continue
            b = V3(c[0] + math.cos(a) * r, yc, c[1] + math.sin(a) * r)
            for j in range(3):
                q = g.random(4); l = L * (1. if j == 0 else .35 + .4 * q[0]); cone(D, b + V3(q[1] - .5, 0, q[2] - .5) * .5 * (j > 0), -UP + V3(q[1] - .5, 0, q[2] - .5) * (.25 + .5 * (j > 0)), .2 if j == 0 else .11, .05, l * .75, 5, 'crystal', tip=l * .25, rot=q[3] * 6)
        rings(D, c, .035, (R - 4.6, R - 4.2, R - .7, R - .08), ((.2, .12, .45, 0.), WATER, (.1, .06, .3, .5), (.55, .3, .95, .6)), 36)
        rings(D, c, .04, (R - 3.1, R - 3.04, R - 2.98), ((.5, .35, .9, 0.), (.6, .45, 1., .45), (.5, .35, .9, 0.)), 36)


PLACES = {'rime': (rime, 51), 'well': (well, 52)}

# ---------------------------------------------------------------- the table the game reads, and the check of the faces
def data(path):
    L = ['// Written by tools/look/blender/place_two.py. Do not edit by hand: change the script and run it again.', 'namespace NeonSyndicate', '{',
         '    /// <summary>The solid boxes of the second dressing (centre x y z, size x y z, turn) and the way he walks (x z), in the frame of each place.</summary>', '    public static class PlaceMoreData', '    {']
    for pl in ('rime', 'well'):
        N = pl.capitalize(); L.append('        public static readonly float[] %sSolids =' % N); L.append('        {')
        for s in SOLID[pl]: L.append('            ' + ' '.join('%sf,' % (('%.3f' % v).rstrip('0').rstrip('.')) for v in s[1:]) + '   // ' + s[0])
        L.append('        };'); L.append('        public static readonly float[] %sPath = { %s };' % (N, ', '.join('%sf, %sf' % (('%.2f' % a).rstrip('0').rstrip('.'), ('%.2f' % b).rstrip('0').rstrip('.')) for a, b in PATH[pl])))
    L += ['    }', '}', '']; open(path, 'w', newline='\n').write('\n'.join(L))
def clear(pl):
    worst = 99.
    for s in SOLID[pl]:
        for (a, b) in zip(PATH[pl][:-1], PATH[pl][1:]):
            for f in np.linspace(0, 1, 41): p = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f); worst = min(worst, math.hypot(max(abs(p[0] - s[1]) - s[4] / 2, 0), max(abs(p[1] - s[3]) - s[6] / 2, 0)))
    return worst

# ---------------------------------------------------------------- pictures: old beside new
OLD = {'rime': dict(PD.OLD['rime'], fire=((.6, .15, .02), (1., .32, .04), 2.2), vein=((.1, .3, .7), (.25, .6, 1.), 3.), void=(.05, .03, .08), voidglow=((.3, .1, .5), (.6, .2, 1.), 1.5), dark=(.05, .06, .08), light=None),
       'well': {'chalk': (.47, .44, .39), 'bone': (.66, .64, .58), 'dark': (.03, .028, .035), 'glow': ((.3, .05, .25), (.56, .22, 1.), 1.6), 'glass': ((.3, .5, .8), (.55, .8, 1.), .9), 'ember': ((.4, .05, .02), (1., .27, .05), 1.4), 'storm': ((.05, .42, .4), (.2, .93, .86), 1.2), 'void': ((.16, .05, .38), (.56, .22, 1.), 1.4)}}
NEW = {'rime': {'stone': (.34, .38, .45), 'dark': (.035, .04, .05), 'pale': (.6, .66, .74), 'snow': (.78, .83, .9), 'crystal': ((.12, .3, .6), (.2, .5, 1.), .35)},
       'well': {'stone': (.5, .48, .44), 'dark': (.03, .028, .035), 'crystal': ((.16, .05, .38), (.56, .22, 1.), 1.4), 'glass': ((.3, .5, .8), (.55, .8, 1.), .9), 'ember': ((.4, .05, .02), (1., .27, .05), 1.4), 'storm': ((.05, .42, .4), (.2, .93, .86), 1.2)}}
# place, title, eye, target, field of view, light of the world, lamp, the man, what the game adds itself (stage, prize)
VIEWS = (('rime', 'Rime gate from 60 m', (27., 6., -32.), (-2., 13., 50.), 60, 1., None, (6., 0, 3.)),
         ('rime', 'Rime first hall', (-1.5, 1.8, 64.), (5., 3.2, 79.), 86, .12, ((0, 9., 76.), 4000, (.75, .88, 1.)), (4., 0, 72.)),
         ('rime', 'Rime keeper hall', (0., 1.8, RI.GC[1] - 12.5), (0., 3., RI.GC[1] + 12.), 70, .1, ((0, 10., RI.GC[1]), 4000, (.75, .88, 1.)), (0., .1, RI.GC[1] + RI.GD)),
         ('rime', 'Rime shrine', (-1.2, 1.8, 151.), (1.6, 1.7, 156.), 84, .1, ((0, 5.5, 153.), 300, (.8, .9, 1.)), None),
         ('well', 'Well gate from 60 m', (3., 2., -52.), (1.5, 10., 3.), 50, 1., None, (1.5, 0, -18.)),
         ('well', 'Well keeper hall and shrine', (0., 1.8, WE.GC[1] - 13.5), (0., 3.2, WE.GC[1] + 12.), 72, .12, ((0, 10., WE.GC[1]), 5000, (.9, .85, 1.)), (0., .1, 101.)))
def pictures(kit, made, folder):
    sc = bpy.context.scene; from mathutils import Vector
    game = os.popen('tasklist').read().lower().count('nba2k') > 0
    if game: sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 12; sc.cycles.use_denoising = True
    else:
        try: sc.render.engine = 'BLENDER_EEVEE'
        except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
        sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; W, H = 800, 450; sc.render.resolution_x = W; sc.render.resolution_y = H; sc.render.image_settings.file_format = 'PNG'; shots = []; cur = None
    for i, (pl, title, eye, tgt, fov, amb, lmp, man) in enumerate(VIEWS):
        if pl != cur:
            cur = pl
            for o in list(sc.objects): bpy.data.objects.remove(o)
            cache = {}; olds = []; news = []
            def mats(table, pre, weak=1.):
                def get(n):
                    if n == 'light': return cache.setdefault('light', PD.light_mat())
                    v = table.get(n) or (.3, .3, .33); key = pre + n
                    if key not in cache: cache[key] = PB.material(key, v[0], v[1], v[2] * (weak if n == 'vein' else 1.), rough=.3, shade=False, cull=True) if isinstance(v[0], tuple) else PB.material(key, v, rough=.8, bump=.4, cull=True)
                    return cache[key]
                return get
            for p in sorted(glob.glob(os.path.join(kit, 'place_%s_*.bytes' % pl))):
                part = os.path.basename(p)[len('place_%s_' % pl):-6]
                if part in ('more',) or 'far' in part or 'veil' in part or 'tower' in part or 'key' in part: continue
                try: V, T, C, sl, names = PD.read(p)
                except Exception as e: print('   skip', part, e, flush=True); continue
                tab = dict(OLD[pl], **({k: v for k, v in PD.NEW['rime'].items()} if part == 'halls' else {}))
                ob = show2(part, V, T, C, sl, names, mats(tab, 'old ' + ('h' if part == 'halls' else ''))); print('   part', part, names, len(T), flush=True)
                if 'vein' in names:
                    ob2 = show2(part + ' calm', V, T, C, sl, names, mats(tab, 'calm ', .33)); olds.append(ob); news.append(ob2)
            V, T, N, C, S, names, _ = made[pl]; news.append(show2('more', V, T, C.reshape(-1, 4), S, names, mats(NEW[pl], 'new ')))
            X = Dress2(9); fam = FAM['glass'] if pl == 'rime' else FAM['void']
            if pl == 'rime': stage(X, RI.GC, (0., RI.GC[1] + RI.GD), RI.GR, fam, .0); at = V3(0, 1.15, 154.2)
            else: stage(X, WE.GC, (0., 101.), WE.GR, fam, .0); at = V3(0, 1.15, WE.SIDE)
            beam(X, at + UP * .1, fam); gem(X, at + UP * 1.4, 1.0)
            V, T, N, C, S, names, _ = X.res(False); news.append(show2('game adds', V, T, C.reshape(-1, 4), S, names, mats(NEW[pl], 'new ')))
            X = Dress2(9); gem(X, at + UP * 1.1, .33); V, T, N, C, S, names, _ = X.res(False); olds.append(show2('old prize', V, T, C.reshape(-1, 4), S, names, mats(NEW[pl], 'new ')))
            gd = bpy.data.meshes.new('ground'); gd.from_pydata([(-900, -900, -.9), (900, -900, -.9), (900, 900, -.9), (-900, 900, -.9)], [], [(0, 1, 2, 3)]); gd.materials.append(PB.material('ground', (.33, .2, .12) if pl == 'rime' else (.4, .3, .2), rough=.9, bump=.3, cull=True)); sc.collection.objects.link(bpy.data.objects.new('ground', gd))
            cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.clip_start = .1; cam.data.clip_end = 900
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.rotation_euler = (math.radians(52), 0, math.radians(200)); ld = bpy.data.lights.new('l', 'POINT'); lo = bpy.data.objects.new('l', ld); sc.collection.objects.link(lo); ld.shadow_soft_size = .6
            wd = bpy.data.worlds.new('w'); wd.use_nodes = True; sc.world = wd; mob = None
        if mob is not None: bpy.data.objects.remove(mob); mob = None
        if man is not None:
            before = set(sc.objects); PB.person(man); got = [o for o in sc.objects if o not in before]; mob = got[0] if len(got) == 1 else None
        bg = wd.node_tree.nodes['Background']; bg.inputs[0].default_value = (.55, .62, .74, 1); bg.inputs[1].default_value = amb; sun.data.energy = 3.2 if amb > .9 else 0.
        ld.energy = lmp[1] if lmp else 0.; ld.color = lmp[2] if lmp else (1, 1, 1); lo.location = Bf(lmp[0]) if lmp else (0, 0, 500)
        cam.data.angle_y = math.radians(fov * 9 / 16 * 1.08); cam.location = Bf(eye); cam.rotation_euler = (Vector(Bf(tgt)) - Vector(Bf(eye))).to_track_quat('-Z', 'Y').to_euler()
        for k, state in enumerate(('old', 'new')):
            for o in olds: o.hide_render = state == 'new'
            for o in news: o.hide_render = state == 'old'
            path = os.path.join(folder, '_p2_%d_%d.png' % (i, k)); sc.render.filepath = path; bpy.ops.render.render(write_still=True); shots.append((i, k, path)); print('VIEW', title, state, flush=True)
    sheet = np.zeros((3 * H, 4 * W, 4), np.float32); sheet[..., 3] = 1
    for i, k, path in shots:
        im = bpy.data.images.load(path); px = np.array(im.pixels[:], np.float32).reshape(H, W, 4); r = 2 - i // 2; cc = 2 * (i % 2) + k; sheet[r * H:(r + 1) * H, cc * W:(cc + 1) * W] = px; bpy.data.images.remove(im); os.remove(path)
    out = bpy.data.images.new('sheet', 4 * W, 3 * H); out.pixels.foreach_set(sheet.ravel()); sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 86; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    p = os.path.join(folder, 'sheet1.jpg'); out.save_render(p); print('SHEET', p, flush=True)
def show2(name, V, T, C, sl, names, mats):
    return PD.show(name, np.asarray(V, float), np.asarray(T), np.asarray(C, float), np.asarray(sl), names, mats)


if __name__ == '__main__':
    a = [x for x in sys.argv[sys.argv.index('--') + 1:] if not x.startswith('+')]; kit_in, kit_out, pv, cs = a[0], a[1], a[2], a[3]; made = {}
    for name, (fn, seed) in PLACES.items():
        D = Dress2(seed); fn(D); near_, far_ = D.res(False), D.res(True); made[name] = near_
        path = os.path.join(kit_out, 'place_%s_more.bytes' % name); kitlib.write(path, [near_, far_])
        V, T, N = near_[0], near_[1], near_[2]; P = V[T]; fn_ = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); flat = np.abs(fn_[:, 2]) > .98 * np.linalg.norm(fn_, axis=1); S = near_[4]; li = near_[5].index('light') if 'light' in near_[5] else -1
        down = int((flat & (fn_[:, 2] < 0) & (S != li) & (P[:, :, 2].mean(1) < .2)).sum())
        print('KIT', name, 'tris', len(T), 'far', len(far_[1]), 'kb', os.path.getsize(path) // 1024, 'slots', near_[5], [int((S == k).sum()) for k in range(len(near_[5]))], 'flat faces near the floor that look down', down, 'solids', len(SOLID[name]), 'least room to the way', round(clear(name), 2), flush=True)
    if cs != '-': data(cs)
    if pv != '-': os.makedirs(pv, exist_ok=True); pictures(kit_in, made, pv)
    print('DONE', flush=True)
