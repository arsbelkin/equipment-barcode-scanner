import json
import os
import tempfile
import unittest
from pathlib import Path
from threading import Event
from unittest.mock import Mock, call, patch
from uuid import uuid4

import pika
from pika.adapters.blocking_connection import BlockingChannel

from recognition_worker.config import Settings
from recognition_worker.barcode_recognizer import BarcodeRecognizer
from recognition_worker.models import InvalidJobError, RecognitionRequest
from recognition_worker.photo_inspector import MAX_PHOTO_SIZE, PhotoInfo, PhotoInspector
from recognition_worker.worker import RecognitionWorker


PNG = bytes.fromhex("89504e470d0a1a0a") + b"test photo contents"
JPEG = bytes.fromhex("ffd8ffe000104a464946")


def request_body(scan_id=None, image_key=None, content_type="image/png"):
    return json.dumps({
        "scanId": str(scan_id or uuid4()),
        "imageKey": image_key or uuid4().hex + ".png",
        "contentType": content_type,
    }).encode()


def test_settings(root=Path("photos")):
    return Settings(
        host="localhost", port=5672, user="test", password="test-secret", virtual_host="/",
        request_queue="test.requests", failed_queue="test.requests.failed", result_queue="test.results", photos_root=root,
        reconnect_delay_seconds=1, log_level="INFO",
    )


class RequestTests(unittest.TestCase):
    def test_api_contract_and_message_id_are_accepted(self):
        scan_id = uuid4()
        request = RecognitionRequest.from_message(request_body(scan_id=scan_id), str(scan_id))
        self.assertEqual(scan_id, request.scan_id)
        self.assertEqual("image/png", request.content_type)

    def test_invalid_json_and_non_objects_are_rejected(self):
        for body in (b"not json", b"\xff", b"[]", b"null", b"1", b"x" * (16 * 1024 + 1)):
            with self.subTest(body=body[:20]), self.assertRaises(InvalidJobError):
                RecognitionRequest.from_message(body)

    def test_invalid_fields_and_path_traversal_are_rejected(self):
        valid = json.loads(request_body())
        cases = [
            {"scanId": "not-a-uuid"}, {"scanId": "00000000-0000-0000-0000-000000000000"},
            {"scanId": None}, {"imageKey": "../photo.png"}, {"imageKey": "C:\\photos\\photo.png"},
            {"imageKey": "/etc/passwd"}, {"imageKey": 123}, {"contentType": "text/html"},
            {"imageKey": uuid4().hex + ".jpg"},
        ]
        for invalid in cases:
            with self.subTest(invalid=invalid), self.assertRaises(InvalidJobError):
                RecognitionRequest.from_message(json.dumps(valid | invalid).encode())

    def test_inconsistent_message_id_is_rejected(self):
        with self.assertRaises(InvalidJobError):
            RecognitionRequest.from_message(request_body(), str(uuid4()))


class PhotoInspectorTests(unittest.TestCase):
    def test_png_and_jpeg_files_are_read_without_modification(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            for content, extension, content_type in ((PNG, ".png", "image/png"), (JPEG, ".jpg", "image/jpeg")):
                key = uuid4().hex + extension
                (root / key).write_bytes(content)
                request = RecognitionRequest.from_message(request_body(image_key=key, content_type=content_type))
                info = PhotoInspector(root).inspect(request)
                self.assertEqual(len(content), info.size)
                self.assertEqual(content, (root / key).read_bytes())

    def test_missing_empty_and_spoofed_photos_are_rejected(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            request = RecognitionRequest.from_message(request_body())
            with self.assertRaises(InvalidJobError):
                PhotoInspector(root).inspect(request)
            for content in (b"", b"not an image", JPEG):
                (root / request.image_key).write_bytes(content)
                with self.subTest(content=content), self.assertRaises(InvalidJobError):
                    PhotoInspector(root).inspect(request)

    def test_oversized_photo_is_rejected_before_reading_contents(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            request = RecognitionRequest.from_message(request_body())
            with (root / request.image_key).open("wb") as photo:
                photo.truncate(MAX_PHOTO_SIZE + 1)
            with self.assertRaises(InvalidJobError):
                PhotoInspector(root).inspect(request)

    def test_resolved_paths_outside_storage_are_rejected(self):
        # Also checks the inspector when called directly, outside JSON parsing.
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            photos = root / "photos"
            photos.mkdir()
            (root / "outside.png").write_bytes(PNG)
            request = RecognitionRequest(uuid4(), "../outside.png", "image/png")
            with self.assertRaises(InvalidJobError):
                PhotoInspector(photos).inspect(request)


class AcknowledgementTests(unittest.TestCase):
    def setUp(self):
        self.channel = Mock(spec=BlockingChannel)
        self.inspector = Mock(spec=PhotoInspector)
        self.inspector.inspect.return_value = PhotoInfo(size=100, path=Path("photo.png"))
        self.recognizer = Mock(spec=BarcodeRecognizer)
        self.recognizer.recognize.return_value = [{"text": "EQ-0001", "format": "QRCode"}]
        self.worker = RecognitionWorker(test_settings(), self.inspector, self.recognizer)
        self.scan_id = uuid4()
        self.body = request_body(scan_id=self.scan_id)
        self.properties = pika.BasicProperties(message_id=str(self.scan_id), content_type="application/json")

    def test_result_is_published_before_request_is_acknowledged(self):
        self.worker.handle_message(self.channel, 42, self.properties, self.body)
        self.inspector.inspect.assert_called_once()
        self.channel.basic_ack.assert_called_once_with(delivery_tag=42)
        publication = self.channel.basic_publish.call_args.kwargs
        self.assertEqual("test.results", publication["routing_key"])
        self.assertTrue(publication["mandatory"])
        self.assertEqual(2, publication["properties"].delivery_mode)
        self.assertEqual(str(self.scan_id), publication["properties"].message_id)
        result = json.loads(publication["body"])
        self.assertEqual("Completed", result["status"])
        self.assertEqual("EQ-0001", result["codes"][0]["text"])
        self.assertEqual("basic_publish", self.channel.mock_calls[0][0])
        self.assertEqual(call.basic_ack(delivery_tag=42), self.channel.mock_calls[1])

    def test_bad_request_is_preserved_in_failed_queue_before_ack(self):
        self.worker.handle_message(self.channel, 42, self.properties, b"invalid-json")
        self.inspector.inspect.assert_not_called()
        publication = self.channel.basic_publish.call_args.kwargs
        self.assertEqual("test.requests.failed", publication["routing_key"])
        self.assertEqual(b"invalid-json", publication["body"])
        self.assertTrue(publication["mandatory"])
        self.assertEqual(2, publication["properties"].delivery_mode)
        self.assertEqual(str(self.scan_id), publication["properties"].message_id)
        self.assertIn("failure_reason", publication["properties"].headers)
        self.assertEqual("basic_publish", self.channel.mock_calls[0][0])
        self.assertEqual(call.basic_ack(delivery_tag=42), self.channel.mock_calls[1])

    def test_failed_queue_publish_failure_does_not_ack_original(self):
        self.channel.basic_publish.side_effect = pika.exceptions.UnroutableError([])
        with self.assertRaises(pika.exceptions.UnroutableError):
            self.worker.handle_message(self.channel, 42, self.properties, b"invalid-json")
        self.channel.basic_ack.assert_not_called()

    def test_missing_photo_returns_a_failed_result(self):
        self.inspector.inspect.side_effect = InvalidJobError("Photo was not found in storage.")
        self.worker.handle_message(self.channel, 42, self.properties, self.body)
        self.channel.basic_publish.assert_called_once()
        publication = self.channel.basic_publish.call_args.kwargs
        self.assertEqual("test.results", publication["routing_key"])
        self.assertEqual("Failed", json.loads(publication["body"])["status"])
        self.channel.basic_ack.assert_called_once_with(delivery_tag=42)

    def test_storage_io_failure_leaves_message_unacknowledged(self):
        self.inspector.inspect.side_effect = PermissionError("Storage unavailable")
        with self.assertRaises(PermissionError):
            self.worker.handle_message(self.channel, 42, self.properties, self.body)
        self.channel.basic_ack.assert_not_called()
        self.channel.basic_publish.assert_not_called()

    def test_failed_result_publication_does_not_ack_original(self):
        self.channel.basic_publish.side_effect = pika.exceptions.NackError([])
        with self.assertRaises(pika.exceptions.NackError):
            self.worker.handle_message(self.channel, 42, self.properties, self.body)
        self.channel.basic_ack.assert_not_called()

    def test_photo_without_codes_is_not_recognized_with_an_empty_list(self):
        self.recognizer.recognize.return_value = []
        self.worker.handle_message(self.channel, 42, self.properties, self.body)
        result = json.loads(self.channel.basic_publish.call_args.kwargs["body"])
        self.assertEqual("NotRecognized", result["status"])
        self.assertEqual([], result["codes"])
        self.assertIsNone(result["error"])

    def test_worker_recovers_after_connection_failure(self):
        stop = Event()
        attempts = 0

        def consume(stop_event):
            nonlocal attempts
            attempts += 1
            if attempts == 1:
                raise pika.exceptions.AMQPConnectionError()
            stop_event.set()

        with patch.object(self.worker, "_consume", side_effect=consume):
            self.worker.run(stop)
        self.assertEqual(2, attempts)


class SettingsTests(unittest.TestCase):
    @patch.dict(os.environ, {"RABBITMQ_USER": "test", "RABBITMQ_PASSWORD": "private-password"}, clear=True)
    def test_local_defaults_and_password_hiding(self):
        settings = Settings.from_environment()
        self.assertEqual("recognition.requests", settings.request_queue)
        self.assertEqual("recognition.requests.failed", settings.failed_queue)
        self.assertTrue(settings.photos_root.is_absolute())
        self.assertNotIn("private-password", repr(settings))

    @patch.dict(os.environ, {}, clear=True)
    def test_credentials_are_required(self):
        with self.assertRaises(ValueError):
            Settings.from_environment()

    @patch.dict(os.environ, {"RABBITMQ_USER": "test", "RABBITMQ_PASSWORD": "test"}, clear=True)
    def test_invalid_port_and_identical_queues_are_rejected(self):
        for values in ({"RABBITMQ_PORT": "0"}, {"RABBITMQ_PORT": "not-a-port"},
                       {"RABBITMQ_FAILED_QUEUE": "recognition.requests"}):
            with self.subTest(values=values), patch.dict(os.environ, values), self.assertRaises(ValueError):
                Settings.from_environment()


if __name__ == "__main__":
    unittest.main()
