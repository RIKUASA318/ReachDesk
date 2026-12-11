#!/usr/bin/env bash
# Run after the production Compose services start. Output can be mounted at /control/.
set -euo pipefail
cd "$(dirname "$0")"
: "${REACH_HOST:?set REACH_HOST to the public DNS name of the relay}"
../build.sh
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
docker compose cp id:/root/id_ed25519.pub "$tmp/id.pub" >&2
python3 - "$REACH_HOST" "$tmp/id.pub" ../dist/config.json <<'PY'
import base64, json, re, sys
from pathlib import Path
host, key_file, config_file = sys.argv[1:]
if not re.fullmatch(r'(?=.{1,253}$)(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z](?:[a-z0-9-]{0,61}[a-z0-9])?', host):
    raise ValueError("Expected a public DNS hostname")
key = Path(key_file).read_text().strip()
if len(base64.b64decode(key, validate=True)) != 32:
    raise ValueError("Invalid server public key")
Path(config_file).write_text(json.dumps({"gatewayOrigin": "https://" + host, "publicKey": key}) + "\n")
PY
