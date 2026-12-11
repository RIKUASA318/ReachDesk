#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
ref=9aebdd25a1ce13be576b23e9e1095c2aad802ecb
mkdir -p .build dist
if [ ! -d .build/ferry/.git ]; then
  git init -q .build/ferry
  git -C .build/ferry fetch -q --depth 1 https://github.com/notryanfraser/ferry.git "$ref"
  git -C .build/ferry checkout -q --detach "$ref"
fi
test "$(git -C .build/ferry rev-parse HEAD)" = "$ref"
core=.build/ferry/core
git -C .build/ferry restore core/src/session/login.ts
git -C .build/ferry apply ../../approval.patch
npm ci --prefix "$core" --ignore-scripts --no-audit --no-fund
esbuild="$core/node_modules/.bin/esbuild"
"$esbuild" control.js --alias:ferry-core="./$core/src/index.ts" --bundle --format=esm --minify --legal-comments=linked --outfile=dist/control.js
"$esbuild" "$core/src/video/worker.ts" --bundle --format=esm --minify --legal-comments=linked --outfile=dist/video-worker.js
cp index.html style.css dist/
cp ../branding/ReachLink.png dist/reach.png
cp .build/ferry/LICENSE dist/Ferry-LICENSE.txt
if [ "${1:-}" = "--public-demo" ]; then
  cp public-demo.html dist/index.html
fi
