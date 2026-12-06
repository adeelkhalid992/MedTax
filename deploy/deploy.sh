#!/usr/bin/env bash
set -euo pipefail

ENV_NAME="${1:-staging}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
LOCK_SCRIPT="${LOCK_SCRIPT:-/opt/apps/infrastructure/scripts/deploy-lock.sh}"

if [[ -x "$LOCK_SCRIPT" ]]; then
  "$LOCK_SCRIPT" check
fi

cd "$ROOT"
export IMAGE_TAG="${IMAGE_TAG:-${GITHUB_SHA:-latest}}"

load_env_file() {
  # Parse KEY=value literally (no bash expansion). Unquoted secrets may contain $, $(...), etc.
  local file="$1" line key val
  set -a
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    [[ -z "$line" || "$line" =~ ^[[:space:]]*# ]] && continue
    [[ "$line" != *=* ]] && continue
    key="${line%%=*}"
    val="${line#*=}"
    key="${key#"${key%%[![:space:]]*}"}"
    key="${key%"${key##*[![:space:]]}"}"
    if [[ "$val" =~ ^\"(.*)\"$ ]]; then
      val="${BASH_REMATCH[1]}"
    elif [[ "$val" =~ ^\'(.*)\'$ ]]; then
      val="${BASH_REMATCH[1]}"
    fi
    printf -v "$key" '%s' "$val"
    export "$key"
  done < "$file"
  set +a
}

if [[ -f ".env.${ENV_NAME}" ]]; then
  load_env_file ".env.${ENV_NAME}"
elif [[ -f ".env" ]]; then
  load_env_file ".env"
fi

if [[ -n "${MSSQL_SA_PASSWORD:-}" ]]; then
  MSSQL_SA_PASSWORD="$MSSQL_SA_PASSWORD" \
    "${BACKUP_SCRIPT:-$ROOT/scripts/backup-database.sh}" || true
fi

if [[ -f deploy/DEPLOYED_VERSION ]]; then
  cp deploy/DEPLOYED_VERSION deploy/PREVIOUS_VERSION
fi
echo "${IMAGE_TAG}" > deploy/DEPLOYED_VERSION

docker compose -f deploy/docker-compose.prod.yml build
docker compose -f deploy/docker-compose.prod.yml up -d --remove-orphans

sleep 10
docker compose -f deploy/docker-compose.prod.yml exec -T medtax-api curl -fsS http://localhost:8080/health/ready

if [[ -n "${SLACK_WEBHOOK_URL:-}" ]]; then
  curl -sS -X POST "$SLACK_WEBHOOK_URL" -H 'Content-type: application/json' \
    -d "{\"text\":\"medtax deployed tag ${IMAGE_TAG} (${ENV_NAME})\"}" || true
fi

echo "medtax deploy (${ENV_NAME}) complete. Tag=${IMAGE_TAG}"