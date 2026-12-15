#!/usr/bin/env bash
set -euo pipefail

CONTAINER="${1:-train-telemetry-api}"
SHELL_CMD="${2:-}"

if ! docker ps --format '{{.Names}}' | grep -Fxq "$CONTAINER"; then
  echo "Container '$CONTAINER' is not running."
  echo "Running containers:"
  docker ps --format '  - {{.Names}} ({{.Image}})'
  exit 1
fi

if [ -n "$SHELL_CMD" ]; then
  exec docker exec -it "$CONTAINER" "$SHELL_CMD"
fi

# Prefer bash when available in the container, otherwise fall back to sh.
exec docker exec -it "$CONTAINER" sh -c 'if command -v bash >/dev/null 2>&1; then exec bash; else exec sh; fi'
