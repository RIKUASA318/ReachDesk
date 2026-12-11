#!/bin/bash
set -eu
export DEBIAN_FRONTEND=noninteractive
apt-get -qq update
apt-get -yqq --no-install-recommends install chromium chromium-driver python3-selenium python3-aiohttp python3-pil fonts-noto-cjk unzip iproute2 sqlite3 > /tmp/reach-apt.log
lab=/var/tmp/reach-lab
mkdir -p "$lab"
cd "$lab"
unzip -qo "$1"
hbbs=$(find "$lab" -type f -name hbbs)
hbbr=$(find "$lab" -type f -name hbbr)
chmod +x "$hbbs" "$hbbr"
addr=$(ip -4 -o addr show dev eth0 | awk '{split($4,a,"/"); print a[1]; exit}')
export ALWAYS_USE_RELAY=Y
# Use a per-run private NAT network and a new keypair; no public DNS/relay fallback.
nohup "$hbbs" -k _ -r "$addr:21117" >hbbs.log 2>&1 </dev/null &
for i in {1..30}; do test -s id_ed25519.pub && break; sleep 1; done
test -s id_ed25519.pub
nohup "$hbbr" -k _ >hbbr.log 2>&1 </dev/null &
chmod 644 id_ed25519.pub
