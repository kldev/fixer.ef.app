#!/usr/bin/env bash
# Deploys K.Fixer on the shared local infrastructure: the Docker Swarm stack "hr-local" (overlay network lnet).
#   PostgreSQL  role kfixer_app (LOGIN, not a superuser) owning the database kfixer; Liquibase (db/) as that role
#   Seed        K.Fixer.Seed once: reference data, plus demo data unless --no-demo (5000 maintenance requests,
#               KFIXER_REQUESTS)
#   Demo        one-click sign-in as each role on the sign-in page (DemoSignIn), off with --no-demo
#   API         image kfixer:dev (API + Angular client), container kfixer on lnet, http://127.0.0.1:6400
# Idempotent: running it again applies only new changesets, adds missing seed rows and recreates the container
# (data stays). psql runs through `docker exec` on the postgres task: no infrastructure password here.
#
#   ./deploy/deploy.sh               everything (with demo accounts, password fixer777)
#   ./deploy/deploy.sh --no-demo     reference data only
#   ./deploy/deploy.sh --db-only     database, migrations and seed only (with `dotnet run`)
#   KFIXER_PORT=6401 ./deploy/deploy.sh
set -euo pipefail
# shellcheck source=deploy/lib.sh
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

demo=true db_only=false
for arg in "$@"; do
    case "$arg" in
        --no-demo) demo=false ;;
        --db-only) db_only=true ;;
        *) echo "Unknown option: $arg" >&2; exit 2 ;;
    esac
done

check_stack

# The app's own role and database - never the stack's superuser for the app or the migrations (the cluster is shared).
pg -d postgres -v role="$DB_ROLE" -v password="$DB_PASSWORD" -v db="$DB" <<'SQL'
SELECT format('CREATE ROLE %I LOGIN', :'role') WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'role') \gexec
SELECT format('ALTER ROLE %I LOGIN PASSWORD %L', :'role', :'password') \gexec
SELECT format('CREATE DATABASE %I OWNER %I', :'db', :'role') WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = :'db') \gexec
SQL
pg -d "$DB" -v role="$DB_ROLE" <<'SQL'
SELECT format('ALTER SCHEMA public OWNER TO %I', :'role') \gexec
SQL

echo "Building images..."
docker build -q -t "$MIGRATE_IMAGE" "$REPO_DIR/db" >/dev/null
docker build -q -t "$SEED_IMAGE" -f "$REPO_DIR/Dockerfile.seed" "$REPO_DIR" >/dev/null
$db_only || docker build -q -t "$IMAGE" -f "$REPO_DIR/Dockerfile" "$REPO_DIR" >/dev/null

# Secrets go in as `-e NAME` (the value from this process's environment), never as an argument on the command line.
export LIQUIBASE_COMMAND_PASSWORD="$DB_PASSWORD"
docker run --rm --network "$NETWORK" \
    -e LIQUIBASE_COMMAND_URL="jdbc:postgresql://postgres:5432/$DB" \
    -e LIQUIBASE_COMMAND_USERNAME="$DB_ROLE" -e LIQUIBASE_COMMAND_PASSWORD \
    -e LIQUIBASE_LOG_LEVEL=WARNING \
    "$MIGRATE_IMAGE" 2>&1 | grep -E '^(Run|Previously run):|ERROR' || true
echo "PostgreSQL: database $DB up to date."

export ConnectionStrings__Main="Host=postgres;Port=5432;Database=$DB;Username=$DB_ROLE;Password=$DB_PASSWORD"
# Its output only on failure (Npgsql's "libgssapi_krb5.so.2" note on the runtime image is harmless).
if ! seed_log=$(docker run --rm --network "$NETWORK" -e ConnectionStrings__Main -e Seed__Showcase="$demo" \
    -e Seed__MaintenanceRequests="${KFIXER_REQUESTS:-5000}" \
    "$SEED_IMAGE" 2>&1); then
    printf '%s\n' "$seed_log" >&2
    echo "Seed failed." >&2
    exit 1
fi
echo "Seed: reference data$($demo && echo ' and demo data') in place."

if $db_only; then
    echo "dotnet run: ConnectionStrings__Main=\"Host=127.0.0.1;Port=5432;Database=$DB;Username=$DB_ROLE;Password=$DB_PASSWORD\""
    exit 0
fi

if [[ ! -s "$KEY_FILE" ]]; then
    mkdir -p "$(dirname "$KEY_FILE")"
    # head ends the pipe itself: no SIGPIPE under pipefail.
    (umask 077 && head -c 48 /dev/urandom | base64 | tr -d '/+=\n' >"$KEY_FILE")
fi
export Jwt__Key
Jwt__Key=$(<"$KEY_FILE")

docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$CONTAINER" --restart unless-stopped --network "$NETWORK" --memory 512m \
    -p "127.0.0.1:$PORT:8080" \
    -e ConnectionStrings__Main -e Jwt__Key \
    -e ASPNETCORE_ENVIRONMENT=Production -e ScalarVisible=true -e DemoSignIn__Enabled="$demo" \
    --health-cmd 'curl -fsS http://localhost:8080/health/ready || exit 1' \
    --health-interval 10s --health-timeout 5s --health-retries 10 --health-start-period 20s \
    "$IMAGE" >/dev/null

state=missing
for _ in $(seq 1 60); do
    state=$(docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{end}}' "$CONTAINER" 2>/dev/null) || state=missing
    [[ "$state" == healthy ]] && break
    sleep 2
done
[[ "$state" == healthy ]] || { echo "$CONTAINER is $state - docker logs $CONTAINER" >&2; exit 1; }
echo "K.Fixer: http://127.0.0.1:$PORT  (API reference: /docs, readiness: /health/ready)"
$demo && echo "Demo: buttons on the sign-in page, or password fixer777 for admin, victoria@cme.com, anna@cme.com, daniel@cme.com"
