import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import zxingcpp
from PIL import Image

from recognition_worker.barcode_recognizer import BarcodeRecognizer
from recognition_worker.models import InvalidJobError


def make_barcode(text="EQ-0001", format=zxingcpp.BarcodeFormat.QRCode):
    barcode = zxingcpp.create_barcode(text, format)
    buffer = memoryview(zxingcpp.write_barcode_to_image(barcode, scale=5))
    return Image.frombytes("L", (buffer.shape[1], buffer.shape[0]), buffer.tobytes())


class BarcodeRecognizerTests(unittest.TestCase):
    def test_recognizes_qr_in_png_jpeg_and_rotated_photos(self):
        with tempfile.TemporaryDirectory() as directory:
            for name, image in (("qr.png", make_barcode()), ("qr.jpg", make_barcode()),
                                ("rotated.png", make_barcode().rotate(90, expand=True))):
                path = Path(directory) / name
                image.save(path)
                self.assertEqual([{"text": "EQ-0001", "format": "QRCode"}], BarcodeRecognizer().recognize(path))

    def test_reads_a_linear_barcode(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "code128.png"
            make_barcode(format=zxingcpp.BarcodeFormat.Code128).save(path)
            self.assertEqual([{"text": "EQ-0001", "format": "Code128"}], BarcodeRecognizer().recognize(path))

    def test_finds_multiple_codes_on_one_photo(self):
        with tempfile.TemporaryDirectory() as directory:
            first = make_barcode("EQ-0001")
            second = make_barcode("EQ-0002")
            image = Image.new("L", (first.width + second.width + 80, max(first.height, second.height) + 40), "white")
            image.paste(first, (20, 20))
            image.paste(second, (first.width + 60, 20))
            path = Path(directory) / "multiple.png"
            image.save(path)
            self.assertEqual({"EQ-0001", "EQ-0002"}, {code["text"] for code in BarcodeRecognizer().recognize(path)})

    def test_blank_photo_has_no_codes(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "blank.png"
            Image.new("RGB", (200, 200), "white").save(path)
            self.assertEqual([], BarcodeRecognizer().recognize(path))

    def test_corrupt_image_and_pixel_limit_are_reported(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "corrupt.png"
            path.write_bytes(b"\x89PNG\r\n\x1a\nnot an image")
            with self.assertRaises(InvalidJobError):
                BarcodeRecognizer().recognize(path)
            make_barcode().save(path)
            with patch("recognition_worker.barcode_recognizer.MAX_IMAGE_PIXELS", 1), self.assertRaises(InvalidJobError):
                BarcodeRecognizer().recognize(path)
