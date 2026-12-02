[CmdletBinding()]
param(
    [switch]$UpdateLocks
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$solution = Join-Path $repositoryRoot 'FPCGovInfo.sln'

function Invoke-Step {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][scriptblock]$Action
    )

    Write-Host "`n==> $Name" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -notin @(0, $null)) {
        throw "A etapa '$Name' terminou com o código $LASTEXITCODE."
    }
}

Push-Location $repositoryRoot
try {
    Invoke-Step 'Validando estrutura do repositório' {
        & (Join-Path $PSScriptRoot 'Test-Repository.ps1')
    }

    Invoke-Step 'Restaurando dependências' {
        if ($UpdateLocks) {
            dotnet restore $solution --force-evaluate
        }
        else {
            dotnet restore $solution --locked-mode
        }
    }

    Invoke-Step 'Verificando formatação' {
        dotnet format $solution --no-restore --verify-no-changes
    }

    Invoke-Step 'Compilando Release sem avisos' {
        dotnet build $solution --configuration Release --no-restore
    }

    Invoke-Step 'Executando testes automatizados' {
        dotnet test $solution --configuration Release --no-build --no-restore
    }

    Write-Host "`nHarness concluído com sucesso." -ForegroundColor Green
}
finally {
    Pop-Location
}
