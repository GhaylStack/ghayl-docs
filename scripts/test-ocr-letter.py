"""Run sequentially with python scripts/test-ocr-letter.py. Needs Poppler and Pillow."""
import hashlib
import importlib.util
from io import BytesIO
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

from PIL import Image

spec = importlib.util.spec_from_file_location("ocr_letter", Path(__file__).with_name("ocr-letter.py"))
ocr = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ocr)


class PrivateLetterTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.pdf = Path(folder.name) / "synthetic.pdf"

    def document(self, count):
        pages = [Image.new("L", (160, 40), 20 * i) for i in range(1, count + 1)]
        pages[0].save(self.pdf, save_all=True, append_images=pages[1:])
        return hashlib.sha256(self.pdf.read_bytes()).hexdigest()

    def test_ten_raster_pages_keep_their_order_and_digest(self):
        digest = self.document(10)

        def page_number(data):
            with Image.open(BytesIO(data)) as page:
                return str(round(page.convert("L").getpixel((100, 100)) / 20))

        with patch.object(ocr, "recognize", side_effect=page_number):
            self.assertEqual(ocr.extract(self.pdf, digest), {
                "digest": digest.upper(), "text": "\n".join(map(str, range(1, 11))),
            })

    def test_wrong_digest_never_runs_poppler(self):
        self.document(1)
        with patch.object(ocr.subprocess, "run") as run, self.assertRaisesRegex(ValueError, "digest mismatch"):
            ocr.extract(self.pdf, "0" * 64)
        run.assert_not_called()

    def test_excess_pages_never_run_recognition(self):
        digest = self.document(11)
        with patch.object(ocr, "recognize") as engine, self.assertRaisesRegex(ValueError, "one to ten"):
            ocr.extract(self.pdf, digest)
        engine.assert_not_called()

    def test_lost_middle_or_last_render_is_rejected(self):
        digest = self.document(3)
        run = subprocess.run
        for missing in (2, 3):
            def partial(command, **kwargs):
                result = run(command, **kwargs)
                if command[0] == "pdftoppm":
                    Path(command[-1] + f"-{missing}.png").unlink()
                return result

            with self.subTest(missing=missing), patch.object(ocr.subprocess, "run", side_effect=partial), \
                    patch.object(ocr, "recognize") as engine, self.assertRaisesRegex(ValueError, "Incomplete"):
                ocr.extract(self.pdf, digest)
            engine.assert_not_called()

    def test_empty_second_page_cannot_return_first_page_alone(self):
        digest = self.document(2)
        with patch.object(ocr, "recognize", side_effect=["First", "  \n"]), \
                self.assertRaisesRegex(ValueError, "page 2"):
            ocr.extract(self.pdf, digest)

    def test_utf16_limit_counts_supplementary_characters(self):
        digest = self.document(1)
        with patch.object(ocr, "recognize", return_value="\U0001F4C4" * 16001), \
                self.assertRaisesRegex(ValueError, "Excessive"):
            ocr.extract(self.pdf, digest)


if __name__ == "__main__":
    unittest.main()
