import os
import stat
from dataclasses import dataclass
from pathlib import Path

from recognition_worker.models import InvalidJobError, RecognitionRequest


MAX_PHOTO_SIZE = 10 * 1024 * 1024
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


@dataclass(frozen=True, slots=True)
class PhotoInfo:
    size: int
    path: Path


class PhotoInspector:
    def __init__(self, photos_root: Path) -> None:
        self._photos_root = photos_root.resolve()

    def inspect(self, request: RecognitionRequest) -> PhotoInfo:
        try:
            path = (self._photos_root / request.image_key).resolve(strict=True)
            if not path.is_relative_to(self._photos_root):
                raise InvalidJobError("Photo is outside the configured storage directory.")
            with path.open("rb") as photo:
                info = os.fstat(photo.fileno())
                if not stat.S_ISREG(info.st_mode):
                    raise InvalidJobError("Photo is not a regular file.")
                if info.st_size == 0 or info.st_size > MAX_PHOTO_SIZE:
                    raise InvalidJobError("Photo size must be between 1 byte and 10 MiB.")
                header = photo.read(8)
        except FileNotFoundError:
            raise InvalidJobError("Photo was not found in storage.") from None
        except IsADirectoryError:
            raise InvalidJobError("Photo is not a regular file.") from None

        if request.content_type == "image/png":
            valid_signature = header == PNG_SIGNATURE
        else:
            valid_signature = len(header) == 8 and header.startswith(b"\xff\xd8\xff")
        if not valid_signature:
            raise InvalidJobError("Photo signature does not match contentType.")

        return PhotoInfo(size=info.st_size, path=path)
