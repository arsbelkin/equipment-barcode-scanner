import warnings
from pathlib import Path

import zxingcpp
from PIL import Image, ImageOps, UnidentifiedImageError

from recognition_worker.models import InvalidJobError


MAX_IMAGE_PIXELS = 20_000_000
MAX_CODES = 32
MAX_CODE_TEXT_LENGTH = 8192


class BarcodeRecognizer:
    def recognize(self, path: Path) -> list[dict[str, str]]:
        try:
            with warnings.catch_warnings():
                warnings.simplefilter("error", Image.DecompressionBombWarning)
                with Image.open(path, formats=["PNG", "JPEG"]) as original:
                    if original.width * original.height > MAX_IMAGE_PIXELS:
                        raise InvalidJobError("Image exceeds the limit of 20 million pixels.")
                    image = ImageOps.exif_transpose(original)
                    if image.mode in {"RGBA", "LA", "P"}:
                        foreground = image.convert("RGBA")
                        background = Image.new("RGBA", foreground.size, "white")
                        image = Image.alpha_composite(background, foreground)
                    image = image.convert("RGB")
                    barcodes = zxingcpp.read_barcodes(image)
        except InvalidJobError:
            raise
        except (UnidentifiedImageError, OSError, ValueError, Image.DecompressionBombError,
                Image.DecompressionBombWarning):
            raise InvalidJobError("Image is damaged, unsupported or cannot be decoded.") from None
        except RuntimeError:
            raise InvalidJobError("Barcode recognition failed.") from None

        codes = []
        seen = set()
        for barcode in barcodes:
            if not barcode.valid:
                continue
            code = (barcode.text, barcode.format.name)
            if code in seen:
                continue
            if len(code[0]) > MAX_CODE_TEXT_LENGTH:
                raise InvalidJobError("Recognized barcode text exceeds 8192 characters.")
            seen.add(code)
            codes.append({"text": code[0], "format": code[1]})
            if len(codes) > MAX_CODES:
                raise InvalidJobError("Image contains more than 32 different barcodes.")

        return codes
