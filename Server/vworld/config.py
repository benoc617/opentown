"""Server settings, read once at start: defaults, then the JSON file, then environment variables."""
import copy
import json
import os

DEFAULTS = {
    "schema": 1,
    "data_dir": "/data",
    "run_dir": "/tmp/vworld",
    "world_name": "OpenTown world",
    "public_address": "",
    "tls": True,
    "listen": {"host": "0.0.0.0", "port": 47600},
    "health": {"host": "0.0.0.0", "port": 8080},
    "admin": {"host": "127.0.0.1", "port": 47800, "allow_remote": False},
    # An empty binary runs the stand-in, which no real client can play against.
    "game": {"binary": "", "port": 47610, "frame_rate": 60, "startup_timeout": 120, "heartbeat_timeout": 15, "stop_timeout": 20},
    "limits": {"pending": 32, "handshake_seconds": 10, "idle_seconds": 10, "drain_seconds": 2.5,
               "failures_per_minute": 10, "max_handshake_bytes": 65536},
}

# Environment variable -> where it lands.
ENVIRONMENT = {
    "VWORLD_DATA_DIR": ("data_dir",),
    "VWORLD_WORLD_NAME": ("world_name",),
    "VWORLD_PUBLIC_ADDRESS": ("public_address",),
    "VWORLD_TLS": ("tls",),
    "VWORLD_GAME_BINARY": ("game", "binary"),
}


class ConfigError(Exception):
    pass


def _merge(into, given, where):
    if not isinstance(given, dict):
        raise ConfigError(f"{where or 'config'} must be an object")
    for key, value in given.items():
        name = f"{where}.{key}" if where else key
        if key not in into:
            raise ConfigError(f"unknown setting: {name}")
        expected = into[key]
        if isinstance(expected, dict):
            _merge(expected, value, name)
            continue
        numeric = isinstance(expected, (int, float)) and not isinstance(expected, bool)
        good = type(value) in (int, float) if numeric else isinstance(value, type(expected))
        if not good:
            raise ConfigError(f"{name} must be of type {type(expected).__name__}")
        into[key] = value


def load(path=None, environment=None):
    environment = os.environ if environment is None else environment
    settings = copy.deepcopy(DEFAULTS)
    path = path or environment.get("VWORLD_CONFIG")
    if path:
        try:
            with open(path, encoding="utf-8") as file:
                _merge(settings, json.load(file), "")
        except (OSError, ValueError) as problem:
            raise ConfigError(f"cannot read {path}: {problem}") from problem
    for variable, keys in ENVIRONMENT.items():
        if variable not in environment:
            continue
        value = environment[variable]
        if variable == "VWORLD_TLS":
            if value not in ("on", "off"):
                raise ConfigError("VWORLD_TLS must be on or off")
            value = value == "on"
        target = settings
        for key in keys[:-1]:
            target = target[key]
        target[keys[-1]] = value
    if settings["schema"] != DEFAULTS["schema"]:
        raise ConfigError(f"config schema {settings['schema']} is not supported")
    for section in ("listen", "health", "admin", "game"):
        if not 0 <= settings[section]["port"] <= 65535:
            raise ConfigError(f"{section}.port is out of range")
    admin = settings["admin"]
    if admin["host"] not in ("127.0.0.1", "::1", "localhost") and not admin["allow_remote"]:
        raise ConfigError("admin.host is not loopback; set admin.allow_remote only behind a private network")
    return settings
