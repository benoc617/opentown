# OpenTown vworld: runbook

How to run a world server, from nothing to a running world. For what it is and why, see
`docs/vworld.md`.

Run commands from the repository's root unless a step says otherwise. Replace the words in capitals.

**Read this first.** The real game needs Unity's Linux Dedicated Server build (section 2). Without it a
deployment runs the **stand-in** game: invites, the management pages, backups and the infrastructure work,
but there is no town to play in.

| Mark | Meaning |
|---|---|
| **[verified]** | Run and seen to work: on a Mac with Docker, or where it says so on AWS |
| **[unverified]** | Written and checked by the tests or linting at most. Expect to fix something |
| **[owner]** | Needs your licence, sign-in, approval or money |

**What has run on AWS** (2026-12-29 and 30, us-east-1): the on-demand stack with a domain, on ARM64
Fargate, with the real game. It was created, torn down and created again; the certificate, distribution and
records took under 8 minutes; a cold start took 48 to 53 seconds; the world stopped when empty and stayed
stopped; `ecs execute-command` worked with the read-only root; two iPads claimed the world, asked to join
and were approved with real Game Center sign-ins. **Never run there:** always-on mode, restore, the S3
copies, join-code rotation, the alarms of section 4, and everything on EKS. The server and template have
changed since (backups on sleep, the awake ceiling, `ExistingFileSystemId`, parameter rules, the wake
function's failure reports): those are tested with the tests' stand-ins and `cfn-lint` only.

| Placeholder | Example |
|---|---|
| `ACCOUNT_ID` | Your 12-digit AWS account number |
| `REGION` | `us-east-1` |
| `VERSION` | Your own label for an image, such as `2027-01-15-1` (a date and a count). Never reuse one |

## What only you can do

- Install Unity's **Linux Dedicated Server Build Support** and build the server program.
- Sign in to AWS and accept what it costs (`docs/vworld.md`, section 9: roughly $100 a month always on
  ECS, a few dollars on demand).
- Choose a domain, if you want one, and point it at the server.
- Set up Game Center on Apple's side (section 6).
- Make the Cognito user pool and certificate, if you want the pages behind a load balancer.

## 1. Try it on your own machine

Needs Docker. The tests run as part of the image build. **[verified]**

```bash
docker compose -f Server/compose.yaml up -d --build
```

Check that it is ready (after a few seconds):

```bash
curl http://127.0.0.1:8080/readyz
```

Read the admin token:

```bash
docker compose -f Server/compose.yaml exec world cat /data/admin.token
```

Open <http://localhost:47802>, sign in with it, and make an invite on the **Invites** page. Copy the
link, then join as a test player (needs Python 3.9 or later):

```bash
cd Server && python3 -m vworld.probe 'INVITE_LINK'
```

The last line should say the world is sending state. Remove the test member on the **Players** page.

Stop it (the world stays in its volume):

```bash
docker compose -f Server/compose.yaml down
```

Without Docker, and with a build of the game for this machine (**[verified]** on a Mac). `GAME` must be an
absolute path, since `make -C Server` works from `Server/`:

```bash
make -C Server run-local GAME="$PWD/Builds/Mac/OpenTown.app/Contents/MacOS/OpenTown"
```

To run the server's tests: `make -C Server test` runs each test in a process of its own, as many at once
as the machine has processors, up to 8 (`TEST_JOBS=N` to change that), and `make -C Server test-serial`
runs them one after another. A test still going after 60 seconds prints where it is and fails the run.
The image build runs them one at a time; on a large builder, `--build-arg TEST_JOBS=8` is quicker.

## 2. Build the game server program

**[verified]** for ARM64 on an Apple Silicon Mac: the image ran the real game, hardened as in
`compose.yaml`, and the Mac build claimed the world over TLS and played in it. The x86-64 build is made
the same way but has **not been run**: under emulation on an ARM Mac its Mono runtime aborts at start,
which says nothing about a real x86-64 machine.

1. In Unity Hub: Installs → 6000.7.1f1 → Add modules → **Linux Dedicated Server Build Support**.
2. Close the Unity editor on this project.
3. Build for the machine the image will run on. ARM64 (AWS Graviton, cheaper on Fargate; Docker on an
   Apple Silicon Mac), which takes about four minutes:

```bash
unity build . --target StandaloneLinux64 --execute-method Builder.LinuxServerArm
```

   Or x86-64, about a minute:

```bash
unity build . --target StandaloneLinux64 --execute-method Builder.LinuxServer
```

`Server/gameserver/` then holds `OpenTownServer.arm64` or `OpenTownServer.x86_64`, `UnityPlayer.so`,
`OpenTownServer_Data/` and `GameAssembly.so` (ARM64) or `MonoBleedingEdge/` (x86-64). It is ignored by
git, and so is the large `…_BackUpThisFolder…` folder beside it, which the image leaves out. Clear the
folder before building for the other kind of machine.

4. Build the image for the same kind of machine (`PLATFORM=linux/amd64` for x86-64), and on AWS give
   the stack `Architecture=ARM64` to match:

```bash
make -C Server build-real PLATFORM=linux/arm64
```

It is tagged `opentown-vworld:unity` (or your `VERSION`), apart from the stand-in's `local`. Run it with
`run-real`; `make -C Server run` builds and runs the stand-in **[unverified]**:

```bash
make -C Server run-real PLATFORM=linux/arm64
```

Measured on the Mac: the container was ready 7 seconds after starting, and used about 300 MB of memory
and a fifth of one core with one player.

The server and the players' apps must be built from the same commit.

## 3. Push the image to ECR

**[owner]**; the ARM64 image has been pushed this way. `make -C Server ecr-commands ACCOUNT=ACCOUNT_ID REGION=REGION VERSION=VERSION`
prints these filled in; it runs nothing.

Create the repository (once):

```bash
aws ecr create-repository --repository-name opentown-vworld --region REGION --image-scanning-configuration scanOnPush=true --image-tag-mutability IMMUTABLE
```

Sign Docker in to it:

```bash
aws ecr get-login-password --region REGION | docker login --username AWS --password-stdin ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com
```

Build with the real game (needs step 2):

```bash
docker build --platform linux/arm64 --target unity -t ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION Server
```

Or with the stand-in, to try the infrastructure:

```bash
docker build --platform linux/arm64 -t ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION Server
```

For an x86-64 image use `linux/amd64` in either command, and `Architecture=X86_64` in section 4.

Push:

```bash
docker push ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

Then deploy with section 4 (ECS, recommended) or section 5 (EKS, if you already run a cluster).

## 4. Deploy on ECS (Fargate)

Always-on mode: all **[unverified]** and **[owner]**.

`Architecture` in every command must match the image (`ARM64` or `X86_64`). `GameCenterBundleIds` is your
game's bundle id (section 6); leave it out for a world without Game Center.

The stack makes the cluster, task, service, network load balancer, security groups, encrypted file
system, roles, log group and admin token. You supply a VPC and two **public** subnets in different
availability zones, and install the
[Session Manager plugin](https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager-working-with-install-plugin.html).

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides VpcId=VPC_ID PublicSubnetA=SUBNET_A PublicSubnetB=SUBNET_B Architecture=ARM64 GameCenterBundleIds=com.example.opentown Image=ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

Get the address players use, and the cluster's name:

```bash
aws cloudformation describe-stacks --region REGION --stack-name opentown-world --query "Stacks[0].Outputs" --output table
```

| Parameter | Use |
|---|---|
| `WorldName` | The name a new world is given |
| `GameCenterBundleIds=com.example.opentown` | Take Game Center sign-ins for that app (section 6) |
| `PlayerCidr=YOUR.IP/32` | Only let that range reach the game port |
| `CopyBackupsToS3=true` | A second container copies backups to an encrypted bucket; `S3BackupDays` keeps them (section 9) |
| `ReadOnlyRoot=false` | If `execute-command` will not start a session |
| `Cpu`, `Memory`, `LogDays`, `DesiredCount` | Size (only pairs Fargate offers, from 512 CPU units), log retention, 0 to pause |
| `ExistingFileSystemId=fs-...` | Use a world's disk kept from an earlier stack (section 9) |

A DNS name of your own (a CNAME to the load balancer's) is kinder to type, and it survives a rebuild
of the stack. To put it in invite links, change `VWORLD_PUBLIC_ADDRESS` in the template.

### Open the management pages (recommended way)

Nothing is exposed: the port is forwarded through Session Manager, and IAM decides who may.

Find the task:

```bash
aws ecs list-tasks --region REGION --cluster CLUSTER
```

Get the container's runtime id:

```bash
aws ecs describe-tasks --region REGION --cluster CLUSTER --tasks TASK_ID --query "tasks[0].containers[?name=='world'].runtimeId" --output text
```

Forward the port (leave this running):

```bash
aws ssm start-session --region REGION --target ecs:CLUSTER_TASK_ID_RUNTIME_ID --document-name AWS-StartPortForwardingSession --parameters '{"portNumber":["47802"],"localPortNumber":["47802"]}'
```

Read the admin token (the secret's ARN is the `AdminTokenSecret` output):

```bash
aws secretsmanager get-secret-value --region REGION --secret-id SECRET_ARN --query SecretString --output text
```

Open <http://localhost:47802>.

To run a command in the container instead:

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container world --interactive --command "vworld status"
```

### Or: behind a load balancer with sign-in

Always-on mode only. Use this only if admins cannot have AWS access. You need, first:

- an ACM certificate for a name such as `admin.play.example.com`;
- a Cognito user pool with a domain, and an app client **with a secret**, the authorization-code flow,
  scopes `openid email`, and the callback `https://admin.play.example.com/oauth2/idpresponse`;
- two subnets for the load balancer. An `internal` one (the default) needs subnets with a route to a
  NAT gateway, or it cannot reach Cognito.

Then update the stack from above with these parameters:

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Architecture=ARM64 GameCenterBundleIds=com.example.opentown AdminCertificateArn=CERT_ARN AdminDomain=admin.play.example.com "AdminSubnets=SUBNET_C,SUBNET_D" AdminCidr=YOUR_RANGE/24 VpcCidr=VPC_RANGE/16 CognitoUserPoolArn=POOL_ARN CognitoClientId=CLIENT_ID CognitoDomain=COGNITO_DOMAIN_PREFIX AdminUsers=you@example.com
```

Point the name at the `AdminBalancerName` output. You sign in to Cognito, then give the admin token.
`AdminScheme=internet-facing` is possible; `AdminCidr` still limits who can connect.

### On demand: stopped when empty, woken by the game

**[owner]**. Run on AWS as said at the top; a step marked **[unverified]** has not been. The design is
`docs/vworld.md`, section 10.

A cold start, from a wake to `ready`, took 48 to 53 seconds: Fargate finding room, pulling the image,
mounting EFS, and the game building its town until its first heartbeat. The game gives up after 5 minutes.

Use a new stack. (Changing `Mode` on a running one removes its load balancer and service, and every old
link stops working.)

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Mode=on-demand VpcId=VPC_ID PublicSubnetA=SUBNET_A PublicSubnetB=SUBNET_B Architecture=ARM64 GameCenterBundleIds=com.example.opentown Image=ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

If it fails on `ReservedConcurrentExecutions`, the account's Lambda concurrency limit is too low to
reserve any: ask AWS to raise the limit, or add `WakeConcurrency=0`. **0 removes the only cap on a flood
at the wake URL**, which needs no key to send, so use it only where the account's whole Lambda limit is
already tiny. Worst cost of a flood, per day (prices as recalled): about $1.35 with `WakeConcurrency=2`;
with 0, about $0.70 for each unit of the account's limit, so $7 at a limit of 10 and $700 at 1,000.

```bash
aws cloudformation describe-stacks --region REGION --stack-name opentown-world --query "Stacks[0].Outputs" --output table
```

| Parameter | Use |
|---|---|
| `IdleMinutes` (10) | Stop this long after the last player leaves |
| `IdleWakeMinutes` (5) | Stop this long after a wake nobody joins |
| `MaxAwakeHours` (12) | Stop this long after starting even with players, in case of a hang or miscount; 0 never |
| `StartsPerHour` (6) | Wakes refused past this; 0 turns waking off |
| `WakeConcurrency` (2) | Reserved concurrency of the wake function; 0 reserves none (see above) |
| `PlayerCidr` | Who may reach the play port. It does not limit the wake URL |

#### Wake it, and claim it

Read the wake key (its secret is the `WakeKeySecret` output):

```bash
WAKE_KEY="$(aws secretsmanager get-secret-value --region REGION --secret-id WAKE_KEY_SECRET --query SecretString --output text)"
```

Wake the world, and repeat until it says `ready`:

```bash
curl -sS -X POST -H "Authorization: Bearer $WAKE_KEY" -H "Content-Type: application/json" -d '{"v": 1, "wake": true}' WAKE_URL
```

With nobody playing it stops 5 minutes after it started, so have the next two commands ready, or deploy
with `IdleWakeMinutes=30` while setting up.

```bash
aws ecs list-tasks --region REGION --cluster CLUSTER
```

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container world --interactive --command "vworld claim"
```

Open that link in the game (section 6, "The first owner"). The link carries the wake URL and key, so it
works even if the world has gone back to sleep, and it stays good until used.

To check a ready world without the game, make an invite (`vworld invite Probe`), then from
`Server/`, with the `host` from `curl` and the fingerprint from the link:

```bash
python3 -m vworld.probe "opentown://HOST:47600/?fp=FINGERPRINT" --invite CODE
```

#### Short links on a domain

**[owner]**. The stack with a domain has run on AWS; a tapped link opening the game has not been tried. Without
this nothing changes: links, resources and commands are as above. The design is `docs/vworld.md`, section 10, "Short links".

You need:

- on-demand mode, with the stack in **us-east-1** (CloudFront takes certificates only from there; the
  template refuses elsewhere, so a stack in another region has to be rebuilt there, world and all);
- a Route 53 hosted zone for the name, with the domain's registrar pointing at its name servers, and no
  `A` or `AAAA` record already at the name;
- rights to make ACM certificates, CloudFront distributions, CloudFront functions and records in that zone;
- an image built from a version of the server that knows short links (sections 2 and 3). An older one
  goes on writing long links.

1. Find the zone's id (the part after `/hostedzone/`):

```bash
aws route53 list-hosted-zones-by-name --dns-name example.com --query "HostedZones[0].Id" --output text
```

2. Deploy, new or over an existing on-demand stack. `make -C Server domain-commands` prints this too. Leave
   out `AppleAppIds` if the game has no associated-domains entitlement.

```bash
aws cloudformation deploy --region us-east-1 --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Mode=on-demand VpcId=VPC_ID PublicSubnetA=SUBNET_A PublicSubnetB=SUBNET_B Architecture=ARM64 GameCenterBundleIds=com.example.opentown Image=ACCOUNT_ID.dkr.ecr.us-east-1.amazonaws.com/opentown-vworld:VERSION DomainName=play.example.com HostedZoneId=<HOSTED_ZONE_ID> "AppleAppIds=<TEAM_ID>.com.example.opentown"
```

The stack waits while ACM validates the certificate: CloudFormation puts a `CNAME` in the zone and ACM
looks it up in public DNS. That usually takes minutes, sometimes half an hour or more. It never finishes if
the registrar does not point at the zone, or a `CAA` record bars Amazon. CloudFront then takes several
minutes more.

A public domain is crawled and scanned from the day its certificate is issued. A small function at
CloudFront's edge (`Filter` in the template) lets through only what the wake function serves (`POST /w`,
`/j/<code>` and Apple's association file) and answers everything else 404 there, so junk never runs the wake
function or uses up its concurrency. A request shaped like a real one still goes on and is refused by the
function itself; its log has one `request` line for each. A new path served by the domain must be added to
both `wake.py` and the filter: a server test runs the filter's code against both lists.

3. If a task is running, stop it (below), so the next one gets the new settings. Get the outputs:

```bash
aws cloudformation describe-stacks --region us-east-1 --stack-name opentown-world --query "Stacks[0].Outputs" --output table
```

4. Check the association file: 200, `content-type: application/json`, your app ids, no redirect. Without
   `AppleAppIds` it is 404. Apple's devices fetch it through Apple's cache, so a change takes a while.

```bash
curl -i https://play.example.com/.well-known/apple-app-site-association
```

5. Read the join code (its secret is the `JoinCodeSecret` output):

```bash
JOIN_CODE="$(aws secretsmanager get-secret-value --region us-east-1 --secret-id JOIN_CODE_SECRET --query SecretString --output text)"
```

6. Wake by the domain, and repeat until `ready`. The answer should have `fp`; without it, check that
   `PlayerCidr` lets the function reach the play port.

```bash
curl -sS -X POST -H "Authorization: Bearer $JOIN_CODE" -H "Content-Type: application/json" -d '{"v": 1, "wake": true}' https://play.example.com/w
```

7. Get the links from the running task, as above: `vworld claim` for the owner's (both forms), `vworld
   world-link` for the one without an invite. Older builds of the game need `long_link`.

A long link issued before still works, and the claim link keeps its code.

**Rebuilding the stack** makes a new join code, so save the old one first (step 5) and put it into the new
stack's `JoinCodeSecret` with the second command below; short links then work again, given the same domain
and the same world (section 9, keeping the disk). Long links name the old function URL and are lost.

**To drop the domain**, deploy with `DomainName= AppleAppIds=`. Short links stop working, and the join code
is deleted.

#### Replace a leaked join code

**[unverified]**

Every short link changes; long links are unaffected. An unused claim link gets a new code.

Put a new code in the secret:

```bash
aws secretsmanager put-secret-value --region us-east-1 --secret-id JOIN_CODE_SECRET --secret-string "$(aws secretsmanager get-random-password --region us-east-1 --password-length 12 --exclude-lowercase --exclude-punctuation --exclude-characters IO01 --no-require-each-included-type --query RandomPassword --output text)"
```

To put a saved code back instead:

```bash
aws secretsmanager put-secret-value --region us-east-1 --secret-id JOIN_CODE_SECRET --secret-string SAVED_CODE
```

Then make the function start afresh and stop any running task, as for the wake key (below).

#### Pages, backups and upgrades

The pages and CLI need a running task: wake the world, then forward the port as above. Reading the
pages is not playing, so for longer work raise `IdleWakeMinutes` or join with the game.

A backup is made as the world goes to sleep if anything changed, as well as the daily one (section 8).
Restoring is in section 9. AWS Backup and the S3 copies are as in always-on mode; the copier runs only while
the world does, and copies once more as it stops.

To upgrade, deploy with the new `Image` (section 7's command). The next wake runs it. To apply it to a
world that is awake, stop its task; players are dropped and their next join wakes the new one:

```bash
aws ecs stop-task --region REGION --cluster CLUSTER --task TASK_ID
```

#### A budget and alarms

**[unverified]** **[owner]**. Made by hand: the template is too close to its size limit to hold them.
Replace `AMOUNT` (dollars a month), `YOU@EXAMPLE.COM`, and the names from the stack's outputs. All in the
stack's region.

A monthly budget that emails at 80% of the amount:

```bash
aws budgets create-budget --account-id ACCOUNT_ID --budget '{"BudgetName":"opentown","BudgetLimit":{"Amount":"AMOUNT","Unit":"USD"},"TimeUnit":"MONTHLY","BudgetType":"COST"}' --notifications-with-subscribers '[{"Notification":{"NotificationType":"ACTUAL","ComparisonOperator":"GREATER_THAN","Threshold":80},"Subscribers":[{"SubscriptionType":"EMAIL","Address":"YOU@EXAMPLE.COM"}]}]'
```

A topic for the alarms (it prints the `TOPIC_ARN`):

```bash
aws sns create-topic --region REGION --name opentown-alarms --query TopicArn --output text
```

Subscribe to it, then confirm from the email:

```bash
aws sns subscribe --region REGION --topic-arn TOPIC_ARN --protocol email --notification-endpoint YOU@EXAMPLE.COM
```

The wake function's name (`FUNCTION_NAME`; its log group is `/opentown/opentown-world-wake`, the stack's
name followed by `-wake`):

```bash
aws cloudformation describe-stack-resource --region REGION --stack-name opentown-world --logical-resource-id WakeFunction --query StackResourceDetail.PhysicalResourceId --output text
```

The wake function failing:

```bash
aws cloudwatch put-metric-alarm --region REGION --alarm-name opentown-wake-errors --namespace AWS/Lambda --metric-name Errors --dimensions Name=FunctionName,Value=FUNCTION_NAME --statistic Sum --period 300 --evaluation-periods 1 --threshold 1 --comparison-operator GreaterThanOrEqualToThreshold --treat-missing-data notBreaching --alarm-actions TOPIC_ARN
```

The wake function being throttled, which a flood does:

```bash
aws cloudwatch put-metric-alarm --region REGION --alarm-name opentown-wake-throttles --namespace AWS/Lambda --metric-name Throttles --dimensions Name=FunctionName,Value=FUNCTION_NAME --statistic Sum --period 300 --evaluation-periods 1 --threshold 1 --comparison-operator GreaterThanOrEqualToThreshold --treat-missing-data notBreaching --alarm-actions TOPIC_ARN
```

Counting running tasks needs Container Insights, which is billed as custom metrics:

```bash
aws ecs update-cluster-settings --region REGION --cluster CLUSTER --settings name=containerInsights,value=enabled
```

More than one task running, which should never happen:

```bash
aws cloudwatch put-metric-alarm --region REGION --alarm-name opentown-two-tasks --namespace ECS/ContainerInsights --metric-name TaskCount --dimensions Name=ClusterName,Value=CLUSTER --statistic Maximum --period 300 --evaluation-periods 1 --threshold 1 --comparison-operator GreaterThanThreshold --treat-missing-data notBreaching --alarm-actions TOPIC_ARN
```

Count the wake function's failures to start the world:

```bash
aws logs put-metric-filter --region REGION --log-group-name /opentown/opentown-world-wake --filter-name wake-failures --filter-pattern '{ ($.event = "start_failed") || ($.event = "run_task_failed") || ($.event = "wake_error") }' --metric-transformations metricName=WakeFailures,metricNamespace=OpenTown,metricValue=1,defaultValue=0
```

And alarm on them:

```bash
aws cloudwatch put-metric-alarm --region REGION --alarm-name opentown-wake-failures --namespace OpenTown --metric-name WakeFailures --statistic Sum --period 300 --evaluation-periods 1 --threshold 1 --comparison-operator GreaterThanOrEqualToThreshold --treat-missing-data notBreaching --alarm-actions TOPIC_ARN
```

#### Replace a leaked wake key

Every long link changes: send new ones. Short links are unaffected.

```bash
aws secretsmanager put-secret-value --region REGION --secret-id WAKE_KEY_SECRET --secret-string "$(openssl rand -hex 24)"
```

The function reads the key only when it starts afresh. Find its name:

```bash
aws cloudformation describe-stack-resource --region REGION --stack-name opentown-world --logical-resource-id WakeFunction --query StackResourceDetail.PhysicalResourceId --output text
```

Make it start afresh, then stop any running task as above:

```bash
aws lambda update-function-configuration --region REGION --function-name FUNCTION_NAME --description "key replaced"
```

#### Tear down

Stop any running task first (the cluster cannot be deleted while one runs), and turn waking off or
delete the stack at once so nobody starts another. Then follow section 14.

#### Checked so far

On AWS: as at the top of this file. **[verified]** on a Mac with the stand-in and fake AWS clients (`make -C
Server test`): stopping when empty and at the ceiling, the backup then, both forms of link, a game that
never gets going, and the wake function's answers, pages and reading of a certificate over loopback. The
template passes `cfn-lint`. Still only a deployment can show:

- that CloudFormation accepts the parameter rules, and `ExistingFileSystemId` mounts a kept disk;
- that a world that can't start is reported `failed` (the task's exit status reaching the function);
- that two wakes at once start one task;
- that EFS releases the world's lock soon enough after a crash;
- that the copier gets its last run;
- that a phone opens a tapped link.

## 5. Deploy on EKS

All **[unverified]** and **[owner]**.

You need a cluster with an x86 node with 2 CPUs and 4 GB free, the **AWS Load Balancer Controller**
and the **Amazon EBS CSI driver**. (EKS Auto Mode has its own names for both: change
`loadBalancerClass` in `service.yaml` and `provisioner` in `storageclass.yaml`.) The NetworkPolicy
does nothing unless the cluster enforces them.

Point `kubectl` at the cluster:

```bash
aws eks update-kubeconfig --name CLUSTER --region REGION
```

In `Server/deploy/eks/kustomization.yaml` set `newName` and `newTag` to your image; in
`configmap.yaml` set the world's name.

Create the namespace:

```bash
kubectl apply -f Server/deploy/eks/namespace.yaml
```

Create the admin token:

```bash
kubectl -n opentown create secret generic vworld-admin --from-literal=token="$(openssl rand -hex 32)"
```

Deploy:

```bash
kubectl apply -k Server/deploy/eks
```

Wait for the pod:

```bash
kubectl -n opentown rollout status statefulset/vworld --timeout=300s
```

Get the public address (`EXTERNAL-IP`; it takes a few minutes):

```bash
kubectl -n opentown get service vworld
```

Put it in `configmap.yaml` as `"public_address": "THAT-NAME:47600"`, apply again, and restart (the
server reads its settings only at start):

```bash
kubectl apply -k Server/deploy/eks
```

```bash
kubectl -n opentown rollout restart statefulset/vworld
```

**Management pages:** forward the port (leave this running), then open <http://localhost:47802>:

```bash
kubectl -n opentown port-forward vworld-0 47802:47802
```

Read the admin token:

```bash
kubectl -n opentown get secret vworld-admin -o jsonpath='{.data.token}' | base64 -d
```

**Commands** start with:

```bash
kubectl -n opentown exec vworld-0 -- vworld status
```

For the pages behind an ALB instead, set the `ui` settings in `docs/vworld.md` section 7 and add your
own Ingress; no manifest is provided.

## 6. Let players in

First link yourself as the owner, then run the world from the game menu. The pages and the command line
stay as the backup, and are the **only** place ownership is changed.

Others get in by **asking to join** (players with Game Center), which you approve, or with an **invite**.

### Apple's side

**[owner]**.

1. An app record in App Store Connect for the game's bundle id.
2. Game Center turned on for that app (and the capability in the build).
3. Each player's device signed in to Game Center.

### Tell the server the bundle id

It must be the one the game is built with (`OPENTOWN_BUNDLE_ID`). Without it Game Center sign-ins are
refused. Several are separated by commas. The **Overview** page says whether it is on.

| Where | Set |
|---|---|
| Docker | `VWORLD_GAME_CENTER_BUNDLE_IDS=com.example.opentown` before `docker compose ... up -d` |
| ECS **[verified]** | The stack parameter `GameCenterBundleIds=com.example.opentown` |
| EKS **[unverified]** | `"game_center": { "bundle_ids": ["com.example.opentown"] }` in `configmap.yaml`, then apply and restart |

The server must be able to reach `apple.com` hosts on TCP 443.

### The first owner

**[verified]** on AWS with an iPad and real Game Center.

1. Set the bundle id first (above): without it a device signed in to Game Center is refused, link or
   no link. Set `public_address` too (sections 4 and 5; `VWORLD_PUBLIC_ADDRESS`), or the link says
   `YOUR-SERVER-ADDRESS`, which you have to replace by hand.
2. Start the server.
3. Get the **claim link**, from any of:
   - the **Overview** page, which shows it while there is no owner;
   - `vworld claim`;
   - the file `claim.txt` in the data folder, for example
     `docker compose -f Server/compose.yaml exec world cat /data/claim.txt`.
4. On a device signed in to Game Center, open the game menu, choose **Paste a link** (with the link
   copied), then **Join**. You are now the owner, the link is gone, and this device holds a token.

Treat the link as a password: whoever uses it first owns the world.

From then on, manage from the game menu: let people in, homes, roles, kicks and bans, the world's
settings, backups and restarting the town (`docs/vworld.md`, section 7, has who may do what).

A device without Game Center can use the same link; it then comes back by token alone.

If you had already joined as an ordinary member, the link leaves you one: set your role to `owner` on
the **Players** page instead, then give your device a code (below).

### Another device, and lost ones

Game Center says who you are, but only a device holding this server's token can run the world. A device
that signs in with Game Center alone plays as you and is told to join with a device code.

To add a device:

- **From the pages** (**Players**, "New code for another device") or `vworld invite --for NAME`, for
  anyone, including an owner approved from the pages who has no token yet. The game itself has no way
  to ask for one.

On the new device, paste the link or enter the code as for any invite. Leave the world on the first
device before joining on the second. A member keeps up to 4 devices; a fifth drops the oldest.

| Want | Do |
|---|---|
| A lost or given-away device | **Players**, "Sign out all devices" or `vworld signout NAME`, then make codes for the ones you keep |
| A different Game Center account | **Unlink Game Center** or `vworld unlink NAME`, then a code on the new account |

A device code used with Game Center links that account only if the member has none. If a device's proof
can't be checked (Apple unreachable, wrong clock), a code sent with it still gets in, by token only.

### Everyone else

Asking to join and being approved is **[verified]** with two iPads. **Invite a friend** and the waiting room are **[unverified]** on devices. With Game Center, and while you are playing:

1. Open the game menu, choose **Invite a friend**, and send them the link.
2. They tap it. Their game says it is waiting for you to let them in.
3. You are told who is asking. Say yes.
4. They are in, without doing anything more.

If no owner or admin is playing, or nobody answers within 5 minutes, they are told to try again; the
request stays, and you can answer it from the game menu or the **Players** page. Once approved they get in
the next time they tap the link. To answer from the game your device needs this server's token (above).

The link has no invite in it: it lets nobody in by itself. It does carry what starts an on-demand world.
`vworld world-link` gives the same link. The game has none to offer if the server has neither
`public_address` nor a wake URL.

The pages can also set a role while approving, or **Link** a request to
a member who already exists (it asks you to confirm both names).

The name shown is whatever their device says. Be sure it is them before you approve. A request lapses
after 7 days; at most 20 wait, 2 from one address.

To let someone in without approving them, send an invite: on the **Invites** page or with `vworld
invite`. The link is shown once, works once unless you say otherwise, and expires in a week. Send it
over something private. With Game Center on their device, the invite links it to their membership.

### Changing who owns the world

From the pages (**Players**, set role) or `vworld role NAME owner`; nothing in the game can do it. Make
the new owner before demoting the old: the last owner cannot be demoted, banned or removed.

From a command line, where `vworld ...` means: through the `execute-command`, `kubectl exec`
or `docker compose ... exec world` line. These commands are **[verified]** in Docker.

| Want | Command |
|---|---|
| The owner's claim link | `vworld claim` |
| Another owner | `vworld role Sam owner`, or `vworld invite NAME --role owner` |
| A player, with a home | `vworld invite Sam --home 2`, or later `vworld home Sam 2` |
| One code for several people | `vworld invite --uses 3` |
| A code for another device | `vworld invite --for Sam` |
| Cancel all their devices; forget their Game Center | `vworld signout Sam`, `vworld unlink Sam` |
| Unused codes; cancel one | `vworld invites`, then `vworld revoke ID` |
| Who belongs; who is on | `vworld members`, `vworld status` |
| Disconnect; ban | `vworld kick Sam`, `vworld ban Sam`, `vworld unban Sam` |
| Ban an address | `vworld ban-address 203.0.113.7` |
| Delete a member and character | `vworld remove Sam --yes` |
| Who is asking to join | `vworld requests` |
| Let them in; turn them down | `vworld approve ID --home 2`, `vworld decline ID`, `vworld decline ID --block` |
| Join a request to an existing member | `vworld link Sam ID` |
| Lift a block (ids are listed by `vworld status`) | `vworld unblock GAME_CENTER_ID` |
| Let anyone visit as a guest | `vworld set access open` |
| Fewer players | `vworld set max_players 2` |
| Let players bring their own characters | `vworld set characters import` (or `bring`) |
| Less traffic, to save CPU | `vworld set drivers 6`, then `vworld restart-game` |
| Who did what | `vworld audit` |

Assigned homes are kept for their members. If all four are assigned, nobody else can join.

**In the game** (**[verified]** from the command line with `-join LINK`; the menu rows are not yet
tried against a real server): open the game menu, paste the link under **World server**, or enter the
address there and the code under **Invite code**, and choose **Join**. A world already joined is listed as
**Play in <name>**, with a **Forget** button beside it.

## 7. Upgrade

Server and players must run the same game version. Otherwise players see "This world runs game version
X and yours is Y". Upgrade both together. **[unverified]**

1. Back up (**Operations** page, or `vworld backup`).
2. Build and push the image from the new commit with a new `VERSION` (sections 2 and 3).
3. Deploy it. Players are disconnected for a minute or two.

On ECS, pass only what changes; the other parameters keep their values:

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Image=ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

On EKS, change `newTag` in `kustomization.yaml`, then:

```bash
kubectl apply -k Server/deploy/eks
```

To go back, deploy the previous tag the same way. If the newer version changed the world file and the
old one refuses it, restore the backup from step 1.

## 8. Back up and restore

The server makes a backup daily on the world's own disk, and one as it shuts down cleanly if anything
changed since the newest; it keeps the last 14 it made itself (on demand, 14 sessions rather than 14 days). You can also make, download and
restore them on the **Operations** page, or: **[verified]** in Docker

```bash
docker compose -f Server/compose.yaml exec world vworld backups
```

(`vworld backup` makes one; `vworld restore FILE.tar.gz --yes` puts one back. Restoring disconnects
everyone and first backs up the world as it was.)

A backup holds the server's private key. Keep it as you would a password.

## 9. Restoring, and copies away from the disk

All **[unverified]** and **[owner]**.

**What restoring undoes.** A restore puts the world back exactly as the archive has it. Tokens revoked
since (signed-out devices) work again, lifted bans and blocks return the way they were, **removed members
come back**, unspent and revoked invites are live again, characters revert, and an older certificate
replaces a rotated one. Look through **Players** and **Invites** afterwards. Everyone is disconnected, and
the world as it was is backed up first.

**The ECS file system** keeps the world and `backups/`, and the stack turns on EFS automatic backups (AWS
Backup, daily, 35 days).

### Restore an archive on ECS, on demand

A world that sleeps has to be awake, and stay awake, while you work. The commands below also use the S3
copies, which is how an archive gets in or out.

1. Deploy with the copies on, the copier allowed to read, and long idle times. `RestoreFromS3` lets the
   copier write the world's disk, so step 7 takes it back.

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides CopyBackupsToS3=true RestoreFromS3=true IdleMinutes=120 IdleWakeMinutes=120
```

2. A running task keeps the old settings: find it, and stop it if there is one.

```bash
aws ecs list-tasks --region REGION --cluster CLUSTER
```

```bash
aws ecs stop-task --region REGION --cluster CLUSTER --task TASK_ID
```

3. Wake the world (section 4, "Wake it, and claim it") until it says `ready`, and get the new `TASK_ID` with
   `list-tasks`. See which archives are on the disk:

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container world --interactive --command "vworld backups"
```

4. To get an archive **out** (`BUCKET` is the `BackupBucket` output; the copier sends new ones every 15
   minutes):

```bash
aws s3 ls s3://BUCKET/backups/
```

```bash
aws s3 cp s3://BUCKET/backups/FILE.tar.gz ./FILE.tar.gz
```

   Without the copies, download it from the **Operations** page over a forwarded port (section 4).

5. To get an archive **in**, if it isn't listed in step 3, upload it, keeping its name (only
   `YYYYMMDD-HHMMSS-xxxx.tar.gz`, with or without `-auto`, is listed):

```bash
aws s3 cp ./FILE.tar.gz s3://BUCKET/backups/FILE.tar.gz
```

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container backup-copy --interactive --command "aws s3 cp s3://BUCKET/backups/FILE.tar.gz /data/backups/FILE.tar.gz"
```

6. Restore it:

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container world --interactive --command "vworld restore FILE.tar.gz --yes"
```

7. Put the settings back (add `CopyBackupsToS3=false` to stop the copies), then stop the task as in step 2:

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides RestoreFromS3=false IdleMinutes=10 IdleWakeMinutes=5
```

**Always on**, the same without the idle limits, the wake or the stopping of tasks.

**From another stack's bucket:** the new task role needs `s3:GetObject` and `s3:ListBucket` there, which the
template does not give. Copy the archive to your machine and do steps 5 and 6 instead.

### A rebuilt stack on the kept disk

Deleting the stack keeps the file system. A new stack can use it, certificate, members and all:

1. Delete the old stack first (section 14), so that the file system has **no mount targets left**: EFS
   allows one in each availability zone, all in one VPC.
2. Deploy with section 4's command plus `ExistingFileSystemId=fs-...`, in the same VPC, with two subnets in
   different availability zones.

The stack then makes **no file system**. It still makes its own access point (on the same `/world` folder,
for the same user), its two mount targets, the storage security group and the roles. It does not touch the
file system's own policy or backup setting. The old policy names the old task role; the new role's own
policy should be enough within one account, but if the task fails to mount with "access denied", replace
the file system's policy in the EFS console. If instead you restore an AWS Backup recovery point, restore
it to a new file system, move the folder it makes (`aws-backup-restore_...`) back to `/world`, and pass that
file system's id.

**EKS, archives by hand:**

```bash
kubectl -n opentown cp vworld-0:/data/backups/FILE.tar.gz ./FILE.tar.gz
```

```bash
kubectl -n opentown cp ./FILE.tar.gz vworld-0:/data/backups/FILE.tar.gz
```

**EKS, archives in S3:** needs the EKS Pod Identity Agent add-on. Make the bucket (new buckets are
private and encrypted by default):

```bash
aws s3 mb s3://BUCKET --region REGION
```

Expire old copies:

```bash
aws s3api put-bucket-lifecycle-configuration --bucket BUCKET --lifecycle-configuration '{"Rules":[{"ID":"expire","Status":"Enabled","Filter":{},"Expiration":{"Days":90}}]}'
```

Make the role:

```bash
aws iam create-role --role-name opentown-backup --assume-role-policy-document '{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":{"Service":"pods.eks.amazonaws.com"},"Action":["sts:AssumeRole","sts:TagSession"]}]}'
```

Let it write to the bucket:

```bash
aws iam put-role-policy --role-name opentown-backup --policy-name copy --policy-document '{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Action":"s3:ListBucket","Resource":"arn:aws:s3:::BUCKET"},{"Effect":"Allow","Action":"s3:PutObject","Resource":"arn:aws:s3:::BUCKET/backups/*"}]}'
```

Give it to the pod:

```bash
aws eks create-pod-identity-association --cluster-name CLUSTER --namespace opentown --service-account vworld --role-arn arn:aws:iam::ACCOUNT_ID:role/opentown-backup
```

Set `BUCKET_NAME` in `Server/deploy/eks/backup-s3/sidecar.yaml`, uncomment `components` in
`kustomization.yaml`, and apply.

## 10. Rotate the admin token

Everyone signed in to the pages is signed out. **[unverified]** **[owner]**

**ECS.** Put a new value in the secret:

```bash
aws secretsmanager put-secret-value --region REGION --secret-id SECRET_ARN --secret-string "$(openssl rand -hex 32)"
```

Then restart the task, which reads it. Always on:

```bash
aws ecs update-service --region REGION --cluster CLUSTER --service SERVICE --force-new-deployment
```

On demand there is no service: stop the running task, if there is one, and the next wake reads it.

```bash
aws ecs stop-task --region REGION --cluster CLUSTER --task TASK_ID
```

**EKS.** Replace the secret:

```bash
kubectl -n opentown create secret generic vworld-admin --from-literal=token="$(openssl rand -hex 32)" --dry-run=client -o yaml | kubectl apply -f -
```

```bash
kubectl -n opentown rollout restart statefulset/vworld
```

**Docker**, when the server made its own token **[unverified]**:

```bash
docker compose -f Server/compose.yaml exec world rm /data/admin.token
```

```bash
docker compose -f Server/compose.yaml restart world
```

## 11. Replace the TLS certificate

Do this if the key may have leaked (for example a backup did). It lasts ten years otherwise.

A device that has met the world **never** replaces the certificate it remembers because of a link or a wake
answer, so every player is locked out until they forget the world by hand. The same after a stack is rebuilt
without the old disk or a backup. Replace it on the **Operations** page, or with `vworld rotate-certificate
--yes` (**[verified]** in Docker).

Then:

1. Send each member a link made after the change. With a code for them (**Players**, "New code for another
   device", or `vworld invite --for NAME`) if they need a token to run the world.
2. On **each device**, open the game menu and press **Forget** (then **Sure?**) on the world's row, "Play in
   <name>".
3. Then join with the new link. **[unverified]**

## 12. Logs

One JSON object per line. The game's own output has `"event": "game_output"`. The **Logs** page shows
recent lines.

Docker:

```bash
docker compose -f Server/compose.yaml logs -f world
```

ECS **[unverified]**:

```bash
aws logs tail /opentown/opentown-world --region REGION --follow
```

EKS **[unverified]**:

```bash
kubectl -n opentown logs -f vworld-0
```

| Event | Meaning |
|---|---|
| `listening` | Server up; shows the certificate fingerprint |
| `game_ready` | The town is up |
| `joined`, `left` | A player, with their home |
| `refused` | A join turned down, and why |
| `bad_client` | Something that doesn't speak the protocol (port scanners do this) |
| `connection_rejected` | An address over its connection limits, or banned (logged once a minute) |
| `audit` | Something an admin did |
| `ui_locked` | Five wrong admin tokens from one address |
| `game_exited`, `game_hung`, `game_restart_wait` | The game crashed or froze; it is restarted with a growing pause, up to a minute |
| `standin_game` | **You are running the stand-in, not the game** |
| `world_unusable` | The game never became ready, or failed 3 times running; the server exits with status 3 |
| `max_awake_shutdown` | The awake ceiling was reached |
| `shutdown_backup` | A backup made on the way down |
| `game_output_repeated`, `game_output_capped`, `game_output_dropped` | The game repeated a line; reached its limit for this start |
| `world_renamed` | The world was called "Local world", which is the game's own |

## 13. Common failures

| What you see | Likely cause | Do |
|---|---|---|
| "This world runs game version X and yours is Y" | Different builds | Section 7 |
| "This world doesn't take Game Center sign-in" | No bundle id set | Section 6 |
| "Game Center sign-in couldn't be checked" | Wrong bundle id, or Apple not reachable | Check the setting and the `game_center_key_failed` log line |
| "That Game Center sign-in is out of date" | The device's or server's clock is wrong | Set the clock |
| "Asked to join. Nobody who can let you in is playing right now. Try again when they are" | No owner or admin is playing on a device with this server's token | Play, then have them tap the link again; or approve from the **Players** page |
| "Still waiting for the owner to say yes. Try again later" | 5 minutes passed, the last owner or admin left, or the same player knocked again | The request stays: approve it, and they try again |
| "The owner said no" | The request was declined | They may ask again |
| "You are banned from this world", while asking | Declined and blocked, or the address is banned | `vworld unblock`, `vworld unban-address` |
| "Too many people are waiting to join" | 20 waiting, or 2 from that address | Approve or decline some |
| "This world doesn't know this device" | Token lost or signed out, the member was removed, or 4 newer devices | `vworld invite --for NAME` |
| "To run this world from this device, join once with a code for it from the server's own pages" | The device came in on Game Center alone | "Another device", section 6 |
| "That Game Center sign-in has been used" | The same proof was sent twice | Try again |
| "That invite code is wrong, used up or out of date" | As it says | Make a new one; for the owner's, `vworld claim` |
| "That world is full" | Four on, or the free homes are assigned to others | `vworld status`; `vworld home NAME none` |
| "Your home is in use by ..." | Two members share a home | Wait, or move one |
| "The world is starting up" | Game not ready | Read the logs for `game_exited` or `game_hung` |
| "The world failed to start" (on demand) | The task stopped while starting, or gave up | The logs: `world_unusable`, `game_exited`; the wake function's `start_failed` |
| "The world didn't answer. Try again in a moment" | The game is hung | It is restarted within 15 seconds; read the logs for `game_hung` |
| "This world has been up too long and is restarting" | `MaxAwakeHours` | Join again; if it recurs with nobody playing, find out why it stays awake |
| "You signed in to this world on another device" | A device with a token or code joined as the same member | As it says |
| "Too many failed attempts", "Joining too often" | Rate limit | Wait a minute |
| "That server is not the one this device met before..." | The certificate was replaced, or `/data/tls` lost | Restore a backup; else **Forget** the world on that device and join with a link (section 11) |
| Cannot connect at all, always on | Security group, or no healthy target | Check `/readyz` and the target group's health |
| Cannot connect at all, on demand | No task, one not ready, or `PlayerCidr` | Wake it with `curl` (section 4), then look at its health (below); check `PlayerCidr` |
| Pages say "Unknown host name" | The name is not in `ui.hosts` | Add it, or use `localhost` |
| Pages say "Not allowed" | Load balancer identity refused | Check `AdminUsers`, and the `ui_identity_refused` log line |
| `Another server is already using /data` | Two tasks or pods on one world | Keep one; let the old one stop |
| `... belongs to another user` at start | `VWORLD_RUN_DIR` is someone else's | Point it at a folder of its own |
| Build fails at `test -x "$game"` | No game build in `Server/gameserver/`, or one for the other kind of machine | Section 2 |
| `game_exited` at once, with the real game | Missing system library, read-only path, or wrong CPU type | Build the game and the image for the same machine (section 2); an x86-64 game under emulation on an ARM Mac aborts in Mono; read `game_output` |
| Pod `Pending` | No node with room, or no EBS CSI driver | `kubectl -n opentown describe pod vworld-0` |
| Service stuck with no `EXTERNAL-IP` | Load Balancer Controller missing or lacks permission | `kubectl -n opentown describe service vworld` |

On demand there is no service and no target group; the task's own health check says whether it is ready
(`HEALTHY`):

```bash
aws ecs describe-tasks --region REGION --cluster CLUSTER --tasks TASK_ID --query "tasks[0].[lastStatus,containers[?name=='world'].healthStatus|[0],stoppedReason]" --output text
```

## 14. Tear it down

**[owner]**. An ECS stack has been torn down and rebuilt; the rest is **[unverified]**. These delete things for good; download any backup you want first.

**To pause on ECS**, deploy with `DesiredCount=0`. The load balancer is still billed. On demand,
deploy with `StartsPerHour=0` and stop any running task.

**ECS.** Before deleting the stack, note the file system's id and the backup bucket: its outputs are gone
afterwards.

```bash
aws cloudformation describe-stacks --region REGION --stack-name opentown-world --query "Stacks[0].Outputs[?OutputKey=='FileSystemId' || OutputKey=='BackupBucket']" --output table
```

A stack made before the `FileSystemId` output existed:

```bash
aws cloudformation describe-stack-resource --region REGION --stack-name opentown-world --logical-resource-id Storage --query StackResourceDetail.PhysicalResourceId --output text
```

Delete the stack. The file system and backup bucket are kept:

```bash
aws cloudformation delete-stack --region REGION --stack-name opentown-world
```

To remove the world for good, delete its file system (not if a new stack is to use it):

```bash
aws efs delete-file-system --region REGION --file-system-id FILE_SYSTEM_ID
```

Empty and delete the bucket in the S3 console (it is versioned). AWS Backup's recovery points expire
on their own schedule, or delete them in its console.

With a domain, the stack's alias records go with it, but the **hosted zone** and the domain's registration
outlive it and are still billed, as do records in the zone the stack did not make, including the
certificate's validation `CNAME`. The budget, alarms, topic and metric filter made by hand stay too.

**EKS.** Delete the server and load balancer (this deletes the namespace and the claim too):

```bash
kubectl delete -k Server/deploy/eks
```

The disk is retained. Find it under EC2 → Volumes and delete it, then the released PersistentVolume.

**Both.** Delete the images:

```bash
aws ecr delete-repository --region REGION --repository-name opentown-vworld --force
```
