#!/usr/bin/env bash
set -euo pipefail
export MSSQL_SA_PASSWORD="Sq1!$(openssl rand -hex 24)"
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
container=$(docker run -d -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD mcr.microsoft.com/mssql/server:2022-latest)
trap 'docker rm -f "$container" >/dev/null' EXIT
docker cp database "$container":/tmp/
sql() {
    docker exec -w /tmp -e SQLCMDPASSWORD "$container" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b "$@"
}
for i in {1..60}; do
    if sql -l 2 -Q 'SELECT 1' >/dev/null 2>&1; then break; fi
    sleep 2
done
for run in 1 2; do
    sql -i database/setup.sql
    sql -i database/seed.sql
done
sql -i database/test.sql

# Linux Docker bridge on GitHub Actions. Do not expose SQL Server to the LAN.
if [[ ${1:-} == --api ]]; then
    host=$(docker inspect -f '{{.NetworkSettings.Networks.bridge.IPAddress}}' "$container")
    export ConnectionStrings__SmartQueue="Server=$host;Database=SmartQueueDB;User ID=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True"
    dotnet src/SmartQueue.Server/bin/Release/net10.0/SmartQueue.Server.dll --urls http://127.0.0.1:5189 &
    pid=$!
    trap 'kill "$pid" 2>/dev/null || true; docker rm -f "$container" >/dev/null' EXIT
    curl -fsS --retry 10 --retry-connrefused --retry-delay 1 http://127.0.0.1:5189/api/v1/health | grep -Fx READY
    curl -fsS http://127.0.0.1:5189/api/v1/services | grep -F DV01
fi
