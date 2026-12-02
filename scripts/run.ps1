[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

Push-Location $repositoryRoot
try {
    dotnet run --project FPCGovInfo.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "O aplicativo terminou com o código $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
