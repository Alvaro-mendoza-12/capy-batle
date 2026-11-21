#!/usr/bin/env bash
set -euo pipefail

echo "=== CapyMergeDefense Anti-Production Stress Suite ==="
python3 "$(dirname "$0")/websocket_concurrent_sessions.py"

if command -v k6 >/dev/null 2>&1; then
  echo "Running k6 HTTP load test against ${TARGET_API_URL:-http://localhost:8080}..."
  k6 run "$(dirname "$0")/k6_backend_load_test.js"
else
  echo "k6 not installed in PATH; Python concurrency sweep completed."
fi
