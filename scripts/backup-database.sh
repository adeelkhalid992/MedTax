#!/usr/bin/env bash
# Back up MedTax_Staging via shared erp-sqlserver (3m-platform).
set -euo pipefail

INFRA_DIR="${AMLOGICS_INFRA_DIR:-/opt/apps/infrastructure}"
BACKUP_SH="${INFRA_DIR}/scripts/backup.sh"

if [[ ! -x "$BACKUP_SH" && -f "$BACKUP_SH" ]]; then
  chmod +x "$BACKUP_SH" 2>/dev/null || true
fi

if [[ -z "${MSSQL_SA_PASSWORD:-}" ]] && [[ -f "${INFRA_DIR}/shared/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "${INFRA_DIR}/shared/.env"
  set +a
fi

: "${MSSQL_SA_PASSWORD:?Set MSSQL_SA_PASSWORD or configure ${INFRA_DIR}/shared/.env}"

exec env MSSQL_SA_PASSWORD="$MSSQL_SA_PASSWORD" bash "$BACKUP_SH" medtax