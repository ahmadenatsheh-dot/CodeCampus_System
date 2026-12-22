#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
: "${CODECAMPUS_TEST_MYSQL:?Local MySQL connection string without database required}"
mkdir -p test-output
export ASPNETCORE_ENVIRONMENT=Development Academic__StudentDomains__0=students.example.edu
export TEMP_PASSWORD="$(openssl rand -hex 24)" Jwt__Key="$(openssl rand -hex 48)"
export ConnectionStrings__Connection="${CODECAMPUS_TEST_MYSQL%;};Database=cc_ui_$(openssl rand -hex 6)"
export Media__Directory="$PWD/test-output/$(openssl rand -hex 8)" Smtp__Host=127.0.0.1 Smtp__Username=test@campus.edu Smtp__Password=local Smtp__Port=25544 Smtp__EnableSsl=false
dotnet build CodeCampus.slnx -c Release -m:1
dotnet run -c Release --project tests/Seed
run_api(){
  (cd CodeCampus.API && ASPNETCORE_URLS=http://127.0.0.1:$1 exec dotnet bin/Release/net10.0/CodeCampus.API.dll) >"test-output/api-$1.log" 2>&1 &
  pids+=("$!")
}
pids=()
trap 'for pid in "${pids[@]}"; do kill "$pid" || true; done' EXIT
run_api 5277
run_api 5278
for port in 5277 5278; do
  curl --fail --retry 20 --retry-connrefused --retry-delay 1 "http://127.0.0.1:$port/ready"
done
python3 "tests/${CAMPUS_SUITE:-browser}.py"
