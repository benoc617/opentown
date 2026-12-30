# Nothing here touches AWS: the deploy targets only print commands for you to run.
IMAGE ?= opentown-vworld
VERSION ?= local
ACCOUNT ?= <ACCOUNT_ID>
REGION ?= <REGION>
STACK ?= opentown-world
# For short links (on-demand mode, stack in us-east-1).
DOMAIN ?= play.example.com
ZONE ?= <HOSTED_ZONE_ID>
APP_IDS ?= <TEAM_ID>.com.example.opentown
# The game's bundle id, for Game Center sign-in.
BUNDLE_ID ?= com.example.opentown
# What build-real makes: not the stand-in's tag, or `make run` would build the stand-in over it.
REAL_TAG = $(if $(filter local,$(VERSION)),unity,$(VERSION))
REGISTRY = $(ACCOUNT).dkr.ecr.$(REGION).amazonaws.com
PYTHON ?= python3
# linux/arm64 (Graviton, Apple Silicon; the game from Builder.LinuxServerArm) or linux/amd64 (Builder.LinuxServer).
PLATFORM ?= linux/arm64
# What the stack must be told, so the task runs on the kind of machine the image was built for.
ARCHITECTURE = $(if $(findstring arm64,$(PLATFORM)),ARM64,X86_64)

.PHONY: test test-serial lint build build-real run run-real stop run-local ecr-commands deploy-commands on-demand-commands wake-commands domain-commands domain-wake-commands

# TEST_JOBS=N sets how many tests run at once.
test:
	$(PYTHON) -m tests.run

test-serial:
	$(PYTHON) -m tests.run -j 1

# Needs cfn-lint on the path (pip install cfn-lint).
lint:
	cfn-lint deploy/ecs/stack.yaml
	kubectl kustomize deploy/eks > /dev/null

build:
	docker build -t $(IMAGE):$(VERSION) .

# Needs the Linux server build in gameserver/.
build-real:
	docker build --platform $(PLATFORM) --target unity -t $(IMAGE):$(REAL_TAG) .

run:
	docker compose up -d --build
	@echo "Pages: http://localhost:47802  Token: docker compose exec world cat /data/admin.token"

# The same with the real game; needs the Linux server build in gameserver/.
run-real:
	VWORLD_TARGET=unity VWORLD_TAG=unity DOCKER_DEFAULT_PLATFORM=$(PLATFORM) docker compose up -d --build

stop:
	docker compose down

# Without Docker. GAME=/path/to/a/server/build runs the real game; without it, the stand-in.
run-local:
	VWORLD_DATA_DIR="$(CURDIR)/.local/data" VWORLD_RUN_DIR="$(CURDIR)/.local/run" VWORLD_PUBLIC_ADDRESS=127.0.0.1:47600 \
	VWORLD_GAME_BINARY="$(GAME)" $(PYTHON) -m vworld serve

ecr-commands:
	@echo 'aws ecr create-repository --repository-name $(IMAGE) --region $(REGION) --image-scanning-configuration scanOnPush=true --image-tag-mutability IMMUTABLE'
	@echo 'aws ecr get-login-password --region $(REGION) | docker login --username AWS --password-stdin $(REGISTRY)'
	@echo 'docker build --platform $(PLATFORM) --target unity -t $(REGISTRY)/$(IMAGE):$(VERSION) .'
	@echo 'docker push $(REGISTRY)/$(IMAGE):$(VERSION)'

deploy-commands:
	@echo 'aws cloudformation deploy --region $(REGION) --stack-name $(STACK) --template-file deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides VpcId=<VPC_ID> PublicSubnetA=<SUBNET_A> PublicSubnetB=<SUBNET_B> Architecture=$(ARCHITECTURE) Repository=$(IMAGE) Image=$(REGISTRY)/$(IMAGE):$(VERSION) GameCenterBundleIds=$(BUNDLE_ID)'
	@echo 'aws cloudformation describe-stacks --region $(REGION) --stack-name $(STACK) --query "Stacks[0].Outputs" --output table'

on-demand-commands:
	@echo 'aws cloudformation deploy --region $(REGION) --stack-name $(STACK) --template-file deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Mode=on-demand VpcId=<VPC_ID> PublicSubnetA=<SUBNET_A> PublicSubnetB=<SUBNET_B> Architecture=$(ARCHITECTURE) Repository=$(IMAGE) Image=$(REGISTRY)/$(IMAGE):$(VERSION) GameCenterBundleIds=$(BUNDLE_ID)'
	@echo 'aws cloudformation describe-stacks --region $(REGION) --stack-name $(STACK) --query "Stacks[0].Outputs" --output table'

domain-commands:
	@echo 'aws cloudformation deploy --region us-east-1 --stack-name $(STACK) --template-file deploy/ecs/stack.yaml --capabilities CAPABILITY_IAM --parameter-overrides Mode=on-demand VpcId=<VPC_ID> PublicSubnetA=<SUBNET_A> PublicSubnetB=<SUBNET_B> Architecture=$(ARCHITECTURE) Repository=$(IMAGE) Image=$(ACCOUNT).dkr.ecr.us-east-1.amazonaws.com/$(IMAGE):$(VERSION) DomainName=$(DOMAIN) HostedZoneId=$(ZONE) GameCenterBundleIds=$(BUNDLE_ID) "AppleAppIds=$(APP_IDS)"'
	@echo 'aws cloudformation describe-stacks --region us-east-1 --stack-name $(STACK) --query "Stacks[0].Outputs" --output table'

domain-wake-commands:
	@echo 'JOIN_CODE="$$(aws secretsmanager get-secret-value --region us-east-1 --secret-id <JoinCodeSecret output> --query SecretString --output text)"'
	@echo 'curl -sS -X POST -H "Authorization: Bearer $$JOIN_CODE" -H "Content-Type: application/json" -d '\''{"v": 1, "wake": true}'\'' https://$(DOMAIN)/w'

# Starts a sleeping world, or says how far it has got; repeat until "ready".
wake-commands:
	@echo 'WAKE_KEY="$$(aws secretsmanager get-secret-value --region $(REGION) --secret-id <WakeKeySecret output> --query SecretString --output text)"'
	@echo 'curl -sS -X POST -H "Authorization: Bearer $$WAKE_KEY" -H "Content-Type: application/json" -d '\''{"v": 1, "wake": true}'\'' <WakeUrl output>'
