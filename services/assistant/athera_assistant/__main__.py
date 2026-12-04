import uvicorn

from athera_assistant.main import create_app
from athera_assistant.settings import Settings


def main() -> None:
    settings = Settings()  # pyright: ignore[reportCallIssue]
    uvicorn.run(
        create_app(settings), host=settings.host, port=settings.port, log_level="info"
    )


if __name__ == "__main__":
    main()
