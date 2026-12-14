import os
from dataclasses import dataclass, field
from pathlib import Path


PROJECT_ROOT = Path(__file__).resolve().parent.parent


def required_setting(name: str) -> str:
    value = os.environ.get(name, "")
    if not value.strip():
        raise ValueError(f"Set {name} in the environment or .env file.")
    return value


def positive_integer(name: str, default: int, maximum: int = 3600) -> int:
    try:
        value = int(os.environ.get(name, str(default)))
    except ValueError:
        raise ValueError(f"{name} must be an integer.") from None
    if value < 1 or value > maximum:
        raise ValueError(f"{name} must be between 1 and {maximum}.")
    return value


@dataclass(frozen=True, slots=True)
class Settings:
    host: str
    port: int
    user: str
    password: str = field(repr=False)
    virtual_host: str
    request_queue: str
    failed_queue: str
    result_queue: str
    photos_root: Path
    reconnect_delay_seconds: int
    log_level: str

    @classmethod
    def from_environment(cls) -> "Settings":
        request_queue = os.environ.get("RABBITMQ_REQUEST_QUEUE", "recognition.requests")
        failed_queue = os.environ.get("RABBITMQ_FAILED_QUEUE", request_queue + ".failed")
        result_queue = os.environ.get("RABBITMQ_RESULT_QUEUE", "recognition.results")
        for name, queue in (("RABBITMQ_REQUEST_QUEUE", request_queue), ("RABBITMQ_FAILED_QUEUE", failed_queue),
                            ("RABBITMQ_RESULT_QUEUE", result_queue)):
            if not queue.strip() or len(queue.encode("utf-8")) > 255 or queue.startswith("amq."):
                raise ValueError(f"{name} must be a non-empty application queue name of at most 255 bytes.")
        if len({request_queue, failed_queue, result_queue}) != 3:
            raise ValueError("Request, failed and result queues must be different.")

        log_level = os.environ.get("LOG_LEVEL", "INFO").upper()
        if log_level not in {"DEBUG", "INFO", "WARNING", "ERROR", "CRITICAL"}:
            raise ValueError("LOG_LEVEL must be DEBUG, INFO, WARNING, ERROR or CRITICAL.")

        root = Path(os.environ.get("PHOTOS_ROOT", "../api/Storage/Photos"))
        if not root.is_absolute():
            root = PROJECT_ROOT / root

        return cls(
            host=os.environ.get("RABBITMQ_HOST", "localhost"),
            port=positive_integer("RABBITMQ_PORT", 5672, 65535),
            user=required_setting("RABBITMQ_USER"),
            password=required_setting("RABBITMQ_PASSWORD"),
            virtual_host=os.environ.get("RABBITMQ_VHOST", "/"),
            request_queue=request_queue,
            failed_queue=failed_queue,
            result_queue=result_queue,
            photos_root=root.resolve(),
            reconnect_delay_seconds=positive_integer("RECONNECT_DELAY_SECONDS", 5),
            log_level=log_level,
        )
