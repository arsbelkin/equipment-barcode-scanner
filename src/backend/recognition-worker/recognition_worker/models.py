import json
import re
from dataclasses import dataclass
from uuid import UUID


class InvalidJobError(ValueError):
    pass


@dataclass(frozen=True, slots=True)
class RecognitionRequest:
    scan_id: UUID
    image_key: str
    content_type: str

    @classmethod
    def from_message(cls, body: bytes, message_id: str | None = None) -> "RecognitionRequest":
        if len(body) > 16 * 1024:
            raise InvalidJobError("Request metadata exceeds 16 KiB.")
        try:
            data = json.loads(body.decode("utf-8"))
        except (UnicodeDecodeError, ValueError, RecursionError):
            raise InvalidJobError("Request body must be a UTF-8 JSON object.") from None
        if not isinstance(data, dict):
            raise InvalidJobError("Request body must be a JSON object.")

        scan_id = data.get("scanId")
        if not isinstance(scan_id, str):
            raise InvalidJobError("scanId must be a UUID string.")
        try:
            parsed_id = UUID(scan_id)
        except ValueError:
            raise InvalidJobError("scanId must be a UUID string.") from None
        if parsed_id.int == 0:
            raise InvalidJobError("scanId must not be empty.")
        if message_id is not None and message_id != str(parsed_id):
            raise InvalidJobError("AMQP MessageId must match scanId.")

        image_key = data.get("imageKey")
        if not isinstance(image_key, str) or re.fullmatch(r"[0-9a-f]{32}\.(jpg|png)", image_key) is None:
            raise InvalidJobError("imageKey must be a stored JPEG or PNG filename.")
        expected_content_type = "image/png" if image_key.endswith(".png") else "image/jpeg"
        if data.get("contentType") != expected_content_type:
            raise InvalidJobError("contentType must match the image filename extension.")

        return cls(parsed_id, image_key, expected_content_type)
