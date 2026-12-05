import ipaddress
from typing import Literal
from urllib.parse import urlparse

from pydantic import Field, field_validator, model_validator
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_prefix="ATHERA_ASSISTANT_")

    service_key: str = Field(min_length=32)
    api_base_url: str = "http://127.0.0.1:5200"
    model_base_url: str
    model_name: str = Field(max_length=120)
    model_api_key: str = "unused"
    model_host_allowlist: str = ""
    model_reasoning_effort: Literal["none", "low", "medium", "high"] | None = None
    max_steps: int = 12
    run_timeout_seconds: int = 220
    host: str = "127.0.0.1"
    port: int = 5300

    @field_validator("model_reasoning_effort", mode="before")
    @classmethod
    def empty_reasoning_effort_is_unset(cls, value: object) -> object:
        return None if value == "" else value

    @model_validator(mode="after")
    def validate_model_host_allowed(self) -> "Settings":
        host = urlparse(self.model_base_url).hostname
        if not host:
            raise ValueError("MODEL_BASE_URL must include a host")
        allowed = {
            x.strip().lower() for x in self.model_host_allowlist.split(",") if x.strip()
        }
        lowered = host.lower()
        if lowered == "localhost" or lowered in allowed:
            return self
        try:
            ip = ipaddress.ip_address(lowered)
        except ValueError as exc:
            raise ValueError(
                "MODEL_BASE_URL host must be localhost, a loopback/private IP literal, or allowlisted"
            ) from exc
        if not (ip.is_loopback or ip.is_private):
            raise ValueError(
                "MODEL_BASE_URL host must be localhost, a loopback/private IP literal, or allowlisted"
            )
        return self
