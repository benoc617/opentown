"""Just enough HTTP for the health checks, the admin API and the management pages."""
import asyncio
import hmac
import json
from urllib.parse import urlsplit

from .log import log
from .store import Refused

STATUS = {200: "OK", 303: "See Other", 400: "Bad Request", 401: "Unauthorized", 403: "Forbidden", 404: "Not Found",
          405: "Method Not Allowed", 413: "Content Too Large", 421: "Misdirected Request", 429: "Too Many Requests",
          500: "Internal Server Error", 503: "Service Unavailable"}


class NotFound(Exception):
    pass


class BadRequest(Exception):
    def __init__(self, code, reason):
        super().__init__(reason)
        self.code = code


class Request:
    def __init__(self, method, target, headers, body, address):
        split = urlsplit(target)
        self.method, self.target, self.path, self.query = method, target, split.path, split.query
        self.headers, self.body, self.address = headers, body, address


class Response:
    def __init__(self, code=200, body=b"", kind="text/plain; charset=utf-8", headers=()):
        self.code, self.body, self.kind, self.headers = code, body, kind, list(headers)


def as_json(code, data):
    return Response(code, json.dumps(data).encode(), "application/json")


async def read_request(reader, address, largest):
    line = await reader.readline()
    parts = line.decode("latin-1").split()
    if len(parts) != 3 or len(line) > 4096:
        raise BadRequest(400, "bad request line")
    headers, size = {}, 0
    while True:
        line = await reader.readline()
        size += len(line)
        if size > 16384:
            raise BadRequest(400, "headers too long")
        if line in (b"\r\n", b"\n", b""):
            break
        name, _, value = line.decode("latin-1").partition(":")
        name = name.strip().lower()
        # Two lengths, or a chunked body, would let the two ends of a proxy disagree about where a request stops.
        if name == "transfer-encoding" or (name == "content-length" and name in headers):
            raise BadRequest(400, "unsupported framing")
        headers[name] = value.strip() if name != "cookie" or name not in headers else f"{headers[name]}; {value.strip()}"
    length = headers.get("content-length", "0")
    if not length.isdigit():
        raise BadRequest(400, "bad content length")
    if int(length) > largest:
        raise BadRequest(413, "body too large")
    return Request(parts[0], parts[1], headers, await reader.readexactly(int(length)), address)


async def serve(host, port, handler, largest=65536, connections=64):
    """Listens and answers each request with `await handler(request)`."""
    open_now = [0]

    async def answer(reader, writer):
        open_now[0] += 1
        try:
            if open_now[0] > connections:
                return
            address = (writer.get_extra_info("peername") or ("unknown",))[0]
            try:
                reply = await handler(await asyncio.wait_for(read_request(reader, address, largest), 10))
            except BadRequest as problem:
                reply = as_json(problem.code, {"error": str(problem)})
            except (asyncio.TimeoutError, asyncio.IncompleteReadError, ConnectionError, OSError, ValueError):
                return
            except Exception as problem:  # the server must outlive a bug in one request
                log("request_failed", "error", error=repr(problem))
                reply = as_json(500, {"error": "internal error; see the server log"})
            head = [f"HTTP/1.1 {reply.code} {STATUS[reply.code]}", f"Content-Type: {reply.kind}",
                    f"Content-Length: {len(reply.body)}", "Connection: close", "X-Content-Type-Options: nosniff",
                    *(f"{name}: {value}" for name, value in reply.headers)]
            writer.write("\r\n".join(head).encode("latin-1") + b"\r\n\r\n" + reply.body)
            await asyncio.wait_for(writer.drain(), 30)
        except (asyncio.TimeoutError, ConnectionError, OSError):
            pass
        finally:
            open_now[0] -= 1
            writer.close()

    return await asyncio.start_server(answer, host, port)


def api(route, token):
    """The admin API: JSON in and out, behind the admin token. route(method, target, body, who) -> (code, dict)."""
    expected = f"Bearer {token}".encode()

    async def handler(request):
        if not hmac.compare_digest(request.headers.get("authorization", "").encode("latin-1"), expected):
            log("admin_api_denied", "warning", address=request.address)
            return as_json(401, {"error": "bad or missing admin token"})
        try:
            body = json.loads(request.body) if request.body else {}
            if not isinstance(body, dict):
                raise Refused("The body must be a JSON object")
            return as_json(*await route(request.method, request.target, body, f"api {request.address}"))
        except NotFound:
            return as_json(404, {"error": "no such thing"})
        except (Refused, ValueError, TypeError, KeyError, RecursionError) as problem:
            return as_json(400, {"error": str(problem)})

    return handler
