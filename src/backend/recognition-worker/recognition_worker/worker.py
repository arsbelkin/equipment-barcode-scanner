import json
import logging
from threading import Event

import pika
from pika.adapters.blocking_connection import BlockingChannel

from recognition_worker.config import Settings
from recognition_worker.barcode_recognizer import BarcodeRecognizer
from recognition_worker.models import InvalidJobError, RecognitionRequest
from recognition_worker.photo_inspector import PhotoInspector


logger = logging.getLogger(__name__)


class RecognitionWorker:
    def __init__(self, settings: Settings, inspector: PhotoInspector, recognizer: BarcodeRecognizer) -> None:
        self._settings = settings
        self._inspector = inspector
        self._recognizer = recognizer

    def run(self, stop_event: Event) -> None:
        while not stop_event.is_set():
            try:
                self._consume(stop_event)
            except (pika.exceptions.AMQPError, OSError) as error:
                if stop_event.is_set():
                    break
                logger.warning("Worker connection interrupted (%s); retrying in %s seconds",
                               type(error).__name__, self._settings.reconnect_delay_seconds)
                stop_event.wait(self._settings.reconnect_delay_seconds)

        logger.info("Recognition worker stopped")

    def _consume(self, stop_event: Event) -> None:
        parameters = pika.ConnectionParameters(
            host=self._settings.host,
            port=self._settings.port,
            virtual_host=self._settings.virtual_host,
            credentials=pika.PlainCredentials(self._settings.user, self._settings.password),
            heartbeat=60,
            socket_timeout=5,
            stack_timeout=10,
            blocked_connection_timeout=10,
            connection_attempts=1,
        )
        with pika.BlockingConnection(parameters) as connection:
            channel = connection.channel()
            # Keep declaration compatible with the .NET publisher's existing queue.
            channel.queue_declare(queue=self._settings.request_queue, durable=True)
            channel.queue_declare(queue=self._settings.failed_queue, durable=True)
            channel.queue_declare(queue=self._settings.result_queue, durable=True)
            channel.basic_qos(prefetch_count=1)
            channel.confirm_delivery()
            logger.info("Waiting for jobs: queue=%s photos_root=%s",
                        self._settings.request_queue, self._settings.photos_root)

            for method, properties, body in channel.consume(
                self._settings.request_queue, auto_ack=False, inactivity_timeout=1
            ):
                if stop_event.is_set():
                    break
                if method is None:
                    continue
                self.handle_message(channel, method.delivery_tag, properties, body)

    def handle_message(
        self, channel: BlockingChannel, delivery_tag: int, properties: pika.BasicProperties, body: bytes
    ) -> None:
        try:
            request = RecognitionRequest.from_message(body, properties.message_id)
        except InvalidJobError as error:
            # Preserve bad jobs in a separate durable queue before acknowledging them.
            # Publisher confirms and mandatory routing prevent silent loss here.
            channel.basic_publish(
                exchange="",
                routing_key=self._settings.failed_queue,
                mandatory=True,
                properties=pika.BasicProperties(
                    content_type=properties.content_type or "application/octet-stream",
                    delivery_mode=2,
                    message_id=properties.message_id,
                    headers={"failure_reason": str(error), "source_queue": self._settings.request_queue},
                ),
                body=body,
            )
            channel.basic_ack(delivery_tag=delivery_tag)
            logger.warning("Job moved to %s: message_id=%s reason=%s",
                           self._settings.failed_queue, properties.message_id, error)
            return

        try:
            photo = self._inspector.inspect(request)
            codes = self._recognizer.recognize(photo.path)
            status = "Completed" if codes else "NotRecognized"
            result = {"scanId": str(request.scan_id), "status": status, "codes": codes, "error": None}
        except InvalidJobError as error:
            result = {"scanId": str(request.scan_id), "status": "Failed", "codes": [], "error": str(error)}

        # Publisher confirms are enabled on this channel. Only acknowledge the
        # request once RabbitMQ has accepted the persistent result message.
        channel.basic_publish(
            exchange="",
            routing_key=self._settings.result_queue,
            mandatory=True,
            properties=pika.BasicProperties(
                content_type="application/json", content_encoding="utf-8", delivery_mode=2,
                message_id=str(request.scan_id), type="recognition.result",
            ),
            body=json.dumps(result, ensure_ascii=True).encode("utf-8"),
        )
        channel.basic_ack(delivery_tag=delivery_tag)
        logger.info("Recognition result sent: scan_id=%s status=%s codes=%s",
                    request.scan_id, result["status"], len(result["codes"]))
