#!/usr/bin/env bash
# Boot the local dev stack: PostgreSQL (docker), migrate + demo seed, API on :5200, web on :3200.
# Usage: scripts/dev/up.sh [--no-seed]
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PG_PORT="${ATHERA_PG_PORT:-55433}"
DB="${ATHERA_PG_DB:-athera_dev}"
API_PORT=5200
WEB_PORT=3200

for port in "$API_PORT" "$WEB_PORT"; do
  if lsof -nP -iTCP:"$port" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "Port $port already in use:" >&2
    lsof -nP -iTCP:"$port" -sTCP:LISTEN >&2
    exit 1
  fi
done

"$ROOT_DIR/scripts/dev/bootstrap-postgres.sh"

# Data Protection material (required since M19): provision dev defaults when
# the caller has not already configured them via the secret store.
if [[ -z "${Security__DataProtection__CertificatePath:-}" || -z "${Security__DataProtection__KeyRingPath:-}" ]]; then
  DP_BASE="${ATHERA_DP_HOME:-$HOME/.athera/dp}"
  "$ROOT_DIR/scripts/dev/dp-setup.sh" >/dev/null
  export Security__DataProtection__CertificatePath="$DP_BASE/athera-dataprotection.pfx"
  export Security__DataProtection__CertificatePassword="$(cat "$DP_BASE/cert-password")"
  export Security__DataProtection__KeyRingPath="$DP_BASE/keyring"
fi

base="Host=127.0.0.1;Port=$PG_PORT;Database=$DB"
export ASPNETCORE_ENVIRONMENT=Development
export ATHERA_DEMO_PASSWORD="${ATHERA_DEMO_PASSWORD:-AtheraDemo!2026}"
export ConnectionStrings__Migrator="$base;Username=athera_migrator;Password=athera_dev_local_migrator_pw"
export ConnectionStrings__Runtime="$base;Username=athera_app;Password=athera_dev_local_app_pw"

if [[ "${1:-}" == "--no-seed" ]]; then
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate
else
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate --seed-demo
fi

ASPNETCORE_URLS="http://127.0.0.1:$API_PORT" \
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-build --no-launch-profile &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true' EXIT

for _ in $(seq 1 60); do
  curl -sf "http://127.0.0.1:$API_PORT/api/health" >/dev/null 2>&1 && break
  sleep 1
done

echo "API:   http://127.0.0.1:$API_PORT"
echo "Web:   http://127.0.0.1:$WEB_PORT"
echo "Demo:  rina.utami@demo.athera.local / AtheraDemo!2026 (or set ATHERA_DEMO_PASSWORD)"

exec env ATHERA_API_UPSTREAM="http://127.0.0.1:$API_PORT" npm --prefix "$ROOT_DIR/apps/web" run dev
