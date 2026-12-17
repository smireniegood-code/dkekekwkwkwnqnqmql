"""Build per-group review sheets from rendered animation frames. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import sys

root = Path(sys.argv[1] if len(sys.argv) > 1 else 'Reviews/animations')
frames = root / 'frames'
files = sorted(frames.glob('*-0.png'))
by_group = {}
for path in files:
    name = path.stem.rsplit('-', 1)[0]
    group = next((k for k in ('Idle', 'Welcome', 'Victory', 'Defeat', 'Drink', 'Reaction') if name.startswith(k)), 'Table')
    if group == 'Reaction':
        group += '-A' if name < 'ReactionLaugh' else '-B'
    by_group.setdefault(group, []).append(name)
font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 16)
out = Image.new('RGB', (960, len(files) * 248), (37, 44, 61))
for group, names in sorted(by_group.items()):
    sheet = Image.new('RGB', (960, len(names) * 248), (37, 44, 61))
    draw = ImageDraw.Draw(sheet)
    for row, name in enumerate(names):
        draw.text((8, row * 248 + 2), name, font=font, fill='white')
        for col in range(4):
            p = frames / f'{name}-{col}.png'
            if p.exists():
                with Image.open(p) as im:
                    sheet.paste(im.convert('RGB'), (col * 240, row * 248 + 24))
    sheet.save(root / f'{group}.jpg', quality=92)
print('Contact sheets:', ', '.join(sorted(by_group)))
