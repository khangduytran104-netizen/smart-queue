Push-Location "$PSScriptRoot/.."
try { dotnet build SmartQueue.sln; exit $LASTEXITCODE }
finally { Pop-Location }
