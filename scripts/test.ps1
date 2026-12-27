Push-Location "$PSScriptRoot/.."
try { dotnet test SmartQueue.sln; exit $LASTEXITCODE }
finally { Pop-Location }
