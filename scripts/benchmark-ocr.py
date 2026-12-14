"""Synthetic bilingual retrieval smoke test. Requires Pillow with RAQM and Tesseract."""
from io import BytesIO
import runpy
from pathlib import Path
import sys
import unicodedata
from PIL import Image, ImageDraw, ImageFont, ImageFilter

recognize = runpy.run_path(str(Path(__file__).with_name('ocr-letter.py')))['recognize']
phrases = ['سجل المراسلات', 'طلب مراجعة', 'الوثائق الرسمية', 'إدارة العمليات', 'تاريخ الاستلام']
english = ['Incoming letter', 'Document review', 'Official record', 'Operations office', 'Receipt date']
# Additional fixed fixtures model a header, a reference panel, a stamp and mixed numeral systems.
# Keep the original baseline available so changes in recognition can be compared on the same set.
forms = '--forms' in sys.argv[3:]
failed = []
for i in range(100):
    image = Image.new('L', (1240, 420), 'white')
    draw = ImageDraw.Draw(image)
    size = 42 + i % 9 * 3
    arabic = phrases[i % 5]
    latin = english[i // 5 % 5]
    draw.text((1180, 30), arabic, font=ImageFont.truetype(sys.argv[1], size), anchor='ra', fill=0)
    draw.text((60, 200), f'{latin} {1000 + i}', font=ImageFont.truetype(sys.argv[2], size), fill=0)
    if forms:
        form = Image.new('L', (1340, 940), 248)
        form.paste(image, (50, 100))
        ink = ImageDraw.Draw(form)
        ink.rectangle((36, 32, 1300, 892), outline=85, width=3)
        ink.line((55, 520, 1280, 520), fill=70, width=4)
        ink.text((96, 48), f'REF {i:05d}    2026-12-{1 + i % 28:02d}', fill=50,
                 font=ImageFont.truetype(sys.argv[2], 32))
        ink.text((1230, 590), 'رقم الخطاب ١٢    التاريخ ٢٠٢٦', anchor='ra', fill=32,
                 font=ImageFont.truetype(sys.argv[1], 40))
        ink.text((105, 725), f'Department {i % 10}   |   Review copy', fill=45,
                 font=ImageFont.truetype(sys.argv[2], 34))
        ink.ellipse((975, 697, 1220, 852), outline=126, width=5)
        ink.text((1010, 748), 'RECEIVED', fill=112, font=ImageFont.truetype(sys.argv[2], 30))
        image = form.filter(ImageFilter.GaussianBlur((i % 4) * 0.45))
        if i % 2:
            image = image.resize((1005, 705), Image.Resampling.LANCZOS)
    data = BytesIO()
    image.rotate((i % 5 - 2) * 0.35, fillcolor=255).save(data, format='JPEG' if forms else 'PNG', quality=55 + i % 40)
    text = ''.join(c for c in recognize(data.getvalue()) if unicodedata.category(c) not in ('Cf', 'Mn'))
    if arabic not in text or latin.lower() not in text.lower():
        failed.append(i)
print(f'Both known phrases found in {100-len(failed)}/100 synthetic images. Failure indices: {failed}')
sys.exit(int(len(failed) > 10))
