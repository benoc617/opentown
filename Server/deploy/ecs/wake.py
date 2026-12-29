"""The wake URL of an on-demand world (docs/vworld.md, "Wake contract"). stack.yaml holds a copy of this file."""
import base64
import hashlib
import hmac
import json
import os
import time

POLL = 5
# How long a failed start is reported before another wake tries again.
FAILED_FOR = 30
# A task that stops sooner than this never got going.
STARTUP = 180
STOPPED = ("DEPROVISIONING", "STOPPED", "DELETED")
STOPPING = ("DEACTIVATING", "STOPPING")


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
    return short and world(task).get("exitCode") != 0


class Waker:
    def __init__(self, ecs, ec2, secrets, settings, clock=time.time):
        self.ecs, self.ec2, self.secrets = ecs, ec2, secrets
        self.settings, self.clock = settings, clock
        self.key = None

    def __call__(self, event):
        try:
            status, body = self.respond(event)
        except Exception as problem:  # the caller is always owed an answer in the contract's shape
            print(json.dumps({"event": "wake_error", "error": repr(problem)[:500]}))
            status, body = failed(500, "The world could not be woken; try again in a minute", retry=30)
        return {"statusCode": status, "headers": {"content-type": "application/json", "cache-control": "no-store"},
                "body": json.dumps(body)}

    def respond(self, event):
        if self.key is None:
            self.key = self.secrets.get_secret_value(SecretId=self.settings["KEY_SECRET"])["SecretString"]
        given = (event.get("headers") or {}).get("authorization", "")
        if not hmac.compare_digest(given.encode(), f"Bearer {self.key}".encode()):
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
        return answer(200, "ready", host=address, port=int(self.settings["PLAY_PORT"]))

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
        token = hashlib.sha256(f"{newest['taskArn'] if newest else ''}|{int(now // 600)}".encode()).hexdigest()
        try:
            reply = self.ecs.run_task(
                cluster=self.settings["CLUSTER"], taskDefinition=self.settings["FAMILY"], launchType="FARGATE",
                platformVersion="1.4.0", count=1, clientToken=token, startedBy="wake", enableExecuteCommand=True,
                networkConfiguration={"awsvpcConfiguration": {
                    "subnets": self.settings["SUBNETS"].split(","), "securityGroups": [self.settings["SECURITY_GROUP"]],
                    "assignPublicIp": "ENABLED"}})
        except Exception as problem:
            if getattr(problem, "response", {}).get("Error", {}).get("Code") == "ConflictException":
                return starting()
            raise
        if not reply.get("tasks"):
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
    return _waker(event)
