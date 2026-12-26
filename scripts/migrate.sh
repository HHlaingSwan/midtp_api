#!/usr/bin/env bash
set -euo pipefail

cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."

dotnet tool restore
printf '%s\n' 'Applying unified AppDbContext migrations...'
dotnet ef database update --project src/DBAccess/Idtp.DBAccess.csproj --startup-project src/Controller/Idtp.Controller.csproj
printf '%s\n' 'All backend migrations applied successfully.'
