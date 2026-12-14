import logging
import signal
from threading import Event

from recognition_worker.config import Settings
from recognition_worker.barcode_recognizer import BarcodeRecognizer
from recognition_worker.photo_inspector import PhotoInspector
from recognition_worker.worker import RecognitionWorker


def main() -> int:
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")
    logger = logging.getLogger(__name__)
    try:
        settings = Settings.from_environment()
    except ValueError as error:
        logger.error("Invalid worker configuration: %s", error)
        return 2

    logging.getLogger().setLevel(settings.log_level)
    logging.getLogger("pika").setLevel(logging.WARNING)
    stop_event = Event()

    def request_shutdown(signum: int, frame: object) -> None:
        stop_event.set()

    signal.signal(signal.SIGINT, request_shutdown)
    signal.signal(signal.SIGTERM, request_shutdown)

    worker = RecognitionWorker(settings, PhotoInspector(settings.photos_root), BarcodeRecognizer())
    try:
        worker.run(stop_event)
    except Exception:
        logger.exception("Recognition worker terminated unexpectedly")
        return 1
    return 0
