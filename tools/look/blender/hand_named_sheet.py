"""Lays the pictures of hand_named_show.py out as two sheets of twelve with their names (needs PIL).
python hand_named_sheet.py <folder of near_*.png and far_*.png>"""
import sys, os
from PIL import Image, ImageDraw, ImageFont
NAMES = ('Dawnsplitter', 'Thunderhead', 'Null Anvil', 'Pale Aegis', 'Cinder Kin', "Skein's Tongue", 'Harrow', 'Long Winter', 'Kiln Heart', 'Rod of Nine', 'Undertow', 'Mirage Wings')
FAM = ('Ember', 'Storm', 'Void', 'Glass')
d = sys.argv[1]
try: font = ImageFont.truetype('arialbd.ttf', 22)
except Exception: font = ImageFont.load_default()
for kind in ('near', 'far', 'black'):
    sheet = Image.new('RGB', (1920, 1080), (20, 20, 24)); dr = ImageDraw.Draw(sheet)
    for i in range(12):
        p = os.path.join(d, '%s_%d.png' % (kind, i))
        if not os.path.exists(p): continue
        im = Image.open(p).convert('RGB')
        # near: the whole 1 m picture made smaller; far: the true pixels of the 1080p picture round his arms and hips
        im = im.resize((480, 360), Image.LANCZOS) if kind == 'near' else im.crop((720, 395, 1200, 755))
        x, y = (i % 4) * 480, (i // 4) * 360; sheet.paste(im, (x, y)); dr.rectangle((x, y, x + 479, y + 359), outline=(20, 20, 24))
        dr.text((x + 9, y + 7), '%d %s (%s)' % (i, NAMES[i], FAM[i % 4]), font=font, fill=(255, 255, 255), stroke_width=2, stroke_fill=(0, 0, 0))
    sheet.save(os.path.join(d, 'sheet_%s.png' % dict(near='1m', far='4m_behind', black='4m_behind_black')[kind]))
