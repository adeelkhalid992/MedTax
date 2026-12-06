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

if [[ -f ".env.${ENV_NAME}" ]]; then
  set -a
  # shellcheck disable=SC1090
  source ".env.${ENV_NAME}"
  set +a
elif [[ -f ".env" ]]; then
  set -a
  # shellcheck disable=SC1090
  source ".env"
  set +a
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