#!/usr/bin/env bash
# Applies database/migrations/*.sql to SQL Server (local Docker or CI service container).
set -euo pipefail

SERVER="${SERVER:-127.0.0.1,14334}"
DATABASE="${DATABASE:-MedTax}"
SA_PASSWORD="${SA_PASSWORD:-YourStrong!Passw0rd}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
MIGRATIONS="${ROOT}/database/migrations"

SQLCMD="${SQLCMD:-sqlcmd}"
if [[ -x /opt/mssql-tools18/bin/sqlcmd ]]; then
  SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
fi

run_sql() {
  local db="${1:-master}"
  shift
  "${SQLCMD}" -S "${SERVER}" -U sa -P "${SA_PASSWORD}" -C -d "${db}" -Q "$*"
}

run_file() {
  local db="$1"
  local file="$2"
  "${SQLCMD}" -S "${SERVER}" -U sa -P "${SA_PASSWORD}" -C -d "${db}" -i "${file}"
}

echo "Creating database ${DATABASE} if missing..."
run_sql master "IF DB_ID(N'${DATABASE}') IS NULL CREATE DATABASE [${DATABASE}];"

for file in "${MIGRATIONS}"/*.sql; do
  [[ -f "$file" ]] || continue
  echo "Applying $(basename "$file")..."
  run_file "${DATABASE}" "${file}"
done

echo "Migrations applied to ${DATABASE} on ${SERVER}."