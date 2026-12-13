"""Synthetic bilingual retrieval smoke test. Requires Pillow with RAQM and Tesseract."""
from io import BytesIO
import runpy
from pathlib import Path
import sys
import unicodedata
from PIL import Image, ImageDraw, ImageFont

recognize = runpy.run_path(str(Path(__file__).with_name('ocr-letter.py')))['recognize']
phrases = ['سجل المراسلات', 'طلب مراجعة', 'الوثائق الرسمية', 'إدارة العمليات', 'تاريخ الاستلام']
english = ['Incoming letter', 'Document review', 'Official record', 'Operations office', 'Receipt date']
failed = []
for i in range(100):
    image = Image.new('L', (1240, 420), 'white')
    draw = ImageDraw.Draw(image)
    size = 42 + i % 9 * 3
    arabic = phrases[i % 5]
    latin = english[i // 5 % 5]
    draw.text((1180, 30), arabic, font=ImageFont.truetype(sys.argv[1], size), anchor='ra', fill=0)
    draw.text((60, 200), f'{latin} {1000 + i}', font=ImageFont.truetype(sys.argv[2], size), fill=0)
    data = BytesIO()
    image.rotate((i % 5 - 2) * 0.35, fillcolor=255).save(data, format='PNG')
    text = ''.join(c for c in recognize(data.getvalue()) if unicodedata.category(c) not in ('Cf', 'Mn'))
    if arabic not in text or latin.lower() not in text.lower():
        failed.append(i)
print(f'Both known phrases found in {100-len(failed)}/100 synthetic images. Failure indices: {failed}')
sys.exit(int(len(failed) > 10))
