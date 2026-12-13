"""Local, opt-in OCR of a verified private PDF. No network or shell execution."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile


def read_layout(image, layout, languages='ara+eng'):
    output = subprocess.run(
        ['tesseract', 'stdin', 'stdout', '-l', languages, '--psm', layout],
        input=image, capture_output=True, timeout=45, check=True,
        env={**os.environ, 'OMP_THREAD_LIMIT': '1'})
    return output.stdout.decode('utf-8').strip()


def compact_lines(image):
    from io import BytesIO
    from PIL import Image
    page = Image.open(BytesIO(image)).convert('L')
    # Locate text bands by horizontal ink density, ignoring isolated side borders and rules.
    small = page.resize((128, page.height), Image.Resampling.BOX)
    spans = []
    for y, value in enumerate(small.resize((1, page.height), Image.Resampling.BOX).tobytes()):
        if 105 < value < 243:
            if not spans or y > spans[-1][1] + max(7, page.height // 90):
                spans.append([y, y])
            spans[-1][1] = y
    lines = []
    for top, bottom in spans:
        if bottom - top < 9:
            continue
        band = page.crop((0, max(0, top - 7), page.width, min(page.height, bottom + 8)))
        box = band.point(lambda p: 255 if p < 60 else 0).getbbox()
        if box and box[2] - box[0] > 20:
            lines.append(band.crop((max(0, box[0] - 8), 0, min(page.width, box[2] + 8), band.height)))
    if not lines:
        return image
    merged = Image.new('L', (max(row.width for row in lines) + 40, sum(row.height + 12 for row in lines) + 20), 255)
    y = 10
    for row in lines:
        merged.paste(row, (20, y))
        y += row.height + 12
    data = BytesIO()
    merged.save(data, format='PNG')
    return data.getvalue()


def recognize(image):
    # Detecting both scripts on a page does not mean every line was recognized.
    # Preserve the mixed-script layouts and supplement them with Arabic-only candidates.
    lines = []
    for layout in ('11', '6'):
        lines.extend(read_layout(image, layout).splitlines())
    for line in read_layout(image, '3', 'ara').splitlines():
        if any('ا' <= c <= 'ي' for c in line):
            lines.append(line)
    for line in read_layout(compact_lines(image), '6', 'ara').splitlines():
        if any('ا' <= c <= 'ي' for c in line):
            lines.append(line)
    return '\n'.join(dict.fromkeys(lines)).strip()


def extract(source, expected):
    if not 16 <= source.stat().st_size <= 20 * 1024 * 1024:
        raise ValueError('Invalid file length')
    data = source.read_bytes()
    digest = hashlib.sha256(data).hexdigest().upper()
    if digest != expected.upper():
        raise ValueError('Version digest mismatch')
    with tempfile.TemporaryDirectory() as directory:
        pdf = Path(directory) / 'input.pdf'
        pdf.write_bytes(data)
        # The version can be indexed only once. Check even the final page against
        # the PDF inventory instead of assuming a successful render is complete.
        info = subprocess.run(['pdfinfo', str(pdf)], check=True, timeout=30, capture_output=True)
        counts = re.findall(rb'^Pages:[ \t]+([0-9]+)[ \t]*\r?$', info.stdout, re.MULTILINE)
        if len(counts) != 1 or not 1 <= (count := int(counts[0])) <= 10:
            raise ValueError('Expected one to ten pages')
        subprocess.run(['pdftoppm', '-png', '-scale-to', '2200', '-l', '11', str(pdf),
                        str(Path(directory) / 'page')], check=True, timeout=90, capture_output=True)
        pages = sorted(Path(directory).glob('page-*.png'), key=lambda p: int(p.stem[5:]))
        if [int(page.stem[5:]) for page in pages] != list(range(1, count + 1)):
            raise ValueError('Incomplete PDF rendering')
        results = []
        for number, page in enumerate(pages, 1):
            output = recognize(page.read_bytes())
            if not output.strip():
                raise ValueError(f'No OCR text on page {number}. Review the original locally.')
            results.append(output)
        text = '\n'.join(results)
        if len(text.encode('utf-16-le')) > 64000:
            raise ValueError('Excessive OCR output')
        return {'digest': digest, 'text': text}


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('pdf', type=Path)
    parser.add_argument('digest')
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    result = extract(args.pdf, args.digest)
    with open(args.output, 'x', encoding='utf-8',
              opener=lambda path, flags: os.open(path, flags, 0o600)) as file:
        json.dump(result, file, ensure_ascii=False)
