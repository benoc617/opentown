# OpenTown vworld: runbook

How to run a world server. For what it is and why, see `docs/vworld.md`.

Run commands from the repository's root. Replace the words in capitals.

**Read this first.** The game itself cannot run on the server or join it yet (`docs/vworld.md`,
section 8). Today you can deploy the server with its **stand-in** game, which proves the
infrastructure, invites and admin work. No real player can play on it.

| Mark | Meaning |
|---|---|
| **[verified]** | Run and seen to work on 28 December 2026 |
| **[unverified]** | Written but never run. Expect to fix something |
| **[owner]** | Needs your licence, sign-in, approval or money |

Nothing that touches AWS or Kubernetes has been run.

| Placeholder | Example |
|---|---|
| `ACCOUNT_ID` | Your 12-digit AWS account number |
| `REGION` | `us-east-1` |
| `VERSION` | Your own label for an image, such as `v7-1` |

## 0. Try it on your own machine

Needs Docker. **[verified]**, except the compose file, which was only syntax-checked.

Build the image. The tests run as part of the build.

```bash
docker build -t opentown-vworld:local Server
```

Run it:

```bash
docker run -d --name vworld -p 47600:47600 -p 127.0.0.1:8080:8080 -e VWORLD_PUBLIC_ADDRESS=127.0.0.1:47600 -v vworld-data:/data opentown-vworld:local
```

Check that it is ready (after a few seconds):

```bash
curl http://127.0.0.1:8080/readyz
```

Make an invite and copy the `code`:

```bash
docker exec vworld vworld invite Probe
```

Join as a test player. This needs Python 3.9 or later on your machine.

```bash
cd Server && python3 -m vworld.probe 127.0.0.1:47600 --invite CODE
```

The last line should say the world is sending state. Then delete the test member:

```bash
docker exec vworld vworld remove Probe --yes
```

Stop it (the world stays in the `vworld-data` volume):

```bash
docker rm -f vworld
```

`docker compose -f Server/compose.yaml up -d` does the same with less typing. **[unverified]**

## 1. Build the game server program

**[unverified]** Not possible yet: it needs change 1 in `docs/vworld.md` (the `Builder.LinuxServer`
method) and the other A changes.

1. **[owner]** In Unity Hub: Installs → 6000.7.1f1 → Add modules → **Linux Dedicated Server Build
   Support**. It is a large download. (Only Mac, Windows, iOS and tvOS support are installed now.)
2. Close the Unity editor on this project.
3. Build:

```bash
unity build . --target StandaloneLinux64 --execute-method Builder.LinuxServer
```

The `--target` name is a guess; `unity build --help` lists the real ones.

`Server/gameserver/` should then hold `OpenTownServer.x86_64`, `UnityPlayer.so`,
`OpenTownServer_Data/` and, for a Mono build, `MonoBleedingEdge/`. It is ignored by git.

The server and the players' apps must be built from the same commit.

## 2. Build the image and push it to ECR

**[owner]** Needs AWS sign-in; the registry and storage cost a little.

Create the repository (once):

```bash
aws ecr create-repository --repository-name opentown-vworld --region REGION
```

Sign Docker in to it:

```bash
aws ecr get-login-password --region REGION | docker login --username AWS --password-stdin ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com
```

Build for x86. With the real game (needs step 1): **[unverified]**

```bash
docker build --platform linux/amd64 --target unity -t ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION Server
```

Or with the stand-in, to try the infrastructure: **[verified]** as a local build

```bash
docker build --platform linux/amd64 -t ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION Server
```

Push: **[unverified]**

```bash
docker push ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

Then deploy with **either** section 3 (EKS) or section 4 (ECS). If you have no Kubernetes cluster,
use ECS.

## 3. Deploy on EKS

All **[unverified]** and **[owner]**. The manifests were only checked with `kubectl kustomize`.

You need a cluster with:

- an x86 node with 2 CPUs and 4 GB free,
- the **AWS Load Balancer Controller**,
- the **Amazon EBS CSI driver** add-on.

(EKS Auto Mode has its own names for the last two; change `loadBalancerClass` in `service.yaml` and
`provisioner` in `storageclass.yaml`.)

Point `kubectl` at the cluster:

```bash
aws eks update-kubeconfig --name CLUSTER --region REGION
```

In `Server/deploy/eks/kustomization.yaml`, set `newName` and `newTag` to your image. In
`configmap.yaml`, set the world's name.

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

Put it in `configmap.yaml` as `"public_address": "THAT-NAME:47600"`, so invite links are complete.
Then apply again:

```bash
kubectl apply -k Server/deploy/eks
```

Restart, because the server reads its settings only at start:

```bash
kubectl -n opentown rollout restart statefulset/vworld
```

A short DNS name of your own (a CNAME to that address) is kinder to anyone typing it. **[owner]**

**Admin commands on EKS** start with:

```bash
kubectl -n opentown exec vworld-0 -- vworld status
```

## 4. Deploy on ECS (Fargate)

All **[unverified]** and **[owner]**. `Server/deploy/ecs/stack.yaml` has never been validated by
CloudFormation.

It creates the cluster, task, service, load balancer, security groups, file system, roles, log group
and admin token. You supply a VPC and two **public** subnets in different availability zones.

Deploy:

```bash
aws cloudformation deploy --region REGION --stack-name opentown-world --template-file Server/deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides VpcId=VPC_ID PublicSubnetA=SUBNET_A PublicSubnetB=SUBNET_B Image=ACCOUNT_ID.dkr.ecr.REGION.amazonaws.com/opentown-vworld:VERSION
```

Get the address, cluster and service names:

```bash
aws cloudformation describe-stacks --region REGION --stack-name opentown-world --query "Stacks[0].Outputs" --output table
```

Traffic path, and what each security group allows:

| Group | Lets in |
|---|---|
| Load balancer | 47600 from anyone (narrow with `PlayerCidr=YOUR.IP/32`) |
| Task | 47600 and 8080 from the load balancer only |
| Storage | 2049 from the task only |

**Admin commands on ECS** need the
[Session Manager plugin](https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager-working-with-install-plugin.html)
on your machine **[owner]**. Find the task:

```bash
aws ecs list-tasks --region REGION --cluster CLUSTER
```

Then run a command in it:

```bash
aws ecs execute-command --region REGION --cluster CLUSTER --task TASK_ID --container world --interactive --command "vworld status"
```

Below, `vworld ...` means: run this through the `kubectl exec` or `execute-command` line above (or
`docker exec vworld` locally). The commands themselves are **[verified]** in Docker.

## 5. Create the first world and owner

The world is created, empty, the first time the server starts. Make yourself its owner:

```
vworld invite YOUR-NAME --role owner --home 1
```

The reply holds a `code` and a `link`. They are shown once, work once and expire in a week.

## 6. Invite a player

```
vworld invite Sam
```

Send them the link, or the address and code, over something private.

| Want | Command |
|---|---|
| Give them a home (1 to 4) | `vworld invite Sam --home 2`, or later `vworld home Sam 2` |
| One code for several people | `vworld invite --uses 3` |
| A new device, or lost access | `vworld invite --for Sam` |
| Unused codes; cancel one | `vworld invites`, then `vworld revoke ID` |
| Who belongs; who is on | `vworld members`, `vworld status` |
| Disconnect; ban | `vworld kick Sam`, `vworld ban Sam`, `vworld unban Sam` |
| Ban an address | `vworld ban-address 203.0.113.7` |
| Delete a member and character | `vworld remove Sam --yes` |
| Let anyone visit as a guest | `vworld set access open` |
| Fewer players | `vworld set max_players 2` |
| Let players bring their own characters | `vworld set characters import` (or `bring`) |
| Less traffic, to save CPU | `vworld set drivers 6`, then `vworld restart-game` |

Assigned homes are kept for their members. If all four are assigned, nobody else can join.

## 7. What the player types in the game

**Not in the game yet** (changes 8 to 10). The planned steps:

1. Open the game menu (Tab, Start, or the cog).
2. **World server**: the address, such as `play.example.com`.
3. **Invite code**: the code, such as `ABCDE-FGHJK`.
4. **Join world**. The world is remembered; next time pick it from the menu.

Or paste the invite link into **World server**.

## 8. Upgrade to a new game version

Server and players must run the same `Session.Version`. Otherwise players see "This world runs game
version X and yours is Y". Upgrade the server and the players' apps together.

1. Back up:

```
vworld backup
```

2. Build the server program and image from the new commit (sections 1 and 2) with a new `VERSION`.
3. Deploy it. Players are disconnected for a minute or two. **[unverified]**

On EKS, change `newTag` in `kustomization.yaml`, then:

```bash
kubectl apply -k Server/deploy/eks
```

On ECS, run the `cloudformation deploy` command from section 4 with the new `Image`.

To go back, deploy the previous tag the same way.

## 9. Back up and restore

Make a backup, and list them: **[verified]** in Docker

```
vworld backup
```

```
vworld backups
```

Restore one. Everyone is disconnected, then members and characters return to how they were:

```
vworld restore FILE.tar.gz --yes
```

Backups sit on the world's own disk, so copy them off or snapshot the disk too.

**EKS**, copy one to your machine: **[unverified]**

```bash
kubectl -n opentown cp vworld-0:/data/backups/FILE.tar.gz ./FILE.tar.gz
```

To copy it back:

```bash
kubectl -n opentown cp ./FILE.tar.gz vworld-0:/data/backups/FILE.tar.gz
```

For disk snapshots use AWS Backup or Data Lifecycle Manager on the EBS volume. **[owner]**

**ECS**: the stack turns on EFS automatic backups (AWS Backup, daily). Restore them from the AWS
Backup console. **[unverified]** **[owner]**

A backup holds the server's private key. Keep it as you would a password.

## 10. Read the logs

One JSON object per line. The game's own output has `"event": "game_output"`.

Docker **[verified]**:

```bash
docker logs -f vworld
```

EKS **[unverified]**:

```bash
kubectl -n opentown logs -f vworld-0
```

ECS **[unverified]**:

```bash
aws logs tail /opentown/opentown-world --region REGION --follow
```

| Event | Meaning |
|---|---|
| `listening` | Server up; shows the certificate fingerprint |
| `game_ready` | The town is up |
| `joined`, `left` | A player, with their home |
| `refused` | A join turned down, and why |
| `bad_client` | Something that doesn't speak the protocol (port scanners do this) |
| `game_exited`, `game_hung`, `game_restart_wait` | The game crashed or froze; it is restarted with a growing pause, up to a minute |
| `standin_game` | **You are running the stand-in, not the game** |

## 11. Common failures

| What you see | Likely cause | Do |
|---|---|---|
| "This world runs game version X and yours is Y" | Different builds | Section 8 |
| "This world doesn't know this device" | Token lost, or the member was removed or re-invited | `vworld invite --for NAME` |
| "That invite code is wrong, used up or out of date" | As it says | Make a new one |
| "That world is full" | Four on, or the free homes are assigned to others | `vworld status`; `vworld home NAME none` |
| "Your home is in use by ..." | Two members share a home | Wait, or move one |
| "The world is starting up" | Game not ready | Read the logs for `game_exited` or `game_hung` |
| "Too many failed attempts" | Rate limit | Wait a minute |
| Device reports a different certificate | `/data/tls` was lost or replaced | Restore a backup, or send a new link |
| Cannot connect at all | Security group, or the load balancer has no healthy target | Check `/readyz` and the target group's health |
| `Another server is already using /data` | Two tasks or pods on one world | Keep one replica; let the old one stop |
| Build fails at `test -x /opt/game/OpenTownServer.x86_64` | No game build in `Server/gameserver/` | Section 1 |
| `game_exited` at once, with the real game | Missing system library, or wrong CPU type | Build with `--platform linux/amd64`; read `game_output` |
| Pod `Pending` | No node with room, or no EBS CSI driver | `kubectl -n opentown describe pod vworld-0` |
| Service stuck with no `EXTERNAL-IP` | Load Balancer Controller missing or lacks permission | `kubectl -n opentown describe service vworld` |

## 12. Stop paying

**[unverified]** **[owner]**

**EKS.** This removes the server and the load balancer. The world's volume is kept (and billed).

```bash
kubectl delete -k Server/deploy/eks
```

Deleting the `opentown` namespace also removes the claim; the EBS volume still remains until deleted
in the AWS console.

**ECS.** To pause a world, deploy again with `DesiredCount=0` added to the parameters. The load
balancer is still billed. To remove everything except the world's file system:

```bash
aws cloudformation delete-stack --region REGION --stack-name opentown-world
```

Delete the retained EFS file system and the ECR images yourself when you no longer want them.
