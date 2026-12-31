"""The wake URL of an on-demand world (docs/vworld.md, "Wake contract"). stack.yaml holds a copy of this file."""
import base64
import hashlib
import hmac
import html
import json
import os
import socket
import ssl
import time
from urllib.parse import unquote

POLL = 5
# How long a failed start is reported before another wake tries again.
FAILED_FOR = 30
# A task that stops sooner than this never got going.
STARTUP = 180
# The server's exit status for a world that can't work (vworld/app.py), however long it took to find out.
UNUSABLE = 3
STOPPED = ("DEPROVISIONING", "STOPPED", "DELETED")
STOPPING = ("DEACTIVATING", "STOPPING")
# A world's join code, which short links carry: no I, O, 0 or 1.
ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
PROBE_SECONDS = 2
# CloudFront adds this, so only then are the domain's pages served. The function URL answers as ever.
VIA_DOMAIN = "x-opentown-domain"
ASSOCIATION = "/.well-known/apple-app-site-association"
# Both are constants, so the policy can name them by hash. The part after # stays in the browser.
SCRIPT = 'document.getElementById("open").onclick = function () { location.href = this.dataset.link + location.hash; };'
STYLE = ("body { font: 18px/1.5 system-ui, sans-serif; max-width: 30em; margin: 3em auto; padding: 0 1em; text-align: center; } "
         "button { font: inherit; padding: .8em 1.6em; }")
PAGE = """<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Open in OpenTown</title><style>%s</style></head>
<body><h1>Open in OpenTown</h1>
<p><button id="open" type="button" data-link="%s">Open in OpenTown</button></p>
<p>Nothing happens? Install the game, or copy this page's whole address and use "Paste a link" in the game menu.</p>
<script>%s</script></body></html>
"""


def hashed(text):
    return "'sha256-" + base64.b64encode(hashlib.sha256(text.encode()).digest()).decode() + "'"


SECURITY = {"content-security-policy": f"default-src 'none'; script-src {hashed(SCRIPT)}; style-src {hashed(STYLE)}; "
                                       "base-uri 'none'; form-action 'none'; frame-ancestors 'none'",
            "x-content-type-options": "nosniff", "referrer-policy": "no-referrer", "cache-control": "no-store"}


def join_code(text):
    """A join code as it is compared, or empty if the text isn't one."""
    code = text.replace("-", "").replace(" ", "").upper()
    return code if len(code) == 12 and set(code) <= set(ALPHABET) else ""


def fingerprint(host, port, timeout=PROBE_SECONDS):
    """SHA-256 of the certificate at that address, as the game pins it; None if it can't be had."""
    # The world signs its own certificate, so there is no chain to check: the address is from EC2.
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
    context.check_hostname, context.verify_mode = False, ssl.CERT_NONE
    try:
        with socket.create_connection((host, port), timeout) as plain, context.wrap_socket(plain) as secured:
            return hashlib.sha256(secured.getpeercert(binary_form=True)).hexdigest()
    except OSError:
        return None


def page(status, kind, body):
    return {"statusCode": status, "headers": {"content-type": kind, **SECURITY}, "body": body}


def answer(status, state, **more):
    return status, {"v": 1, "state": state, **more}


def failed(status, message, **more):
    return answer(status, "failed", message=message, **more)


def starting():
    return answer(200, "starting", retry=POLL)


def world(task):
    return next((c for c in task.get("containers", []) if c.get("name") == "world"), {})


def failed_to_start(task, now):
    stopped, started = task.get("stoppedAt"), task.get("startedAt")
    if stopped and now - stopped.timestamp() > FAILED_FOR:
        return False
    if task.get("stopCode") == "TaskFailedToStart":
        return True
    short = not started or (stopped.timestamp() if stopped else now) - started.timestamp() < STARTUP
    code = world(task).get("exitCode")
    return code == UNUSABLE or (short and code != 0)


class Waker:
    def __init__(self, ecs, ec2, secrets, settings, clock=time.time, probe=fingerprint):
        self.ecs, self.ec2, self.secrets = ecs, ec2, secrets
        self.settings, self.clock, self.probe = settings, clock, probe
        self.key, self.code = None, ""
        self.refused = float("-inf")

    def __call__(self, event):
        if self.settings.get("DOMAIN") and VIA_DOMAIN in (event.get("headers") or {}):
            method, path = event["requestContext"]["http"]["method"], event.get("rawPath", "")
            if (method, path) != ("POST", "/w"):
                return self.web(method, path)
        try:
            status, body = self.respond(event)
        except Exception as problem:  # the caller is always owed an answer in the contract's shape
            print(json.dumps({"event": "wake_error", "error": repr(problem)[:500]}))
            status, body = failed(500, "The world could not be woken; try again in a minute", retry=30)
        return {"statusCode": status, "headers": {"content-type": "application/json", "cache-control": "no-store"},
                "body": json.dumps(body)}

    def web(self, method, path):
        """What a browser, or Apple, is given at the domain. No secret is read or checked here."""
        if method == "HEAD":
            # Link previewers ask for the headers first, and must be told the same as a browser would be.
            return dict(self.web("GET", path), body="")
        apps = [name.strip() for name in self.settings.get("APPLE_APP_IDS", "").split(",") if name.strip()]
        if method == "GET" and path == ASSOCIATION and apps:
            details = [{"appIDs": apps, "components": [{"/": "/j/*"}]}]
            return page(200, "application/json", json.dumps({"applinks": {"details": details}}))
        code = join_code(unquote(path[3:])) if method == "GET" and path.startswith("/j/") else ""
        if code:
            link = f"opentown://{self.settings['DOMAIN']}/j/{code[:4]}-{code[4:8]}-{code[8:]}"
            return page(200, "text/html; charset=utf-8", PAGE % (STYLE, html.escape(link), SCRIPT))
        return page(404, "text/plain; charset=utf-8", "Not found")

    def secret(self, name):
        return self.secrets.get_secret_value(SecretId=self.settings[name])["SecretString"]

    def authorised(self, header):
        if self.key is None:
            if self.settings.get("CODE_SECRET"):
                self.code = join_code(self.secret("CODE_SECRET"))
                if not self.code:
                    print(json.dumps({"event": "join_code_unusable"}))
            self.key = self.secret("KEY_SECRET")
        given = header[7:] if header.startswith("Bearer ") else ""
        # Both are always compared, so the time taken doesn't say which was close.
        as_key = hmac.compare_digest(given.encode(), self.key.encode())
        as_code = hmac.compare_digest(join_code(given).encode(), self.code.encode())
        return as_key or (as_code and self.code != "")

    def respond(self, event):
        if not self.authorised((event.get("headers") or {}).get("authorization", "")):
            return failed(401, "This link can't wake the world; ask its owner for a new one")
        try:
            if event["requestContext"]["http"]["method"] != "POST":
                raise ValueError("not a POST")
            text = event.get("body") or ""
            asked = json.loads(base64.b64decode(text) if event.get("isBase64Encoded") else text)
            if asked.get("v") != 1:
                raise ValueError("version")
        except (ValueError, KeyError, AttributeError):
            return failed(501, "This world doesn't understand that request; update the game")
        return self.state(asked.get("wake") is True)

    def state(self, wake):
        tasks, now = self.tasks(), self.clock()
        live = [t for t in tasks if t["desiredStatus"] == "RUNNING" and t["lastStatus"] not in STOPPED + STOPPING]
        if live:
            return self.live(max(live, key=lambda t: t["createdAt"]))
        if not wake:
            return answer(200, "asleep")
        # Still saving: a second server can't open the world yet.
        if any(t["lastStatus"] not in STOPPED for t in tasks):
            return starting()
        newest = max(tasks, key=lambda t: t["createdAt"], default=None)
        if newest and failed_to_start(newest, now):
            print(json.dumps({"event": "start_failed", "task": newest["taskArn"], "reason": newest.get("stoppedReason", "")}))
            return failed(503, "The world failed to start; try again, and tell its owner if it keeps happening",
                          retry=FAILED_FOR)
        return self.start(tasks, newest, now)

    def live(self, task):
        # HEALTHY is `vworld health --ready` passing inside the container: a join will be taken.
        if task["lastStatus"] != "RUNNING" or world(task).get("healthStatus") != "HEALTHY":
            return starting()
        interfaces = [d["value"] for a in task.get("attachments", []) for d in a.get("details", [])
                      if d.get("name") == "networkInterfaceId"]
        found = self.ec2.describe_network_interfaces(NetworkInterfaceIds=interfaces)["NetworkInterfaces"] if interfaces else []
        address = found[0].get("Association", {}).get("PublicIp") if found else None
        if not address:
            return failed(500, "The world has no public address; tell its owner")
        port = int(self.settings["PLAY_PORT"])
        pin = self.probe(address, port)
        return answer(200, "ready", host=address, port=port, **({"fp": pin} if pin else {}))

    def tasks(self):
        """Every task ECS still knows of: those running, and those stopped in the last hour or so."""
        found = {}
        for desired in ("RUNNING", "STOPPED"):
            asked = {"cluster": self.settings["CLUSTER"], "family": self.settings["FAMILY"], "desiredStatus": desired}
            while True:
                page = self.ecs.list_tasks(**asked)
                if page["taskArns"]:
                    described = self.ecs.describe_tasks(cluster=self.settings["CLUSTER"], tasks=page["taskArns"])
                    found.update((t["taskArn"], t) for t in described["tasks"])
                if not page.get("nextToken"):
                    break
                asked["nextToken"] = page["nextToken"]
        return list(found.values())

    def start(self, tasks, newest, now):
        limit = int(self.settings["STARTS_PER_HOUR"])
        if limit < 1:
            return failed(429, "The world's owner has turned waking off", retry=3600)
        recent = sorted(t["createdAt"].timestamp() for t in tasks if t["createdAt"].timestamp() > now - 3600)
        if len(recent) >= limit:
            wait = int(recent[-limit] + 3600 - now) + 1
            return failed(429, f"The world has been started too often; try again in {(wait + 59) // 60} minutes", retry=wait)
        # Two callers that see the same history ask with the same token, and ECS starts one task.
        bucket = str(int(now // 600))
        # ECS may answer a repeated token as before, so after a refusal ask afresh each minute.
        if now - self.refused < 600:
            bucket += f"/{int(now // 60)}"
        token = hashlib.sha256(f"{newest['taskArn'] if newest else ''}|{bucket}".encode()).hexdigest()
        try:
            reply = self.ecs.run_task(
                cluster=self.settings["CLUSTER"], taskDefinition=self.settings["FAMILY"], launchType="FARGATE",
                platformVersion="1.4.0", count=1, clientToken=token, startedBy="wake", enableExecuteCommand=True,
                propagateTags="TASK_DEFINITION",
                networkConfiguration={"awsvpcConfiguration": {
                    "subnets": self.settings["SUBNETS"].split(","), "securityGroups": [self.settings["SECURITY_GROUP"]],
                    "assignPublicIp": "ENABLED"}})
        except Exception as problem:
            if getattr(problem, "response", {}).get("Error", {}).get("Code") == "ConflictException":
                return starting()
            raise
        if not reply.get("tasks"):
            self.refused = now
            print(json.dumps({"event": "run_task_failed", "failures": reply.get("failures")}))
            return failed(503, "There is no room to start the world just now; try again in a few minutes", retry=60)
        print(json.dumps({"event": "started", "task": reply["tasks"][0]["taskArn"]}))
        return starting()


_waker = None


def handler(event, context):
    global _waker
    if _waker is None:
        import boto3

        _waker = Waker(boto3.client("ecs"), boto3.client("ec2"), boto3.client("secretsmanager"), os.environ)
    reply = _waker(event)
    # One line a request, so a burst can be told apart: no key, code or address is in it.
    http = event.get("requestContext", {}).get("http", {})
    part = event.get("rawPath", "").split("/")[1:2]
    print(json.dumps({"event": "request", "method": http.get("method"), "path": part[0][:24] if part else "",
                      "direct": VIA_DOMAIN not in (event.get("headers") or {}), "status": reply["statusCode"]}))
    return reply
