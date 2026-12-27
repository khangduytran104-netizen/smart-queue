Push-Location "$PSScriptRoot/.."
try { dotnet run --project src/SmartQueue.Server --launch-profile http; exit $LASTEXITCODE }
finally { Pop-Location }
