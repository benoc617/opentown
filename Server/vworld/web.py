"""Just enough HTTP for the health checks and the admin API."""
import asyncio
import hmac
import json

from .log import log
from .store import Refused

STATUS = {200: "OK", 400: "Bad Request", 401: "Unauthorized", 404: "Not Found", 500: "Internal Server Error", 503: "Service Unavailable"}


class NotFound(Exception):
    pass


async def serve(host, port, route, token=None):
    """Listens and answers with route(method, path, body) -> (code, dict). A token makes it required."""

    async def answer(reader, writer):
        try:
            code, reply = await asyncio.wait_for(handle(reader), 30)
            data = json.dumps(reply).encode()
            writer.write(f"HTTP/1.1 {code} {STATUS[code]}\r\nContent-Type: application/json\r\n"
                         f"Content-Length: {len(data)}\r\nConnection: close\r\n\r\n".encode() + data)
            await writer.drain()
        except (asyncio.TimeoutError, asyncio.IncompleteReadError, ConnectionError, OSError, ValueError):
            pass
        finally:
            writer.close()

    async def handle(reader):
        method, path = (await reader.readline()).decode("latin-1").split()[:2]
        headers = {}
        for _ in range(64):
            line = (await reader.readline()).decode("latin-1").strip()
            if not line:
                break
            name, _, value = line.partition(":")
            headers[name.lower()] = value.strip()
        if token and not hmac.compare_digest(headers.get("authorization", "").encode("latin-1"), f"Bearer {token}".encode()):
            return 401, {"error": "bad or missing admin token"}
        length = int(headers.get("content-length", 0))
        if not 0 <= length <= 65536:
            return 400, {"error": "body too large"}
        try:
            body = json.loads(await reader.readexactly(length)) if length else {}
            if not isinstance(body, dict):
                raise Refused("The body must be a JSON object")
            return await route(method, path, body)
        except NotFound:
            return 404, {"error": "no such thing"}
        except (Refused, ValueError, TypeError, KeyError) as problem:
            return 400, {"error": str(problem)}
        except Exception as problem:  # the server must outlive a bug in one request
            log("request_failed", "error", path=path, error=repr(problem))
            return 500, {"error": "internal error; see the server log"}

    return await asyncio.start_server(answer, host, port)
