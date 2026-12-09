#!/usr/bin/env bash
# Pornește containerele, cele trei API-uri și interfața de test. Ctrl+C le oprește pe toate.
# Interfața: http://localhost:5100
set -euo pipefail
cd "$(dirname "$0")"

docker compose up -d
dotnet build StudySpaces.slnx

projects=(
  Reservations/StudySpaces.Reservations.Api
  Approvals/StudySpaces.Approvals.Api
  Usage/StudySpaces.Usage.Api
  Web/StudySpaces.Web
)

# La ieșire (inclusiv Ctrl+C) oprește tot grupul de procese pornit de script.
trap 'trap - EXIT; kill 0' EXIT INT TERM

for project in "${projects[@]}"; do
  name=$(basename "$project" | sed 's/^StudySpaces\.//')
  dotnet run --no-build --project "$project" 2>&1 | sed -u "s/^/[$name] /" &
done

echo "Interfața: http://localhost:5100  (Ctrl+C oprește tot)"
wait
