Push-Location $PSScriptRoot
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    $lockedMode = if ($env:CI -or $env:TF_BUILD -or $env:APPVEYOR) { 'true' } else { 'false' }
    dotnet run --project build\Build.csproj "-p:RestoreLockedMode=$lockedMode" -- @args
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}