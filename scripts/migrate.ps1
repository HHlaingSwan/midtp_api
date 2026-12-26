$ErrorActionPreference = 'Stop'

Push-Location (Join-Path $PSScriptRoot '..')
try {
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    Write-Host 'Applying unified AppDbContext migrations...'
    & dotnet ef database update --project src/DBAccess/Idtp.DBAccess.csproj --startup-project src/Controller/Idtp.Controller.csproj
    if ($LASTEXITCODE -ne 0) { throw 'EF Core database update failed.' }

    Write-Host 'All backend migrations applied successfully.'
}
finally {
    Pop-Location
}
