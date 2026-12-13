"""Local, opt-in OCR of a verified private PDF. No network or shell execution."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import tempfile


def read_layout(image, layout, languages='ara+eng'):
    output = subprocess.run(
        ['tesseract', 'stdin', 'stdout', '-l', languages, '--psm', layout],
        input=image, capture_output=True, timeout=45, check=True,
        env={**os.environ, 'OMP_THREAD_LIMIT': '1'})
    return output.stdout.decode('utf-8').strip()


def recognize(image):
    # Sparse layouts can lose an entire line when treated as a single block.
    # Keep the block pass as a fallback when either script is missing.
    sparse = read_layout(image, '11')
    if any('ا' <= c <= 'ي' for c in sparse) and any('A' <= c <= 'Z' for c in sparse.upper()):
        return sparse
    block = read_layout(image, '6')
    combined = sparse + '\n' + block
    if not any('ا' <= c <= 'ي' for c in combined):
        combined += '\n' + read_layout(image, '3', 'ara')
    return '\n'.join(dict.fromkeys(combined.splitlines())).strip()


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
        # Page 11 is a sentinel. Never silently index a partial document.
        subprocess.run(['pdftoppm', '-png', '-scale-to', '2200', '-l', '11', str(pdf),
                        str(Path(directory) / 'page')], check=True, timeout=90, capture_output=True)
        pages = sorted(Path(directory).glob('page-*.png'))
        if not 1 <= len(pages) <= 10:
            raise ValueError('Expected one to ten pages')
        text = '\n'.join(recognize(page.read_bytes()) for page in pages)
        if not text.strip() or len(text.encode('utf-16-le')) > 64000:
            raise ValueError('Missing or excessive OCR output')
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
