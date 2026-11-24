#!/usr/bin/env bash
# Provisions the local developer Data Protection material for Orphac Athera:
#   - a private self-signed RSA wrapping certificate (PFX) under the user's
#     application data directory, protected by a generated local password
#   - a separate durable key ring directory
# Existing files are never overwritten; re-running prints the config to export.
# Usage: scripts/dev/dp-setup.sh, then export the printed variables.
set -euo pipefail

BASE="${ATHERA_DP_HOME:-$HOME/.athera/dp}"
CERT="$BASE/athera-dataprotection.pfx"
RING="$BASE/keyring"
PW_FILE="$BASE/cert-password"

umask 077
mkdir -p "$BASE" "$RING"

if [[ -e "$CERT" ]]; then
  echo "Certificate already exists at $CERT — leaving untouched." >&2
else
  command -v openssl >/dev/null 2>&1 || {
    echo "openssl is required to provision the development certificate." >&2
    exit 1
  }

  if [[ -e "$PW_FILE" ]]; then
    echo "Password file already exists at $PW_FILE but certificate is missing." >&2
    echo "Delete $PW_FILE to regenerate, or restore the matching certificate." >&2
    exit 1
  fi

  openssl rand -hex 32 > "$PW_FILE"
  chmod 600 "$PW_FILE"

  tmpdir="$(mktemp -d)"
  trap 'rm -rf "$tmpdir"' EXIT
  openssl req -x509 -newkey rsa:2048 -nodes \
    -keyout "$tmpdir/dp.key" -out "$tmpdir/dp.pem" -days 730 \
    -subj "/CN=athera-dataprotection-dev" 2>/dev/null
  openssl pkcs12 -export -out "$CERT" \
    -inkey "$tmpdir/dp.key" -in "$tmpdir/dp.pem" \
    -password "file:$PW_FILE" 2>/dev/null
  rm -rf "$tmpdir"
  trap - EXIT
  chmod 600 "$CERT"
fi

cat <<EOF
Provisioned Data Protection material (never commit these files):
  Certificate: $CERT
  Key ring:    $RING
  Password:    stored in $PW_FILE (mode 600)

Export before running the API outside --export-openapi mode:
  export Security__DataProtection__CertificatePath="$CERT"
  export Security__DataProtection__CertificatePassword="\$(cat "$PW_FILE")"
  export Security__DataProtection__KeyRingPath="$RING"
EOF
