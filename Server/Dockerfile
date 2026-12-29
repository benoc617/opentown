# syntax=docker/dockerfile:1
# `docker build Server` gives a stand-in world; `--target unity` adds the real game from gameserver/.
FROM python:3.12-slim-bookworm@sha256:632b142d1919e68b62ff253ce73cec78dc0ea7ae7809f096f50e36311ac3d0b2 AS base
# Nothing here installs packages at run time, and nothing needs to become another user.
RUN useradd --uid 10001 --create-home --shell /usr/sbin/nologin vworld \
 && install -d -o vworld -g vworld -m 0700 /data \
 && install -d -o vworld -g vworld -m 1777 /run/vworld \
 && printf '#!/bin/sh\nPYTHONPATH=/opt/vworld exec python -m vworld "$@"\n' > /usr/local/bin/vworld \
 && chmod 755 /usr/local/bin/vworld \
 && rm -rf /usr/local/lib/python3.12/site-packages/pip* /usr/local/lib/python3.12/ensurepip /usr/local/bin/pip* /usr/bin/apt* /usr/bin/dpkg* \
 && find / -xdev -type f -perm /6000 -exec chmod a-s {} +
WORKDIR /opt/vworld
COPY vworld ./vworld
COPY standin ./standin

FROM base AS test
COPY tests ./tests
# The wake function and template, which tests read; the runtime stage takes neither.
COPY deploy/ecs ./deploy/ecs
# Serial by default: a small or emulated builder can starve parallel tests of the time they allow.
ARG TEST_JOBS=1
RUN python -m tests.run -j "$TEST_JOBS" && touch /tmp/tested

FROM base AS runtime
# Ties the image to the tests: it can't be built unless they pass.
COPY --from=test /tmp/tested /opt/vworld/.tested
# Everything written goes to /data, /run/vworld or /tmp, so the rest of the filesystem can be read-only.
ENV PYTHONUNBUFFERED=1 PYTHONDONTWRITEBYTECODE=1 HOME=/run/vworld VWORLD_RUN_DIR=/run/vworld/private
USER 10001:10001
# Declared so that Fargate gives the mounts these folders' ownership. /run/vworld is open to all because a
# mount may belong to root; what is private goes in a folder the server makes inside it.
VOLUME ["/data", "/run/vworld", "/tmp"]
EXPOSE 47600 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s CMD ["vworld", "health"]
ENTRYPOINT ["vworld"]
CMD ["serve"]

FROM runtime AS unity
ARG TARGETARCH
COPY --chmod=755 gameserver/ /opt/game/
# The game build must be for the machine the image is for: Builder.LinuxServer (amd64) or LinuxServerArm (arm64).
USER root
RUN game=/opt/game/OpenTownServer.$([ "$TARGETARCH" = arm64 ] && echo arm64 || echo x86_64) \
    && test -x "$game" && ln -s "$game" /opt/game/OpenTownServer
USER 10001:10001
ENV VWORLD_GAME_BINARY=/opt/game/OpenTownServer

# Last, so it is what a plain build makes.
FROM runtime AS standin
