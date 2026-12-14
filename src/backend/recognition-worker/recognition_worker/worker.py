import logging
from threading import Event

import pika
from pika.adapters.blocking_connection import BlockingChannel

from recognition_worker.config import Settings
from recognition_worker.models import InvalidJobError, RecognitionRequest
from recognition_worker.photo_inspector import PhotoInspector


logger = logging.getLogger(__name__)


class RecognitionWorker:
    def __init__(self, settings: Settings, inspector: PhotoInspector) -> None:
        self._settings = settings
        self._inspector = inspector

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
            photo = self._inspector.inspect(request)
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

        # This first stage only inspects the photo; barcode recognition comes next.
        logger.info("Photo inspected: scan_id=%s image_key=%s content_type=%s size=%s",
                    request.scan_id, request.image_key, request.content_type, photo.size)
        channel.basic_ack(delivery_tag=delivery_tag)
