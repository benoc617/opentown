"""Server settings, read once at start: defaults, then the JSON file, then environment variables."""
import copy
import ipaddress
import json
import os
from urllib.parse import urlsplit

from .store import reserved

DEFAULTS = {
    "schema": 1,
    "data_dir": "/data",
    "run_dir": "/tmp/vworld",
    "world_name": "OpenTown world",
    "public_address": "",
    # minutes: stop the server when nobody has played for this long (0: never). wake_minutes: the same, when
    # nobody has played since it started.
    # max_hours: stop after this long whoever seems to be playing (0: never), in case the world hangs or miscounts.
    "idle": {"minutes": 0, "wake_minutes": 5, "max_hours": 0},
    # url and key: the HTTPS endpoint that starts this world when it is stopped, and the key it asks for.
    # link and join_code: the start of a short link (https://play.example.com/j/) and the code that follows it.
    "wake": {"url": "", "key": "", "link": "", "join_code": ""},
    "tls": True,
    "listen": {"host": "0.0.0.0", "port": 47600},
    "health": {"host": "0.0.0.0", "port": 8080},
    "admin": {"host": "127.0.0.1", "port": 47800, "allow_remote": False},
    # The management pages. hosts: names it may be asked for by; trusted_proxies: whose X-Forwarded headers count.
    # alb_mode: off, require (an ALB identity and then the token) or accept (the ALB identity alone, for alb_users).
    "ui": {"enabled": True, "host": "127.0.0.1", "port": 47802, "allow_remote": False, "hosts": [], "trusted_proxies": [],
           "idle_minutes": 15, "session_hours": 8, "alb_mode": "off", "alb_arn": "", "alb_users": []},
    "backup": {"every_hours": 24, "keep": 14},
    # The app ids whose Game Center sign-ins are taken; none turns it off.
    "game_center": {"bundle_ids": [], "max_age_minutes": 15},
    # An empty binary runs the stand-in, which no real client can play against. output_lines: how much of the
    # game's output each start may write to the log.
    "game": {"binary": "", "port": 47610, "frame_rate": 60, "startup_timeout": 120, "heartbeat_timeout": 15, "stop_timeout": 20,
             "output_lines": 2000},
    "limits": {"pending": 32, "pending_per_address": 4, "connections": 64, "per_address": 8, "connects_per_minute": 60,
               "joins_per_minute": 20, "handshake_seconds": 10, "idle_seconds": 10, "drain_seconds": 2.5,
               "failures_per_minute": 10, "max_handshake_bytes": 65536,
               # Someone asking to join is held this long at most, and told they still are this often.
               "wait_minutes": 5, "wait_beat_seconds": 4},
}

# Environment variable -> where it lands.
ENVIRONMENT = {
    "VWORLD_DATA_DIR": ("data_dir",),
    "VWORLD_RUN_DIR": ("run_dir",),
    "VWORLD_WORLD_NAME": ("world_name",),
    "VWORLD_PUBLIC_ADDRESS": ("public_address",),
    "VWORLD_TLS": ("tls",),
    "VWORLD_IDLE_MINUTES": ("idle", "minutes"),
    "VWORLD_IDLE_WAKE_MINUTES": ("idle", "wake_minutes"),
    "VWORLD_IDLE_MAX_HOURS": ("idle", "max_hours"),
    "VWORLD_WAKE_URL": ("wake", "url"),
    "VWORLD_WAKE_KEY": ("wake", "key"),
    "VWORLD_LINK_BASE": ("wake", "link"),
    "VWORLD_JOIN_CODE": ("wake", "join_code"),
    "VWORLD_GAME_BINARY": ("game", "binary"),
    "VWORLD_UI_HOST": ("ui", "host"),
    "VWORLD_UI_ALLOW_REMOTE": ("ui", "allow_remote"),
    "VWORLD_UI_HOSTS": ("ui", "hosts"),
    "VWORLD_UI_TRUSTED_PROXIES": ("ui", "trusted_proxies"),
    "VWORLD_UI_ALB_MODE": ("ui", "alb_mode"),
    "VWORLD_UI_ALB_ARN": ("ui", "alb_arn"),
    "VWORLD_UI_ALB_USERS": ("ui", "alb_users"),
    "VWORLD_BACKUP_HOURS": ("backup", "every_hours"),
    "VWORLD_GAME_CENTER_BUNDLE_IDS": ("game_center", "bundle_ids"),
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
        if isinstance(expected, list):
            good = good and all(isinstance(item, str) for item in value)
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
        target = settings
        for key in keys[:-1]:
            target = target[key]
        target[keys[-1]] = _convert(variable, environment[variable], target[keys[-1]])
    _check(settings)
    return settings


def _convert(variable, value, default):
    """An environment variable's text as the type of the setting it replaces."""
    if isinstance(default, bool):
        if value not in ("on", "off"):
            raise ConfigError(f"{variable} must be on or off")
        return value == "on"
    if isinstance(default, list):
        return [item.strip() for item in value.split(",") if item.strip()]
    if isinstance(default, int):
        if not value.isdigit():
            raise ConfigError(f"{variable} must be a number")
        return int(value)
    return value


def _check(settings):
    if settings["schema"] != DEFAULTS["schema"]:
        raise ConfigError(f"config schema {settings['schema']} is not supported")
    # What the game calls a player's own town: a world by that name would pass for one.
    if reserved(settings["world_name"]):
        raise ConfigError("world_name can't be 'Local world': the game uses that for a player's own town")
    for section in ("listen", "health", "admin", "ui", "game"):
        if not 0 <= settings[section]["port"] <= 65535:
            raise ConfigError(f"{section}.port is out of range")
    for section in ("admin", "ui"):
        if settings[section]["host"] not in ("127.0.0.1", "::1", "localhost") and not settings[section]["allow_remote"]:
            raise ConfigError(f"{section}.host is not loopback; set {section}.allow_remote only behind a private network")
    if settings["idle"]["minutes"] < 0 or not settings["idle"]["wake_minutes"] > 0:
        raise ConfigError("idle.minutes must be 0 or more, and idle.wake_minutes more than 0")
    if settings["idle"]["max_hours"] < 0 or settings["game"]["output_lines"] < 0:
        raise ConfigError("idle.max_hours and game.output_lines must be 0 or more")
    url = settings["wake"]["url"]
    if url and (urlsplit(url).scheme != "https" or not urlsplit(url).hostname):
        raise ConfigError("wake.url must be an https URL")
    link = settings["wake"]["link"]
    if link and not (urlsplit(link).scheme == "https" and urlsplit(link).hostname and link.endswith("/")
                     and "?" not in link and "#" not in link):
        raise ConfigError("wake.link must be an https URL ending in /")
    ui = settings["ui"]
    try:
        for network in ui["trusted_proxies"]:
            ipaddress.ip_network(network)
    except ValueError as problem:
        raise ConfigError(f"ui.trusted_proxies: {problem}") from None
    if ui["alb_mode"] not in ("off", "require", "accept"):
        raise ConfigError("ui.alb_mode must be off, require or accept")
    if ui["alb_mode"] != "off" and not ui["alb_arn"].startswith("arn:"):
        raise ConfigError("ui.alb_mode needs ui.alb_arn, the load balancer whose signature to trust")
    if ui["alb_mode"] == "accept" and not ui["alb_users"]:
        raise ConfigError("ui.alb_mode accept needs ui.alb_users, or anyone the identity provider knows would be an admin")
    # A device takes silence for a lost server, so the beat may not be slow.
    if not (settings["limits"]["wait_minutes"] > 0 and 0 < settings["limits"]["wait_beat_seconds"] <= 10):
        raise ConfigError("limits.wait_minutes must be more than 0, and limits.wait_beat_seconds from 0 to 10")
    if settings["backup"]["keep"] < 1:
        raise ConfigError("backup.keep must be at least 1")
    if not settings["game_center"]["max_age_minutes"] > 0:
        raise ConfigError("game_center.max_age_minutes must be more than 0")
