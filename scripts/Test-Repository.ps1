[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$failures = [System.Collections.Generic.List[string]]::new()

function Add-Failure {
    param([Parameter(Mandatory)][string]$Message)
    $failures.Add($Message)
}

$requiredFiles = @(
    'AGENTS.md',
    'README.md',
    'docs/index.md',
    'docs/ARCHITECTURE.md',
    'docs/PRODUCT.md',
    'docs/QUALITY_SCORE.md',
    'docs/RELIABILITY.md',
    'docs/SECURITY.md',
    'docs/exec-plans/README.md',
    'docs/exec-plans/tech-debt-tracker.md'
)

foreach ($relativePath in $requiredFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $repositoryRoot $relativePath) -PathType Leaf)) {
        Add-Failure "Documento obrigatório ausente: $relativePath"
    }
}

$agentsPath = Join-Path $repositoryRoot 'AGENTS.md'
if ((Test-Path -LiteralPath $agentsPath) -and (Get-Content -LiteralPath $agentsPath).Count -gt 120) {
    Add-Failure 'AGENTS.md deve ser um mapa com no máximo 120 linhas; mova detalhes para docs/.'
}

$sourceDirectories = @('API', 'Models', 'Presentation', 'Services', 'ViewModels')
$sourceFiles = foreach ($directory in $sourceDirectories) {
    Get-ChildItem -LiteralPath (Join-Path $repositoryRoot $directory) -Filter '*.cs' -File -Recurse
}
$sourceFiles += Get-ChildItem -LiteralPath $repositoryRoot -Filter '*.xaml.cs' -File

foreach ($file in $sourceFiles) {
    $relativePath = $file.FullName.Substring($repositoryRoot.Length + 1)
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $lineCount = (Get-Content -LiteralPath $file.FullName).Count

    if ($lineCount -gt 400) {
        Add-Failure "$relativePath tem $lineCount linhas; divida responsabilidades antes de ampliar o arquivo."
    }

    if ($content -match 'catch\s*(\([^)]*\))?\s*\{\s*\}') {
        Add-Failure "$relativePath contém um catch vazio; propague, registre ou apresente a falha."
    }
}

foreach ($file in Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'Models') -Filter '*.cs' -File -Recurse) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    if ($content -match 'System\.Windows|System\.Net\.Http|FPCGovInfo\.(Api|Services)') {
        Add-Failure "Models/$($file.Name) depende de infraestrutura ou UI; Models deve permanecer independente."
    }
}

foreach ($directory in @('API', 'Services')) {
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $repositoryRoot $directory) -Filter '*.cs' -File -Recurse) {
        if ((Get-Content -LiteralPath $file.FullName -Raw) -match 'System\.Windows') {
            Add-Failure "$directory/$($file.Name) depende de WPF; somente a camada de UI pode usar System.Windows."
        }
    }
}

foreach ($file in Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'ViewModels') -Filter '*.cs' -File -Recurse) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    if ($content -match 'System\.Windows(?!\.Input)') {
        Add-Failure "ViewModels/$($file.Name) depende de WPF; ViewModels só pode usar ICommand da biblioteca base."
    }
}

$markdownFiles = Get-ChildItem -LiteralPath $repositoryRoot -Filter '*.md' -File -Recurse |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$linkPattern = '\[[^\]]+\]\((?!https?://|mailto:|#)(?<target>[^)#]+)(?:#[^)]+)?\)'

foreach ($file in $markdownFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($match in [regex]::Matches($content, $linkPattern)) {
        $target = $match.Groups['target'].Value.Trim('<', '>')
        $resolvedTarget = Join-Path $file.DirectoryName $target
        if (-not (Test-Path -LiteralPath $resolvedTarget)) {
            $relativePath = $file.FullName.Substring($repositoryRoot.Length + 1)
            Add-Failure "Link local quebrado em $relativePath`: $target"
        }
    }
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "ERRO: $_" -ForegroundColor Red }
    throw "As invariantes do repositório falharam ($($failures.Count) problema(s))."
}

Write-Host 'Invariantes de arquitetura e documentação aprovadas.' -ForegroundColor Green
