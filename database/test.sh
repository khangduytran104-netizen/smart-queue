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
