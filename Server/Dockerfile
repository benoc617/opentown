# syntax=docker/dockerfile:1
# `docker build Server` gives a stand-in world; `--target unity` adds the real game from gameserver/.
FROM python:3.12-slim-bookworm@sha256:632b142d1919e68b62ff253ce73cec78dc0ea7ae7809f096f50e36311ac3d0b2 AS base
RUN useradd --uid 10001 --create-home --shell /usr/sbin/nologin vworld \
 && install -d -o vworld -g vworld /data \
 && printf '#!/bin/sh\nPYTHONPATH=/opt/vworld exec python -m vworld "$@"\n' > /usr/local/bin/vworld \
 && chmod 755 /usr/local/bin/vworld
WORKDIR /opt/vworld
COPY vworld ./vworld
COPY standin ./standin

FROM base AS test
COPY tests ./tests
RUN python -m unittest discover -s tests -t . && touch /tmp/tested

FROM base AS runtime
# Ties the image to the tests: it can't be built unless they pass.
COPY --from=test /tmp/tested /opt/vworld/.tested
ENV PYTHONUNBUFFERED=1
USER 10001:10001
VOLUME /data
EXPOSE 47600 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s CMD ["vworld", "health"]
ENTRYPOINT ["vworld"]
CMD ["serve"]

FROM runtime AS unity
COPY --chmod=755 gameserver/ /opt/game/
RUN test -x /opt/game/OpenTownServer.x86_64
ENV VWORLD_GAME_BINARY=/opt/game/OpenTownServer.x86_64

# Last, so it is what a plain build makes.
FROM runtime AS standin
