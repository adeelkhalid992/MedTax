#!/usr/bin/env bash
# Applies database/migrations/*.sql to SQL Server (local Docker or CI service container).
set -euo pipefail

SERVER="${SERVER:-127.0.0.1,14335}"
DATABASE="${DATABASE:-MedTax}"
SA_PASSWORD="${SA_PASSWORD:-YourStrong!Passw0rd}"
INCLUDE_OPTIONAL_SEEDS="${INCLUDE_OPTIONAL_SEEDS:-1}"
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

record_migration_history() {
  local db="$1"
  local script_name="$2"
  local escaped="${script_name//\'/\'\'}"
  run_sql "${db}" "IF OBJECT_ID(N'dbo.__MedTaxMigrations', N'U') IS NULL BEGIN CREATE TABLE dbo.__MedTaxMigrations (ScriptName NVARCHAR(260) NOT NULL CONSTRAINT PK___MedTaxMigrations PRIMARY KEY, AppliedAtUtc DATETIME2 NOT NULL CONSTRAINT DF___MedTaxMigrations_AppliedAtUtc DEFAULT SYSUTCDATETIME()); END IF NOT EXISTS (SELECT 1 FROM dbo.__MedTaxMigrations WHERE ScriptName = N'${escaped}') INSERT INTO dbo.__MedTaxMigrations (ScriptName) VALUES (N'${escaped}');"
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
  base="$(basename "$file")"
  if [[ "${INCLUDE_OPTIONAL_SEEDS}" == "0" ]] && [[ "$base" == "014_dashboard_sample_data.sql" ]]; then
    echo "Skipping optional seed ${base} (INCLUDE_OPTIONAL_SEEDS=0)."
    continue
  fi
  echo "Applying ${base}..."
  run_file "${DATABASE}" "${file}"
  record_migration_history "${DATABASE}" "${base}"
done

echo "Migrations applied to ${DATABASE} on ${SERVER}."