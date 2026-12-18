#!/usr/bin/env bash
# Regenerates the Angular API client: OpenAPI document from the API build (web/openapi/k-fixer-api.json),
# then orval (web/src/app/api). Run after any change to the API contract and commit both.
set -euo pipefail
cd "$(dirname "$0")/.."

# The generator starts the host only to describe it (Program.cs skips the database for GetDocument.Insider):
# the placeholders satisfy the start-up checks, nothing connects.
ConnectionStrings__Main="Host=localhost;Database=openapi" \
  Jwt__Key="openapi-document-generation-only-0123456789" \
  dotnet build src/K.Fixer.Api --nologo -v q -p:OpenApiGenerateDocuments=true

cd web
npx orval --config orval.config.ts
npx prettier --write --log-level warn src/app/api
