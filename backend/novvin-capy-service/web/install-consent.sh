#!/usr/bin/env bash
# Run from a private, new release folder containing consent.html, consent.css and consent.mjs.
set -Eeuo pipefail
umask 077
release="$(cd -- "$(dirname -- "$0")" && pwd)"
root=/home/alvaro/.local/state/novvin-web-recovery/novvin-web-board-recovery
site=novvin-web-board-recovery
dest="$root/dist/capy-sso"
config="$root/nginx.conf"
action="${1:-install}"
cd "$release"
test "$(dirname -- "$release")" = /home/alvaro/novvin-capy-releases
test "$(readlink -f -- "$config")" = "$config"
test "$(readlink -f -- "$root/dist")" = "$root/dist"
exec 9>"$root/.capy-consent-deploy.lock"
flock -n 9

digest() { sha256sum "$1" | cut -d' ' -f1; }
baseline() {
  for route in / /login /app/messages /juegos; do
    curl -fsS --max-time 8 "http://127.0.0.1:4203$route" | sha256sum
  done
}
check_config() { docker exec "$site" nginx -t -p /tmp/novvin-nginx/ -c /etc/nginx/nginx.conf; }
reload() { docker exec "$site" nginx -s reload -p /tmp/novvin-nginx/ -c /etc/nginx/nginx.conf; }
restore() {
  if test -f candidate.conf && test "$(digest "$config")" = "$(digest candidate.conf)"; then
    cat -- original.conf > "$config"
    check_config
    reload
  elif test "$(digest "$config")" != "$(digest original.conf)"; then
    echo "Shared config changed; preserve it for manual merge" >&2; return 2
  fi
  if test -d "$dest"; then
    test "$(digest "$dest/consent.html")" = "$(digest consent.html)"
    test "$(digest "$dest/consent.css")" = "$(digest consent.css)"
    test "$(digest "$dest/consent.js")" = "$(digest consent.mjs)"
    test ! -e "$release/removed-web"
    mv -T -- "$dest" "$release/removed-web"
  fi
}
if [[ "$action" == rollback ]]; then restore; exit 0; fi
[[ "$action" == install ]]
test ! -e "$dest"
test ! -e original.conf
check_config
baseline > baseline.sha256
cp -p -- "$config" original.conf
test "$(digest original.conf)" = "$(digest "$config")"
python3 - <<'PY'
from pathlib import Path
source=Path('original.conf').read_bytes()
anchor=b'  map $novvin_request_path $novvin_file {\n'
if source.count(anchor)!=1 or b'"/app/capy-battle/authorize"' in source:
    raise SystemExit('Unknown route map, preserving active configuration')
Path('candidate.conf').write_bytes(source.replace(anchor, anchor+b'    "/app/capy-battle/authorize" "/capy-sso/consent.html";\n',1))
PY
# Check the exact candidate with the running nginx version, manifest, prefix and MIME table.
docker exec -i "$site" sh -euc 'd=$(mktemp -d); trap "rm -f \"$d/mime.types\" \"$d/nginx.conf\"; rmdir \"$d\"" EXIT; cp /etc/nginx/mime.types "$d/mime.types"; cat > "$d/nginx.conf"; nginx -t -p /tmp/novvin-nginx/ -c "$d/nginx.conf"' <candidate.conf
test "$(digest "$config")" = "$(digest original.conf)"
mkdir game-static
install -m 0644 -- consent.html consent.css game-static/
install -m 0644 -- consent.mjs game-static/consent.js
chmod 0755 game-static
trap 'rc=$?; trap - ERR; restore; exit "$rc"' ERR
mv -T -- game-static "$dest"
# This file is bind-mounted individually. Keep its inode and reload workers gracefully.
cat -- candidate.conf > "$config"
test "$(digest "$config")" = "$(digest candidate.conf)"
check_config
reload
for attempt in {1..12}; do
  curl -fsS --max-time 3 http://127.0.0.1:4203/app/capy-battle/authorize -o observed.html
  cmp -s observed.html consent.html && break
  sleep .3
done
cmp -s observed.html consent.html
for item in consent.js consent.css; do
  curl -fsS --max-time 8 "http://127.0.0.1:4203/capy-sso/$item" | cmp -s - "$dest/$item"
done
curl -fsSI --max-time 8 http://127.0.0.1:4203/capy-sso/consent.js | grep -Eiq '^content-type: (application|text)/javascript'
baseline > after.sha256
cmp baseline.sha256 after.sha256
trap - ERR
echo 'Capy consent route and static files verified; login, messages, games and home matched previous bytes.'
