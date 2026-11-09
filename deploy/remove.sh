#!/usr/bin/env bash
# Stops K.Fixer's container; the database stays.
#   ./deploy/remove.sh            container only
#   ./deploy/remove.sh --purge    also the database kfixer, the role kfixer_app, the images and the signing key (asks first)
set -euo pipefail
# shellcheck source=deploy/lib.sh
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

docker rm -f "$CONTAINER" >/dev/null 2>&1 && echo "Container $CONTAINER removed." || echo "No container $CONTAINER."
[[ "${1:-}" == "--purge" ]] || exit 0

read -r -p "Drop the database $DB, the role $DB_ROLE, the images and the signing key? [y/N] " answer
[[ "$answer" == [yY] ]] || exit 0

check_stack
pg -d postgres -v db="$DB" -v role="$DB_ROLE" <<'SQL'
SELECT format('DROP DATABASE IF EXISTS %I WITH (FORCE)', :'db') \gexec
SELECT format('DROP ROLE IF EXISTS %I', :'role') \gexec
SQL
docker image rm "$IMAGE" "$SEED_IMAGE" "$MIGRATE_IMAGE" >/dev/null 2>&1 || true
rm -f "$KEY_FILE"
echo "Purged."
