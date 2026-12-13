"""Verify printed Playwright fixtures with an independent Code 39 reader. Requires Pillow and zxing-cpp."""
from pathlib import Path
import sys
from PIL import Image
import zxingcpp


def check(directory):
    for number in ("IN-2026-000017", "OUT-003-2032-000017"):
        files = list(directory.rglob(number + ".png"))
        if len(files) != 1:
            raise SystemExit(f"Expected exactly one printed fixture for {number}")
        with Image.open(files[0]) as label:
            codes = zxingcpp.read_barcodes(label, formats=zxingcpp.BarcodeFormat.Code39)
        if [item.text for item in codes] != [number]:
            raise SystemExit(f"Incorrect or unreadable printed label for {number}")
        print(f"Verified Code 39 label {number}")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
