"""Joins the panels of swarm2_show.py into one contact sheet with their names. Run: python swarm2_sheet.py <panels> <out.jpg>"""
import sys, glob, os
from PIL import Image, ImageDraw
fs = sorted(glob.glob(os.path.join(sys.argv[1], '*.jpg'))); cols = 4; rows = (len(fs) + cols - 1) // cols; S = Image.new('RGB', (cols * 800, rows * 450), (16, 16, 16)); d = ImageDraw.Draw(S)
for i, f in enumerate(fs):
    x, y = (i % cols) * 800, (i // cols) * 450; S.paste(Image.open(f).convert('RGB').resize((800, 450)), (x, y)); d.rectangle((x, y, x + 330, y + 16), fill=(0, 0, 0)); d.text((x + 4, y + 2), os.path.basename(f)[:-4], fill=(255, 230, 90))
S.save(sys.argv[2], quality=86); print(sys.argv[2], S.size, len(fs), 'panels')
