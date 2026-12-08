#!/usr/bin/env bash
# Boot the local dev stack: PostgreSQL (docker), migrate + demo seed, API on :5200, web on :3200.
# Usage: scripts/dev/up.sh [--no-seed]
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PG_PORT="${ATHERA_PG_PORT:-55433}"
DB="${ATHERA_PG_DB:-athera_dev}"
API_PORT=5200
WEB_PORT=3200

ASSISTANT_ENABLED=0
if [[ -n "${ATHERA_ASSISTANT_MODEL_BASE_URL:-}" && -n "${ATHERA_ASSISTANT_MODEL_NAME:-}" ]]; then
  ASSISTANT_ENABLED=1
fi

for port in "$API_PORT" "$WEB_PORT"; do
  if lsof -nP -iTCP:"$port" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "Port $port already in use:" >&2
    lsof -nP -iTCP:"$port" -sTCP:LISTEN >&2
    exit 1
  fi
done

if [[ "$ASSISTANT_ENABLED" == 1 ]]; then
  ASSISTANT_PORT="${ATHERA_ASSISTANT_PORT:-5300}"
  if lsof -nP -iTCP:"$ASSISTANT_PORT" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "Port $ASSISTANT_PORT already in use:" >&2
    lsof -nP -iTCP:"$ASSISTANT_PORT" -sTCP:LISTEN >&2
    exit 1
  fi
fi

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
export ConnectionStrings__Operator="$base;Username=athera_operator;Password=${ATHERA_PG_OPERATOR_PASSWORD:-athera_dev_local_operator_pw}"
export OperatorConsole__Enabled=true
export OperatorConsole__CustomerAppBaseUrl="${OperatorConsole__CustomerAppBaseUrl:-http://127.0.0.1:3200}"

if [[ "$ASSISTANT_ENABLED" == 1 ]]; then
  export ATHERA_ASSISTANT_SERVICE_KEY="$(openssl rand -hex 32)"
  export Assistant__ServiceUrl="http://127.0.0.1:${ASSISTANT_PORT:-5300}"
  export Assistant__ServiceKey="$ATHERA_ASSISTANT_SERVICE_KEY"
fi

if [[ "${1:-}" == "--no-seed" ]]; then
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate
else
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate --seed-demo
fi

ASPNETCORE_URLS="http://127.0.0.1:$API_PORT" \
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-build --no-launch-profile &
API_PID=$!
ASSISTANT_PID=""
trap 'kill "$API_PID" ${ASSISTANT_PID:+"$ASSISTANT_PID"} 2>/dev/null || true' EXIT

if [[ "$ASSISTANT_ENABLED" == 1 ]]; then
  (cd "$ROOT_DIR/services/assistant" && uv run python -m athera_assistant) &
  ASSISTANT_PID=$!
fi

for _ in $(seq 1 60); do
  curl -sf "http://127.0.0.1:$API_PORT/api/health" >/dev/null 2>&1 && break
  sleep 1
done

echo "API:   http://127.0.0.1:$API_PORT"
echo "Web:   http://127.0.0.1:$WEB_PORT"
echo "Demo:  rina.utami@demo.athera.local / AtheraDemo!2026 (or set ATHERA_DEMO_PASSWORD)"
if [[ "$ASSISTANT_ENABLED" == 1 ]]; then
  echo "Ask Athera: http://127.0.0.1:${ASSISTANT_PORT:-5300}"
else
  echo "Ask Athera is off; set ATHERA_ASSISTANT_MODEL_BASE_URL and ATHERA_ASSISTANT_MODEL_NAME to turn it on."
fi

exec env ATHERA_API_UPSTREAM="http://127.0.0.1:$API_PORT" npm --prefix "$ROOT_DIR/apps/web" run dev
