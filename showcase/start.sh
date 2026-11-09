#!/usr/bin/env bash
# K.Fixer showcase: the whole application in Docker, in the background.
#
#   ./start.sh            build and start (or update) everything, wait until it is ready, print where to sign in
#   ./start.sh -stop      stop it; the database stays for the next start
#   ./start.sh -clean     stop it and delete the database and the built images (the next start seeds again)
#
# Optional: SHOWCASE_PORT (default 25080), SHOWCASE_REQUESTS (default 5000), JWT_KEY - see README.md.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

port="${SHOWCASE_PORT:-25080}"
url="http://localhost:$port"

usage() {
  sed -n '2,8p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
}

if ! docker info >/dev/null 2>&1; then
  echo "Docker is not running (or this user cannot use it)." >&2
  exit 1
fi

case "${1:-}" in
  "")
    echo "Building and starting the showcase (the first build takes a few minutes)..."
    if ! docker compose up --detach --build --wait; then
      echo >&2
      echo "The showcase did not start. Status and the last log lines:" >&2
      docker compose ps --all >&2
      docker compose logs --tail 30 >&2
      exit 1
    fi
    cat <<EOF

K.Fixer is running in the background.

  Sign in:   $url/login
  API docs:  $url/docs

  The sign-in page has a button for each role (no password). Or sign in with password fixer777 as
  admin, victoria@cme.com (company admin), anna@cme.com (technician), daniel@cme.com (resident).

  Logs:      docker compose logs -f api      (in $(pwd))
  Stop:      ./start.sh -stop
  Clean up:  ./start.sh -clean
EOF
    ;;
  -stop | --stop)
    docker compose down
    echo "Stopped. The database stays; ./start.sh starts it again."
    ;;
  -clean | --clean)
    docker compose down --volumes --remove-orphans --rmi local
    echo "Removed the containers, the database and the built images."
    ;;
  -h | --help)
    usage
    ;;
  *)
    echo "Unknown option: $1" >&2
    usage >&2
    exit 2
    ;;
esac
