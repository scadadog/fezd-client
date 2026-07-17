#!/usr/bin/env bash
#
# Example Copia (or any Linux CI) pipeline step that deploys an EcoStruxure
# Control Expert project to a PLC through a remote FEZD gateway.
#
# It uses the Native AOT Linux client (`fezd-client`, from Fezd.Remote). The
# client is a single self-contained binary with no .NET runtime dependency and
# no UDE/Control Expert — drop it on the runner and go.
#
# Prefer a connection file from `fezd-server license issue`:
#   FEZD_CONNECTION=./client.fezd.env
# Or export:
#   FEZD_URL    e.g. https://plc-host.plant.local:8443
#   FEZD_TOKEN  scoped bearer license (needs 'control' to run); FEZD_LICENSE also works
#   FEZD_PIN    gateway certificate SHA-256 pin (hex), from serve / license issue
#
# Deploy uses the gateway session lease. If another client holds the host, this
# step waits in the session queue until the lease is free (then env reset runs).
#
# Usage: copia-remote-deploy.sh <project.zef> <plc-address>

set -euo pipefail

ZEF="${1:?usage: copia-remote-deploy.sh <project.zef> <plc-address>}"
TARGET="${2:?usage: copia-remote-deploy.sh <project.zef> <plc-address>}"

FEZD_BIN="${FEZD_BIN:-./fezd-client}"

if [[ -n "${FEZD_CONNECTION:-}" ]]; then
  common=(--connection "$FEZD_CONNECTION")
else
  : "${FEZD_URL:?set FEZD_CONNECTION to a .fezd.env file, or FEZD_URL + FEZD_TOKEN + FEZD_PIN}"
  : "${FEZD_TOKEN:?set FEZD_TOKEN (or FEZD_LICENSE) to a scoped bearer license}"
  : "${FEZD_PIN:?set FEZD_PIN to the gateway certificate sha256 pin}"
  common=(--remote "$FEZD_URL" --token "$FEZD_TOKEN" --pin "$FEZD_PIN")
fi

echo "==> Verifying connectivity to the gateway"
"$FEZD_BIN" ping "${common[@]}"

echo "==> Deploying $ZEF to $TARGET (session lease; may queue behind other clients)"
"$FEZD_BIN" deploy "$ZEF" \
  "${common[@]}" \
  --target "$TARGET" \
  --driver TCPIP \
  --run \
  --stu --out ./artifacts

# fezd-client's exit code mirrors a local run: 0 ok, 7 deploy error, 8 target busy, etc.
# `set -e` above fails the pipeline on any non-zero code.
echo "==> Deploy succeeded; artifacts in ./artifacts"
