#!/usr/bin/env bash
# Shared by deploy.sh and remove.sh. Sourced, never run.
# Local development logins only - the shared stack hr-local is reachable from 127.0.0.1 only.

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

STACK="${SHARED_STACK:-hr-local}"
NETWORK="${SHARED_NETWORK:-lnet}"
INFRA_DIR="${SHARED_INFRA_DIR:-$HOME/_ProjektyStackAmbit/all.projects.infrastructure-swarm}"

DB=kfixer
DB_ROLE=kfixer_app
DB_PASSWORD=kfixer_app

IMAGE=kfixer:dev
SEED_IMAGE=kfixer-seed:dev
MIGRATE_IMAGE=kfixer-migrate:dev
CONTAINER=kfixer
# 6400: free among the apps on hr-local (Rostra 5300 ... Langschool 6200).
PORT="${KFIXER_PORT:-6400}"

# The access tokens' signing key: random, made once per machine, outside the repository.
KEY_FILE="${XDG_CONFIG_HOME:-$HOME/.config}/k-fixer/jwt-key"

task_container() {
    docker ps -q --filter "label=com.docker.swarm.service.name=${STACK}_$1" --filter status=running | head -n1
}

check_stack() {
    local missing=()
    docker network inspect "$NETWORK" >/dev/null 2>&1 || missing+=("network $NETWORK")
    [[ -n "$(task_container postgres)" ]] || missing+=("${STACK}_postgres")
    if ((${#missing[@]} > 0)); then
        echo "The shared infrastructure is not up:" >&2
        printf '  - %s\n' "${missing[@]}" >&2
        echo "Start it: cd $INFRA_DIR && ./install.sh" >&2
        exit 1
    fi
}

# psql through the task's local socket as the stack's superuser: no infrastructure password in this repository.
pg() {
    local container user
    container=$(task_container postgres)
    user=$(docker exec "$container" printenv POSTGRES_USER)
    docker exec -i -e PGOPTIONS='-c client_min_messages=warning' "$container" psql -q -v ON_ERROR_STOP=1 -U "$user" "$@"
}
