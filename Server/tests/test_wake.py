"""The wake function (deploy/ecs/wake.py) against stand-ins for ECS, EC2 and Secrets Manager."""
import contextlib
import datetime
import importlib.util
import io
import json
import os
import unittest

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
        if self.fail:
            return {"tasks": [], "failures": self.fail}
        token = asked["clientToken"]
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

    def get_secret_value(self, SecretId):
        self.reads += 1
        return {"SecretString": KEY}


def event(body={"v": 1, "wake": True}, key=KEY, method="POST"):
    return {"requestContext": {"http": {"method": method}}, "headers": {"authorization": f"Bearer {key}"},
            "body": body if isinstance(body, str) else json.dumps(body)}


class Wake(unittest.TestCase):
    def setUp(self):
        self.secrets = Secrets()

    def waker(self, ecs, ec2=None, **settings):
        return wake.Waker(ecs, ec2 or Ec2(), self.secrets, {**SETTINGS, **settings}, clock=lambda: NOW)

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
                    "still being cleared up": task("t", "DEPROVISIONING", "STOPPED", code=1)}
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


if __name__ == "__main__":
    unittest.main()
