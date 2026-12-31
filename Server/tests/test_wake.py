"""The wake function (deploy/ecs/wake.py) against stand-ins for ECS, EC2 and Secrets Manager."""
import base64
import contextlib
import datetime
import hashlib
import importlib.util
import io
import json
import os
import re
import socket
import unittest

from vworld import app

ECS_FILES = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "deploy", "ecs")
spec = importlib.util.spec_from_file_location("wake", os.path.join(ECS_FILES, "wake.py"))
wake = importlib.util.module_from_spec(spec)
spec.loader.exec_module(wake)

KEY = "k" * 48
NOW = 1_800_000_000.0
SETTINGS = {"CLUSTER": "c", "FAMILY": "world-family", "SUBNETS": "subnet-a,subnet-b", "SECURITY_GROUP": "sg-1",
            "KEY_SECRET": "secret", "PLAY_PORT": "47600", "STARTS_PER_HOUR": "3"}


def ago(seconds):
    return datetime.datetime.fromtimestamp(NOW - seconds, datetime.timezone.utc)


def task(number, last="RUNNING", desired="RUNNING", age=60, health="UNKNOWN", stopped=None, code=None, ran=None, **more):
    container = {"name": "world", "healthStatus": health, **({} if code is None else {"exitCode": code})}
    record = {"taskArn": f"task/{number}", "lastStatus": last, "desiredStatus": desired, "createdAt": ago(age),
              "containers": [{"name": "backup-copy"}, container],
              "attachments": [{"details": [{"name": "networkInterfaceId", "value": f"eni-{number}"}]}], **more}
    if stopped is not None:
        record["stoppedAt"] = ago(stopped)
        if ran is not None:
            record["startedAt"] = ago(stopped + ran)
    return record


def gone(number, **more):
    return task(number, "STOPPED", "STOPPED", **{"stopped": 600, "code": 0, "ran": 900, **more})


class Conflict(Exception):
    response = {"Error": {"Code": "ConflictException"}}


class Ecs:
    def __init__(self, *tasks):
        self.tasks, self.runs, self.tokens = list(tasks), [], {}
        # ECS is eventually consistent: a list may not show what was just started.
        self.stale, self.refuse, self.fail = False, None, []

    def list_tasks(self, cluster, family, desiredStatus, nextToken=None):
        found = [] if self.stale else [t["taskArn"] for t in self.tasks if t["desiredStatus"] == desiredStatus]
        # A page of one, so that paging is used.
        at = int(nextToken or 0)
        return {"taskArns": found[at:at + 1], **({"nextToken": str(at + 1)} if found[at + 1:] else {})}

    def describe_tasks(self, cluster, tasks):
        return {"tasks": [t for t in self.tasks if t["taskArn"] in tasks]}

    def run_task(self, **asked):
        if self.refuse:
            raise self.refuse
        token = asked["clientToken"]
        # A refusal is remembered under its token like anything else.
        if self.fail or "failures" in self.tokens.get(token, {}):
            return self.tokens.setdefault(token, {"tasks": [], "failures": self.fail})
        if token not in self.tokens:
            self.runs.append(asked)
            self.tokens[token] = task(f"new{len(self.runs)}", "PROVISIONING", age=0)
            self.tasks.append(self.tokens[token])
        return {"tasks": [self.tokens[token]]}


class Ec2:
    public = "203.0.113.9"

    def describe_network_interfaces(self, NetworkInterfaceIds):
        association = {"Association": {"PublicIp": self.public}} if self.public else {}
        return {"NetworkInterfaces": [{"NetworkInterfaceId": NetworkInterfaceIds[0], **association}]}


class Secrets:
    reads = 0

    def __init__(self, **held):
        self.held = {"secret": KEY, **held}

    def get_secret_value(self, SecretId):
        self.reads += 1
        return {"SecretString": self.held[SecretId]}


def event(body={"v": 1, "wake": True}, key=KEY, method="POST"):
    return {"requestContext": {"http": {"method": method}}, "headers": {"authorization": f"Bearer {key}"},
            "body": body if isinstance(body, str) else json.dumps(body)}


class Wake(unittest.TestCase):
    def setUp(self):
        self.secrets = Secrets()

    def waker(self, ecs, ec2=None, **settings):
        return wake.Waker(ecs, ec2 or Ec2(), self.secrets, {**SETTINGS, **settings}, clock=lambda: NOW,
                          probe=lambda host, port: None)

    def ask(self, waker, *args, **options):
        with contextlib.redirect_stdout(io.StringIO()) as self.said:
            reply = waker(event(*args, **options))
        self.assertEqual(reply["headers"]["content-type"], "application/json")
        body = json.loads(reply["body"])
        self.assertEqual(body.pop("v"), 1)
        return reply["statusCode"], body

    def test_a_stopped_world_is_started_once_and_then_reported_until_ready(self):
        ecs = Ecs(gone("old", age=7200))
        waker = self.waker(ecs)
        starting = (200, {"state": "starting", "retry": 5})
        self.assertEqual(self.ask(waker, {"v": 1, "wake": False}), (200, {"state": "asleep"}))
        self.assertEqual(ecs.runs, [])
        self.assertEqual(self.ask(waker), starting)
        run, = ecs.runs
        self.assertEqual({**run, "clientToken": len(run["clientToken"])}, {
            "cluster": "c", "taskDefinition": "world-family", "launchType": "FARGATE", "platformVersion": "1.4.0",
            "count": 1, "clientToken": 64, "startedBy": "wake", "enableExecuteCommand": True,
            # The stack's tags go on the task, so what it costs is billed to the project.
            "propagateTags": "TASK_DEFINITION",
            "networkConfiguration": {"awsvpcConfiguration": {
                "subnets": ["subnet-a", "subnet-b"], "securityGroups": ["sg-1"], "assignPublicIp": "ENABLED"}}})

        new = ecs.tasks[-1]
        for last, health in (("PENDING", "UNKNOWN"), ("RUNNING", "UNKNOWN"), ("RUNNING", "UNHEALTHY")):
            new["lastStatus"], new["containers"][1]["healthStatus"] = last, health
            self.assertEqual(self.ask(waker), starting)
        new["containers"][1]["healthStatus"] = "HEALTHY"
        ready = (200, {"state": "ready", "host": "203.0.113.9", "port": 47600})
        self.assertEqual([self.ask(waker), self.ask(waker, {"v": 1, "wake": False})], [ready, ready])
        self.assertEqual((len(ecs.runs), self.secrets.reads), (1, 1))

    def test_two_callers_at_once_start_one_task(self):
        ecs = Ecs(gone("old"))
        first, second = self.waker(ecs), self.waker(ecs)
        self.ask(first)
        ecs.tasks, started = ecs.tasks[:-1], ecs.tasks[-1]
        self.assertEqual(self.ask(second), (200, {"state": "starting", "retry": 5}))
        ecs.tasks.append(started)
        self.assertEqual(len(ecs.runs), 1)
        ecs.tasks.remove(started)
        ecs.refuse = Conflict()
        self.assertEqual(self.ask(second), (200, {"state": "starting", "retry": 5}))

    def test_the_token_changes_with_the_history_the_time_and_after_a_refusal(self):
        now = [NOW]

        def token(newest="old", refusals=()):
            ecs = Ecs(gone(newest))
            waker = self.waker(ecs)
            waker.clock = lambda: now[0]
            self.ask(waker)
            return ecs.runs[0]["clientToken"]

        first = token()
        self.assertEqual(token(), first)
        self.assertNotEqual(token("other"), first)
        now[0] += 600
        self.assertNotEqual(token(), first)

        ecs = Ecs(gone("old"))
        waker = self.waker(ecs)
        ecs.fail = [{"reason": "Capacity is unavailable"}]
        self.assertEqual(self.ask(waker)[0], 503)
        ecs.fail = []
        # There is room again, and the next wake is not told otherwise for ten minutes.
        self.assertEqual((self.ask(waker)[0], len(ecs.runs)), (200, 1))

    def test_a_world_that_is_stopping_is_waited_for_before_another_starts(self):
        for last in ("RUNNING", "DEACTIVATING", "STOPPING"):
            ecs = Ecs(task("old", last, "STOPPED", health="HEALTHY"))
            self.assertEqual((self.ask(self.waker(ecs)), ecs.runs), ((200, {"state": "starting", "retry": 5}), []), last)
            self.assertEqual(self.ask(self.waker(ecs), {"v": 1, "wake": False}), (200, {"state": "asleep"}), last)
        for finished in (task("old", "DEPROVISIONING", "STOPPED", code=0), gone("old", stopped=5)):
            ecs = Ecs(finished)
            self.ask(self.waker(ecs))
            self.assertEqual(len(ecs.runs), 1)

    def test_a_task_that_stopped_while_starting_is_reported_then_tried_again(self):
        failures = {"never pulled": gone("t", stopped=5, ran=None, code=None, stopCode="TaskFailedToStart"),
                    "exited at once": gone("t", stopped=5, ran=20, code=1),
                    "still being cleared up": task("t", "DEPROVISIONING", "STOPPED", code=1),
                    "gave up after a long start": gone("t", stopped=5, ran=400, code=app.UNUSABLE)}
        for why, record in failures.items():
            ecs = Ecs(record)
            status, body = self.ask(self.waker(ecs))
            self.assertEqual((status, body["state"], body["retry"], ecs.runs), (503, "failed", 30, []), why)
            self.assertLessEqual(len(body["message"]), 200)
        for why, record in {"long ago": gone("t", stopped=31, ran=20, code=1), "slept": gone("t", stopped=5, ran=20),
                            "crashed after a long game": gone("t", stopped=5, ran=900, code=137)}.items():
            ecs = Ecs(record)
            self.assertEqual((self.ask(self.waker(ecs))[1]["state"], len(ecs.runs)), ("starting", 1), why)

    def test_starts_are_refused_past_the_hourly_cap(self):
        ecs = Ecs(gone("a", age=3000), gone("b", age=2000), gone("c", age=1000), gone("d", age=3700))
        status, body = self.ask(self.waker(ecs))
        self.assertEqual((status, body), (429, {"state": "failed", "retry": 601,
                                                "message": "The world has been started too often; try again in 11 minutes"}))
        self.assertEqual(self.ask(self.waker(ecs, STARTS_PER_HOUR="0"))[0], 429)
        self.assertEqual(ecs.runs, [])
        self.assertEqual(self.ask(self.waker(ecs, STARTS_PER_HOUR="4"))[0], 200)
        # A world already up is still reported.
        ecs.tasks[-1].update(lastStatus="RUNNING")
        ecs.tasks[-1]["containers"][1]["healthStatus"] = "HEALTHY"
        self.assertEqual(self.ask(self.waker(ecs, STARTS_PER_HOUR="0"))[1]["state"], "ready")

    def test_bad_requests_and_aws_trouble_are_answered_in_the_contracts_shape(self):
        ecs = Ecs()
        waker = self.waker(ecs)
        cases = [({"key": "x" * 48}, 401), ({"key": ""}, 401), ({"method": "GET"}, 501), ({"body": "nonsense"}, 501),
                 ({"body": "[]"}, 501), ({"body": {"v": 2, "wake": True}}, 501)]
        for options, expected in cases:
            status, body = self.ask(waker, **options)
            self.assertEqual((status, body["state"], sorted(body)), (expected, "failed", ["message", "state"]), options)
        self.assertEqual(self.ask(waker, {"v": 1, "wake": "yes", "new": 1}), (200, {"state": "asleep"}))
        self.assertEqual(ecs.runs, [])

        ecs.fail = [{"reason": "Capacity is unavailable"}]
        self.assertEqual((self.ask(waker)[0], ecs.runs), (503, []))
        ecs.fail, ecs.refuse = [], RuntimeError("arn:aws:secret-detail")
        status, body = self.ask(waker)
        self.assertEqual((status, body["state"], "arn" in body["message"]), (500, "failed", False))
        ecs.refuse = None
        unaddressed = Ec2()
        unaddressed.public = None
        ecs.tasks = [task("t", health="HEALTHY")]
        self.assertEqual(self.ask(self.waker(ecs, unaddressed))[0], 500)
        self.assertNotIn(KEY, self.said.getvalue())


CODE = "ABCD2345WXYZ"
DOMAIN = {"DOMAIN": "play.example.com", "CODE_SECRET": "code"}
APPS = "<TEAM_ID>.com.example.opentown, <TEAM_ID>.com.example.other"
ASSOCIATION = "/.well-known/apple-app-site-association"


def visit(path, method="GET", by_domain=True, key=KEY):
    asked = event(key=key, method=method)
    asked["rawPath"] = path
    if by_domain:
        asked["headers"]["x-opentown-domain"] = "1"
    return asked


class Domain(unittest.TestCase):
    def waker(self, probe=lambda host, port: None, ecs=None, **settings):
        self.secrets = Secrets(code=CODE)
        self.ecs = ecs or Ecs(task("t", health="HEALTHY"))
        return wake.Waker(self.ecs, Ec2(), self.secrets, {**SETTINGS, **DOMAIN, **settings}, clock=lambda: NOW, probe=probe)

    def ask(self, waker, *args, **options):
        with contextlib.redirect_stdout(io.StringIO()):
            reply = waker(visit(*args, **options))
        return reply["statusCode"], reply["headers"], reply["body"]

    def test_the_join_code_however_typed_and_the_wake_key_both_wake_and_nothing_else_does(self):
        waker = self.waker()
        for given in (KEY, CODE, "ABCD-2345-WXYZ", "abcd 2345-wxyz"):
            for path, by_domain in (("/w", True), ("/", False)):
                status, _, body = self.ask(waker, path, "POST", by_domain, given)
                self.assertEqual((status, json.loads(body)["state"]), (200, "ready"), (given, path))
        self.assertEqual(self.secrets.reads, 2)
        for wrong in ("", "ABCD-2345-WXY2", CODE[:-1], CODE + "A", KEY.upper(), "Bearer " + CODE):
            self.assertEqual(self.ask(waker, "/w", "POST", key=wrong)[0], 401, wrong)
        # A code that is no code is nobody's credential, the empty one included.
        unusable = self.waker(CODE_SECRET="secret")
        for given, expected in (("", 401), (CODE, 401), (KEY, 200)):
            self.assertEqual(self.ask(unusable, "/w", "POST", key=given)[0], expected, given)
        without = self.waker(CODE_SECRET="")
        self.assertEqual((self.ask(without, "/w", "POST", key=CODE)[0], self.secrets.reads), (401, 1))

    def test_the_domain_serves_the_wake_path_the_landing_page_and_nothing_else(self):
        waker = self.waker(APPLE_APP_IDS=APPS)
        bad = [("GET", "/"), ("POST", "/"), ("GET", "/w"), ("PUT", "/w"), ("POST", "/w/"), ("GET", "/j"), ("GET", "/j/"),
               ("POST", "/j/ABCD-2345-WXYZ"), ("GET", "/j/ABCD-2345-WXY"),
               ("GET", "/j/ABCD-2345-WXYZA"), ("GET", "/j/ABCD-2345-WXY0"), ("GET", "/j/ABCD-2345-WXYI"),
               ("GET", "/j/ABCD-2345-WXYZ/"), ("GET", "/j/%3Cscript%3E"), ("GET", "/j/ABCD%0A2345WXYZ"),
               ("POST", ASSOCIATION), ("GET", "/favicon.ico")]
        for method, path in bad:
            status, headers, body = self.ask(waker, path, method)
            self.assertEqual((status, body, headers["referrer-policy"], headers["cache-control"],
                              headers["x-content-type-options"], "default-src 'none'" in headers["content-security-policy"]),
                             (404, "Not found", "no-referrer", "no-store", "nosniff", True), (method, path))
        # No credential is needed, checked or read for a page, and no task is looked at.
        self.assertEqual((self.ask(waker, "/j/abcd%202345wxyz", key="")[0], self.secrets.reads, self.ecs.runs), (200, 0, []))
        # The function URL answers every path as it always has, and so does the domain's header without a domain.
        for path, by_domain, settings in (("/j/x", False, {}), ("/anything", False, {}), ("/j/x", True, {"DOMAIN": ""})):
            status, _, body = self.ask(self.waker(**settings), path, "POST", by_domain)
            self.assertEqual((status, json.loads(body)["state"]), (200, "ready"), path)

    def test_the_landing_page_hands_off_to_the_app_under_a_policy_that_allows_only_itself(self):
        status, headers, body = self.ask(self.waker(), "/j/abcd2345-WXYZ")
        # A previewer asking only for the headers gets the same ones, and nothing after them.
        self.assertEqual(self.ask(self.waker(), "/j/abcd2345-WXYZ", "HEAD"), (status, headers, ""))
        self.assertEqual((status, headers["content-type"]), (200, "text/html; charset=utf-8"))
        self.assertIn('data-link="opentown://play.example.com/j/ABCD-2345-WXYZ"', body)
        self.assertIn("location.hash", body)
        self.assertIn("Paste a link", body)
        inline = {tag: re.findall(f"<{tag}>(.*?)</{tag}>", body, re.DOTALL) for tag in ("script", "style")}
        for tag, (content,) in inline.items():
            digest = base64.b64encode(hashlib.sha256(content.encode()).digest()).decode()
            self.assertIn(f"{tag}-src 'sha256-{digest}'", headers["content-security-policy"])
        self.assertNotIn("http", body)
        escaped = self.ask(self.waker(DOMAIN='x"><img>'), "/j/ABCD-2345-WXYZ")[2]
        self.assertNotIn("<img>", escaped)

    def test_the_association_file_names_the_apps_and_is_absent_without_any(self):
        status, headers, body = self.ask(self.waker(APPLE_APP_IDS=APPS), ASSOCIATION)
        self.assertEqual((status, headers["content-type"], json.loads(body)), (200, "application/json", {"applinks": {
            "details": [{"appIDs": ["<TEAM_ID>.com.example.opentown", "<TEAM_ID>.com.example.other"],
                         "components": [{"/": "/j/*"}]}]}}))
        for none in ("", " , "):
            self.assertEqual(self.ask(self.waker(APPLE_APP_IDS=none), ASSOCIATION)[0], 404, repr(none))

    def test_ready_carries_the_fingerprint_when_it_can_be_read(self):
        asked = []
        for pin, extra in (("ab" * 32, {"fp": "ab" * 32}), (None, {})):
            def probe(host, port, pin=pin):
                asked.append((host, port))
                return pin

            for path, by_domain in (("/w", True), ("/", False)):
                body = json.loads(self.ask(self.waker(probe), path, "POST", by_domain)[2])
                self.assertEqual(body, {"v": 1, "state": "ready", "host": "203.0.113.9", "port": 47600, **extra})
        self.assertEqual(set(asked), {("203.0.113.9", 47600)})
        # Nothing listening, which is also what a narrow PlayerCidr looks like.
        with socket.socket() as closed:
            closed.bind(("127.0.0.1", 0))
            self.assertIsNone(wake.fingerprint("127.0.0.1", closed.getsockname()[1]))


class Requests(unittest.TestCase):
    def test_each_request_is_logged_without_anything_secret(self):
        import contextlib
        import io

        def event(method, path, domain):
            headers = {"authorization": "Bearer KEY-NOBODY-SHOULD-SEE"}
            if domain:
                headers[wake.VIA_DOMAIN] = "1"
            return {"requestContext": {"http": {"method": method}}, "rawPath": path, "headers": headers, "body": "BODY-TOO"}

        before, said = wake._waker, io.StringIO()
        wake._waker = lambda asked: {"statusCode": 404 if asked["rawPath"] == "/.env" else 200}
        try:
            with contextlib.redirect_stdout(said):
                for asked in (event("POST", "/w", True), event("GET", "/j/ABCD-EFGH-JKLM", True), event("GET", "/.env", False)):
                    wake.handler(asked, None)
        finally:
            wake._waker = before
        self.assertEqual([json.loads(line) for line in said.getvalue().splitlines()], [
            {"event": "request", "method": "POST", "path": "w", "direct": False, "status": 200},
            {"event": "request", "method": "GET", "path": "j", "direct": False, "status": 200},
            {"event": "request", "method": "GET", "path": ".env", "direct": True, "status": 404},
        ])


class Template(unittest.TestCase):
    def test_the_template_carries_this_function_and_can_still_be_deployed_directly(self):
        with open(os.path.join(ECS_FILES, "stack.yaml"), encoding="utf-8") as file:
            template = file.read()
        with open(os.path.join(ECS_FILES, "wake.py"), encoding="utf-8") as file:
            source = file.read()
        lines = template.split("        ZipFile: |\n")[1].split("\n")
        end = next(i for i, line in enumerate(lines) if line and not line.startswith(" " * 10))
        self.assertEqual("\n".join(line[10:] for line in lines[:end]).strip(), source.strip())
        # CloudFormation's limit for a template sent without a bucket.
        self.assertLessEqual(len(template.encode()), 51200)
        self.assertIn("Command: [CMD, vworld, health, --ready]", template)

    def test_the_edge_filter_passes_what_the_function_serves_and_nothing_else(self):
        import re
        import shutil
        import subprocess

        with open(os.path.join(ECS_FILES, "stack.yaml"), encoding="utf-8") as file:
            template = file.read()
        code = re.search(r"^      FunctionCode: '(.*)'$", template, re.M).group(1)
        # The filter and the function must agree on the paths, and the pattern must reach CloudFront unescaped.
        self.assertIn(f'u=="{wake.ASSOCIATION}"', code)
        self.assertIn(r"/^\/j\/[\w%-]{12,40}$/", code)
        self.assertIn("FunctionARN: !GetAtt Filter.FunctionMetadata.FunctionARN", template)
        if not shutil.which("node"):
            self.skipTest("node is not installed: the filter's code was not run")
        cases = [
            ("POST", "/w", True), ("GET", wake.ASSOCIATION, True), ("HEAD", wake.ASSOCIATION, True),
            ("GET", "/j/ABCD-EFGH-JKLM", True), ("HEAD", "/j/ABCD-EFGH-JKLM", True), ("GET", "/j/abcd%2Defgh%2Djklm", True),
            ("GET", "/w", False), ("POST", "/w/", False), ("PUT", "/w", False), ("POST", "/j/ABCD-EFGH-JKLM", False),
            ("GET", "/", False), ("GET", "/.env", False), ("GET", "/wp-login.php", False), ("GET", "/j/", False),
            ("GET", "/j/SHORT", False), ("GET", "/j/ABCD-EFGH-JKLM/more", False), ("GET", "/j/" + "A" * 41, False),
            ("GET", "/.well-known/security.txt", False), ("DELETE", wake.ASSOCIATION, False),
        ]
        script = code + ";console.log(JSON.stringify(" + json.dumps([[m, u] for m, u, _ in cases]) + \
            ".map(function(c){var r={method:c[0],uri:c[1]};var out=handler({request:r});return out===r?true:out.statusCode})))"
        said = json.loads(subprocess.run(["node", "-e", script], capture_output=True, text=True, check=True, timeout=30).stdout)
        self.assertEqual(said, [True if passes else 404 for _, _, passes in cases])
        # And every one it passes is something the function itself answers by the domain.
        waker = wake.Waker(None, None, None, {"DOMAIN": "play.example.com", "APPLE_APP_IDS": "TEAM.app"})
        for method, path, passes in cases:
            if passes and method != "POST":
                self.assertEqual(waker.web(method, path)["statusCode"], 200, path)

    def part(self, start, end):
        with open(os.path.join(ECS_FILES, "stack.yaml"), encoding="utf-8") as file:
            return file.read().split(start)[1].split(end)[0]

    def test_the_function_is_given_every_setting_it_reads_and_allowed_every_call_it_makes(self):
        with open(os.path.join(ECS_FILES, "wake.py"), encoding="utf-8") as file:
            source = file.read()
        read = set(re.findall(r'(?:settings\[|settings\.get\(|self\.secret\()"([A-Z_]+)"', source))
        given = set(re.findall(r"^          ([A-Z_]+):", self.part("\n      Environment:\n        Variables:\n", "\n      # A copy"), re.M))
        self.assertEqual(sorted(given), sorted(read))

        services = {"ecs": "ecs", "ec2": "ec2", "secrets": "secretsmanager"}
        calls = {f"{services[client]}:{''.join(w.title() for w in call.split('_'))}"
                 for client, call in re.findall(r"self\.(ecs|ec2|secrets)\.(\w+)\(", source)}
        role = self.part("\n  WakeRole:\n", "\n  WakeFunction:\n").split("      Policies:\n")[1]
        allowed = {action for found in re.findall(r'Action: (\[[^\]]*\]|"[^"]+")', role) for action in re.findall(r'"([^"]+)"', found)}
        # Passing the task's roles goes with running it; the function's own log is Lambda's.
        self.assertEqual(sorted(allowed), sorted(calls | {"iam:PassRole", "logs:CreateLogStream", "logs:PutLogEvents",
                                                           # Starting a task with tags on it is also tagging it.
                                                           "ecs:TagResource"}))

    def test_parameters_that_could_not_work_are_refused_before_anything_is_made(self):
        def pattern(name):
            line = self.part(f"\n  {name}: {{", "\n")
            return re.compile(re.search(r'AllowedPattern: "((?:[^"\\]|\\.)*)"', line)[1].replace("\\\\", "\\"))

        cases = {
            "Image": (["123456789012.dkr.ecr.us-east-1.amazonaws.com/opentown-vworld:1", "ghcr.io/a/b@sha256:" + "0" * 64],
                      ["opentown-vworld:1", "123456789012.dkr.ecr.us-east-1.amazonaws.com/opentown-vworld", "a.io/b:1 x"]),
            "PlayerCidr": (["0.0.0.0/0", "203.0.113.7/32"], ["203.0.113.7", "203.0.113.0/33", "my address"]),
            "ExistingFileSystemId": (["", "fs-0123abcd"], ["fsap-0123", "0123abcd"]),
        }
        for name, (good, bad) in cases.items():
            matches = pattern(name)
            self.assertEqual([v for v in good if not matches.search(v)] + [v for v in bad if matches.search(v)], [], name)

        # What Fargate offers: https://docs.aws.amazon.com/AmazonECS/latest/developerguide/fargate-tasks-services.html
        offered = {"512": range(1024, 4097, 1024), "1024": range(2048, 8193, 1024), "2048": range(4096, 16385, 1024),
                   "4096": range(8192, 30721, 1024)}
        rules = self.part("\nRules:\n", "\nConditions:\n")
        found = {cpu: re.findall(r'"(\d+)"', values) for cpu, values in
                 re.findall(r'!Ref Cpu, "(\d+)"\]\n    Assertions: \[\{ Assert: !Contains \[\[([^\]]*)\]', rules)}
        self.assertEqual(found, {cpu: [str(v) for v in values] for cpu, values in offered.items()})
        self.assertIn(f"AllowedValues: [{', '.join(chr(34) + c + chr(34) for c in offered)}]".replace(", ", ","),
                      self.part("\n  Cpu: {", "\n"))
        for needs in ('!Ref CopyBackupsToS3, "true"], AssertDescription: RestoreFromS3', "AssertDescription: AppleAppIds needs"):
            self.assertIn(needs, rules)

    def test_a_kept_disk_can_be_used_and_a_failed_first_deploy_leaves_none(self):
        resources = self.part("\nResources:\n", "\nOutputs:\n")
        # Everything that names the disk goes through the choice between a new one and the one given.
        self.assertEqual(len(re.findall(r"!Ref Storage\b", resources)), resources.count("!If [NewStorage, !Ref Storage, !Ref ExistingFileSystemId]"))
        self.assertEqual((resources.count("!Ref ExistingFileSystemId]"), resources.count("!GetAtt Storage.Arn"),
                          resources.count("DeletionPolicy: RetainExceptOnCreate")), (4, 1, 2))
        self.assertIn("Storage:\n    Type: AWS::EFS::FileSystem\n    Condition: NewStorage", resources)
        self.assertIn("{ Name: VWORLD_IDLE_MAX_HOURS, Value: !Ref MaxAwakeHours }", resources)


if __name__ == "__main__":
    unittest.main()
