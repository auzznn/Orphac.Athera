#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

if [[ -z "${Security__DataProtection__CertificatePath:-}" || -z "${Security__DataProtection__KeyRingPath:-}" ]]; then
  dp_base="${ATHERA_DP_HOME:-$HOME/.athera/dp}"
  "$ROOT_DIR/scripts/dev/dp-setup.sh" >/dev/null
  export Security__DataProtection__CertificatePath="$dp_base/athera-dataprotection.pfx"
  export Security__DataProtection__CertificatePassword="$(cat "$dp_base/cert-password")"
  export Security__DataProtection__KeyRingPath="$dp_base/keyring"
fi

unset ATHERA_DEV_CONSOLE_E2E
unset ATHERA_OPERATOR_CONSOLE_E2E

dev_console=0
operator_console=0
prepare_only=0
while [[ "${1:-}" == --dev-console || "${1:-}" == --prepare-dev-console || "${1:-}" == --operator-console ]]; do
  if [[ "$1" == --dev-console ]]; then dev_console=1; elif [[ "$1" == --operator-console ]]; then operator_console=1; else dev_console=1; prepare_only=1; fi
  shift
done

if [[ -n "${ATHERA_E2E_DB+x}" ]]; then
  echo 'e2e:fresh allocates its own database; unset ATHERA_E2E_DB' >&2
  exit 2
fi
db="athera_e2e_$(date -u +%Y%m%d%H%M%S)_$$"
port="${ATHERA_PG_PORT:-55433}"
[[ "$port" =~ ^[0-9]{1,5}$ ]] || { echo 'Invalid local PostgreSQL port' >&2; exit 2; }
admin="${ATHERA_PG_ADMIN_USER:-athera_dev_admin}"
admin_pw="${ATHERA_PG_ADMIN_PASSWORD:-athera_dev_local_admin_pw}"
run_psql() {
  local target="$1"; shift
  if command -v psql >/dev/null 2>&1; then
    PGPASSWORD="$admin_pw" psql -X -h 127.0.0.1 -p "$port" -U "$admin" -d "$target" -v ON_ERROR_STOP=1 "$@"
  else
    [[ "$(docker port athera-greenfield-pg 5432/tcp)" == "127.0.0.1:$port" ]] || { echo 'Local PostgreSQL port mapping mismatch' >&2; return 1; }
    PGPASSWORD="$admin_pw" docker exec -i -e PGPASSWORD athera-greenfield-pg psql -X -U "$admin" -d "$target" -v ON_ERROR_STOP=1 "$@"
  fi
}
run_psql postgres <<SQL
CREATE DATABASE "$db" OWNER athera_migrator;
REVOKE ALL ON DATABASE "$db" FROM PUBLIC;
GRANT CONNECT ON DATABASE "$db" TO athera_app;
GRANT CONNECT ON DATABASE "$db" TO athera_operator;
SQL
run_psql "$db" -c 'REVOKE CREATE ON SCHEMA public FROM PUBLIC;'
printf 'Fresh local database (retained for inspection): %s\n' "$db"
base="Host=127.0.0.1;Port=$port;Database=$db"
migrator_pw="${ATHERA_PG_MIGRATOR_PASSWORD:-athera_dev_local_migrator_pw}"
app_pw="${ATHERA_PG_APP_PASSWORD:-athera_dev_local_app_pw}"
migrator_connection="$base;Username=athera_migrator;Password=\"${migrator_pw//\"/\"\"}\""
runtime_connection="$base;Username=athera_app;Password=\"${app_pw//\"/\"\"}\""
operator_pw="${ATHERA_PG_OPERATOR_PASSWORD:-athera_dev_local_operator_pw}"
operator_connection="$base;Username=athera_operator;Password=\"${operator_pw//\"/\"\"}\""
export ATHERA_DEMO_PASSWORD="${ATHERA_DEMO_PASSWORD:-AtheraDemo!2026}"
if (( dev_console )); then
  operator_pw_file="${ATHERA_DEV_OPERATOR_PASSWORD_FILE:-$HOME/.athera/dev-console-password}"
  if [[ ! -s "$operator_pw_file" ]]; then
    mkdir -p "$(dirname "$operator_pw_file")"
    (umask 077; set -o noclobber; printf 'Aa!%s' "$(openssl rand -hex 24)" > "$operator_pw_file")
  fi
  export DevConsole__Enabled=true
  ASPNETCORE_ENVIRONMENT=Development DevConsole__Enabled=true ATHERA_DEV_OPERATOR_PASSWORD="$(cat "$operator_pw_file")" ConnectionStrings__Migrator="$migrator_connection" dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate --seed-demo
else
  export DevConsole__Enabled=false
  ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__Migrator="$migrator_connection" dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --migrate --seed-demo
fi
export ConnectionStrings__Runtime="$runtime_connection"

if (( operator_console )); then
  export ConnectionStrings__Operator="$operator_connection"
  ops_web_port="${ATHERA_OPS_WEB_PORT:-3300}"
  operator_console_pw_file="${ATHERA_OPERATOR_CONSOLE_PASSWORD_FILE:-$HOME/.athera/operator-console-password}"
  if [[ ! -s "$operator_console_pw_file" ]]; then
    mkdir -p "$(dirname "$operator_console_pw_file")"
    (umask 077; set -o noclobber; printf 'Aa!%s' "$(openssl rand -hex 24)" > "$operator_console_pw_file")
  fi
  operator_cli_output="$(mktemp)"
  ASPNETCORE_ENVIRONMENT=Development OperatorConsole__BaseUrl="http://127.0.0.1:${ops_web_port}" OperatorConsole__CustomerAppBaseUrl="http://127.0.0.1:${ATHERA_WEB_PORT:-3200}" ConnectionStrings__Migrator="$migrator_connection" dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --create-operator sales.operator@demo.athera.local --name "Sales Operator" > "$operator_cli_output" 2>&1
  cat "$operator_cli_output" | sed 's/#token=.*/#token=REDACTED/'
  setup_token="$(sed -n 's/.*#token=\([^[:space:]]*\).*/\1/p' "$operator_cli_output" | head -1)"
  rm -f "$operator_cli_output"
  if [[ -z "$setup_token" ]]; then
    echo "Operator CLI did not print a setup link." >&2
    exit 1
  fi
  operator_token_file="${ATHERA_OPERATOR_SETUP_TOKEN_FILE:-$HOME/.athera/operator-setup-token}"
  (umask 077; printf '%s' "$setup_token" > "$operator_token_file")
  # This sandbox's operator is passwordless again; drop any credentials cached for a previous sandbox.
  rm -f "${ATHERA_OPERATOR_E2E_PASSWORD_FILE:-$HOME/.athera/operator-e2e-password}" "${ATHERA_OPERATOR_E2E_TOTP_FILE:-$HOME/.athera/operator-e2e-totp-key}"

  # Additional operators for the S50 team flows: a second super admin (approval flow)
  # and a Sales reader (read-only assertions). Each gets its own token/credential cache suffix.
  create_extra_operator() {
    local email="$1" display="$2" role="$3" suffix="$4"
    local out token_file token
    out="$(mktemp)"
    ASPNETCORE_ENVIRONMENT=Development OperatorConsole__BaseUrl="http://127.0.0.1:${ops_web_port}" OperatorConsole__CustomerAppBaseUrl="http://127.0.0.1:${ATHERA_WEB_PORT:-3200}" ConnectionStrings__Migrator="$migrator_connection" dotnet run --project "$ROOT_DIR/src/Orphac.Athera.Api" --no-launch-profile -- --create-operator "$email" --name "$display" --role "$role" > "$out" 2>&1
    token="$(sed -n 's/.*#token=\([^[:space:]]*\).*/\1/p' "$out" | head -1)"
    rm -f "$out"
    if [[ -z "$token" ]]; then
      echo "Operator CLI did not print a setup link for $email." >&2
      exit 1
    fi
    token_file="$HOME/.athera/operator${suffix}-setup-token"
    (umask 077; printf '%s' "$token" > "$token_file")
    rm -f "$HOME/.athera/operator${suffix}-e2e-password" "$HOME/.athera/operator${suffix}-e2e-totp-key"
  }
  create_extra_operator boss.operator@demo.athera.local "Boss Operator" SUPER_ADMIN "-b"
  create_extra_operator reader.operator@demo.athera.local "Reader Operator" SALES "-c"
fi

if (( prepare_only )); then
  cat <<EOF2
Prepared development-console sandbox: $db
PostgreSQL loopback endpoint: 127.0.0.1:$port
Owner startup guide: docs/evidence/S02/dev-console/README.md
Next commands: follow "Restart the same retained sandbox after reboot" in that guide, substituting this sandbox ID. The guide never prints connection strings or passwords.
EOF2
  exit 0
fi

web_port="${ATHERA_WEB_PORT:-3200}"
export PLAYWRIGHT_BASE_URL="http://127.0.0.1:$web_port"
if (( dev_console )); then
  export ATHERA_DEV_CONSOLE_E2E=1
fi
if (( operator_console )); then
  export ATHERA_OPERATOR_CONSOLE_E2E=1
fi
exec env -u ATHERA_DEV_OPERATOR_PASSWORD -u ConnectionStrings__Migrator -u ATHERA_PG_MIGRATOR_PASSWORD -u ATHERA_PG_ADMIN_PASSWORD -u ATHERA_PG_APP_PASSWORD -u ATHERA_PG_OPERATOR_PASSWORD npm --prefix "$ROOT_DIR/apps/web" run e2e -- "$@"
