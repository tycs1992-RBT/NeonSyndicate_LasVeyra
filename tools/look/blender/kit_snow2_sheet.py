"""Joins the tiles of kit_snow2_show.py into sheet1.jpg. Run with the PIL python: kit_snow2_sheet.py <out folder>"""
import sys, os
from PIL import Image
out = sys.argv[1]; rows = (('wave', 'hand', 'fins', 'tree', 'belfry'), ('lanterns', 'cairn', 'sledge', 'pool', 'drifts'), ('g0', 'g1', 'g2'), ('far0', 'far1'))
ims = [[Image.open(os.path.join(out, '_t_%s.png' % t)).convert('RGB') for t in r if os.path.exists(os.path.join(out, '_t_%s.png' % t))] for r in rows]
W = 3200; H = sum(max(i.size[1] for i in r) for r in ims if r); sheet = Image.new('RGB', (W, H)); y = 0
for r in ims:
    x = 0
    for i in r: sheet.paste(i, (x, y)); x += i.size[0]
    if r: y += max(i.size[1] for i in r)
sheet.save(os.path.join(out, 'sheet1.jpg'), quality=88); print('SHEET', sheet.size, sum(len(r) for r in ims), 'tiles')
