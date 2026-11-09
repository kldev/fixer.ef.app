#!/usr/bin/env bash
# Checks the Angular client (web/) the way pre-push does: formatting (Prettier), a production build with strict
# templates, and the unit tests (Vitest, including the axe-core accessibility rules).
# Uses the Node.js version from web/.nvmrc when nvm is installed.
set -euo pipefail
cd "$(dirname "$0")/../web"

if [[ -s "${NVM_DIR:-$HOME/.nvm}/nvm.sh" ]]; then
  # shellcheck disable=SC1091
  source "${NVM_DIR:-$HOME/.nvm}/nvm.sh" >/dev/null
  nvm use >/dev/null
fi

[[ -d node_modules ]] || npm ci --no-audit --no-fund
npx prettier --check src e2e
npx ng build
npx ng test --watch=false
