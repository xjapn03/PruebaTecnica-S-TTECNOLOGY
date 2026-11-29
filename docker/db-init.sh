#!/usr/bin/env bash
set -euo pipefail

: "${MSSQL_SA_PASSWORD:?MSSQL_SA_PASSWORD is required}"
: "${MSSQL_APP_PASSWORD:?MSSQL_APP_PASSWORD is required}"
: "${SQLSERVER_HOST:=sqlserver}"

SQLCMD=/opt/mssql-tools18/bin/sqlcmd

echo "Waiting for SQL Server at ${SQLSERVER_HOST}..."

for attempt in $(seq 1 30); do
  if "$SQLCMD" -S "$SQLSERVER_HOST" -U sa -P "$MSSQL_SA_PASSWORD" -C -Q "SELECT 1" >/dev/null 2>&1; then
    break
  fi

  if [[ "$attempt" -eq 30 ]]; then
    echo "SQL Server did not become ready in time." >&2
    exit 1
  fi

  sleep 2
done

echo "Applying database.sql..."

"$SQLCMD" -S "$SQLSERVER_HOST" -U sa -P "$MSSQL_SA_PASSWORD" -C -b -i /scripts/database.sql

echo "Provisioning the application login..."

"$SQLCMD" -S "$SQLSERVER_HOST" -U sa -P "$MSSQL_SA_PASSWORD" -C -b \
  -v APP_PASSWORD="$MSSQL_APP_PASSWORD" \
  -i /scripts/create-app-login.sql

echo "Database initialization completed."
