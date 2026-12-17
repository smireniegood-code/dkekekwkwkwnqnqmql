"""Compose before/after character review sheet. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[2] / 'Reviews'
views = ['05_Face', '04_Back', '08_Expressions', '07_Outfit', '06_Hair', '09_Hands']
font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 18)
w, h, label, pad = 480, 270, 28, 8
cols = 4
rows = (len(views) + 1) // 2
sheet = Image.new('RGB', (cols * w + (cols + 1) * pad, rows * (h + label) + (rows + 1) * pad), (24, 30, 44))
draw = ImageDraw.Draw(sheet)
for index, name in enumerate(views):
    pair_row, pair_col = divmod(index, 2)
    for side, folder in enumerate(('before', 'after')):
        x = pad + (pair_col * 2 + side) * (w + pad)
        y = pad + pair_row * (h + label + pad)
        with Image.open(root / folder / f'{name}.png') as im:
            sheet.paste(im.convert('RGB').resize((w, h)), (x, y))
        draw.text((x + 6, y + h + 3), f'{folder.upper()} · {name}', font=font, fill='white')
sheet.save(root / 'compare_before_after.jpg', quality=90)
print('Wrote', root / 'compare_before_after.jpg')
