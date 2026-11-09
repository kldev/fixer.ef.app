#!/usr/bin/env bash
# Usage: scripts/add-migration.sh <Name>
# Generates an EF Core migration from the model in K.Fixer.Persistence (no running API or database needed) and its
# Liquibase changeset (db/changelog/migrations/<id>_<Name>.sql). Liquibase applies it (showcase/start.sh, deploy/deploy.sh)
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet tool restore >/dev/null
dotnet ef migrations add "$1" --project src/K.Fixer.Persistence --startup-project src/K.Fixer.Persistence --output-dir Migrations
scripts/migration-sql.sh
