"""Turns a 2x3 sheet of in-game views (800x450 each) into six surveillance pictures. Run: python Tools/generate_feeds.py <sheet.png> <out folder>"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
sheet, out = Image.open(sys.argv[1]).convert('RGB'), sys.argv[2]
r = np.random.default_rng(4)
font = ImageFont.truetype('consola.ttf', 22)
for i in range(6):
    x, y = (i % 2) * 800, (i // 2) * 450
    im = sheet.crop((x + 100, y, x + 700, y + 450)).resize((512, 384))
    g = np.asarray(im.convert('L'), float) / 255
    g = np.clip(g ** 0.75 * 1.35, 0, 1) + r.normal(0, 0.035, g.shape)
    for row in r.integers(0, 380, 3): g[row:row + 3] += 0.12                    # tape noise
    g[1::3] *= 0.72                                                               # scan lines
    yy, xx = np.mgrid[-1:1:384j, -1:1:512j]
    g *= np.clip(1.2 - 0.5 * (xx * xx + yy * yy), 0, 1)
    rgb = np.clip(g[..., None] * np.array([150, 205, 235.]), 0, 255).astype(np.uint8)
    pic = Image.fromarray(rgb); d = ImageDraw.Draw(pic)
    d.text((18, 14), f'KAT {7 - i}   K{i + 1}', font=font, fill=(225, 240, 250))
    d.text((18, 346), f'INIS 41  03:1{i}:27', font=font, fill=(225, 240, 250)); d.ellipse((470, 18, 486, 34), fill=(230, 60, 50))
    pic.save(f'{out}/T_Feed{i}.png')
