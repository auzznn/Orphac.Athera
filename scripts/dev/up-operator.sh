#!/usr/bin/env bash
# Boot the local OPERATOR plane: API on :5400, web on :3300. This is the hidden
# console deployment — a separate process pair from the customer plane (up.sh).
# The access gate defaults to loopback-only in Development, so the console is
# unreachable from anything but this machine.
# Usage: scripts/dev/up-operator.sh
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PG_PORT="${ATHERA_PG_PORT:-55433}"
DB="${ATHERA_PG_DB:-athera_dev}"
API_PORT=5400
WEB_PORT=3300

for port in "$API_PORT" "$WEB_PORT"; do
  if lsof -nP -iTCP:"$port" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "Port $port already in use:" >&2
    lsof -nP -iTCP:"$port" -sTCP:LISTEN >&2
    exit 1
  fi
done

"$ROOT_DIR/scripts/dev/bootstrap-postgres.sh"

if [[ -z "${Security__DataProtection__CertificatePath:-}" || -z "${Security__DataProtection__KeyRingPath:-}" ]]; then
  DP_BASE="${ATHERA_DP_HOME:-$HOME/.athera/dp}"
  "$ROOT_DIR/scripts/dev/dp-setup.sh" >/dev/null
  export Security__DataProtection__CertificatePath="$DP_BASE/athera-dataprotection.pfx"
  export Security__DataProtection__CertificatePassword="$(cat "$DP_BASE/cert-password")"
  export Security__DataProtection__KeyRingPath="$DP_BASE/keyring"
fi

base="Host=127.0.0.1;Port=$PG_PORT;Database=$DB"
export ASPNETCORE_ENVIRONMENT=Development
export Athera__Plane=Operator
# The migrator credential is never in the running operator plane; it is only
# passed inline to the one-shot CLI command printed below.
migrator_connection="$base;Username=athera_migrator;Password=athera_dev_local_migrator_pw"
export ConnectionStrings__Runtime="$base;Username=athera_app;Password=athera_dev_local_app_pw"
export ConnectionStrings__Operator="$base;Username=athera_operator;Password=${ATHERA_PG_OPERATOR_PASSWORD:-athera_dev_local_operator_pw}"
export OperatorConsole__BaseUrl="http://127.0.0.1:$WEB_PORT"
export OperatorConsole__CustomerAppBaseUrl="${OperatorConsole__CustomerAppBaseUrl:-http://127.0.0.1:3200}"
# Loopback-only network gate; no proxy assertion in Development. Production
# deployments must configure OperatorConsole:Access — see docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md.
export OperatorConsole__Access__AllowedNetworks__0="127.0.0.1/32"
export OperatorConsole__Access__AllowedNetworks__1="::1/128"
# Browser origins and the passkey relying party are this plane's own web origin
# (appsettings.json lists only the customer app on :3200).
export Security__AllowedBrowserOrigins__0="http://127.0.0.1:$WEB_PORT"
export Security__AllowedBrowserOrigins__1="http://localhost:$WEB_PORT"
export Security__Passkeys__Origin="http://localhost:$WEB_PORT"

Urls="http://127.0.0.1:$API_PORT" \
  dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true' EXIT

for _ in $(seq 1 60); do
  curl -sf "http://127.0.0.1:$API_PORT/api/health" >/dev/null 2>&1 && break
  sleep 1
done

cat <<EOF2
Operator console API: http://127.0.0.1:$API_PORT
Operator console web: http://127.0.0.1:$WEB_PORT

No operator can sign in until one is provisioned by the deployment CLI, which
prints a one-time setup link. In a second terminal, from the repository root, run:

  ASPNETCORE_ENVIRONMENT=Development \\
  OperatorConsole__BaseUrl=http://127.0.0.1:$WEB_PORT \\
  ConnectionStrings__Migrator="$migrator_connection" \\
  Security__DataProtection__CertificatePath="$Security__DataProtection__CertificatePath" \\
  Security__DataProtection__CertificatePassword="\$(cat ${ATHERA_DP_HOME:-\$HOME/.athera/dp}/cert-password)" \\
  Security__DataProtection__KeyRingPath="$Security__DataProtection__KeyRingPath" \\
  dotnet run --project src/Orphac.Athera.Api --no-launch-profile -- \\
    --create-operator you@example.com --name "Your Name" --role SUPER_ADMIN

The setup link appears once in that command's output; keep it out of logs.
EOF2

cd "$ROOT_DIR/apps/web"
exec env ATHERA_PLANE=operator ATHERA_API_UPSTREAM="http://127.0.0.1:$API_PORT" NEXT_DIST_DIR=".next/operator-dev" npx --no-install next dev --port "$WEB_PORT" --hostname 127.0.0.1
