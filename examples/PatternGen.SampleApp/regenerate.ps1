<#
.SYNOPSIS
    Regenerates PatternGen.SampleApp from samples/<Pattern>/*.request.json, the way the VSIX would.

.DESCRIPTION
    Sends ONE request to a running PatternGen.Api:
      model          = every per-pattern sample model merged (all entities, all patterns)
      projectContext = this app's real sources (every .cs file, including Generated/), Exe, nullable enabled
    The backend verifies the generated code against the app with Roslyn. On success:
      - regenerated files replace Generated/<Pattern>/ (stale files are removed)
      - scaffolds are written to <Pattern>/ only if the file does not exist yet (the backend already skips
        scaffolds whose types the app declares by hand)
    Nothing is written when generation fails; the diagnostics are printed instead.

    Start the API first:  dotnet run --project src/PatternGen.Api

.EXAMPLE
    ./examples/PatternGen.SampleApp/regenerate.ps1 -BaseUrl http://127.0.0.1:5020
#>
param(
    [string] $BaseUrl = 'http://127.0.0.1:5020'
)

$ErrorActionPreference = 'Stop'

$appDir = $PSScriptRoot
$repoRoot = Resolve-Path (Join-Path $appDir '..\..')
$samplesDir = Join-Path $repoRoot 'samples'
$generatedDir = Join-Path $appDir 'Generated'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# Model: all per-pattern samples merged.
$entities = @()
$patterns = @()
foreach ($sample in Get-ChildItem $samplesDir -Directory | ForEach-Object { Get-ChildItem $_.FullName -Filter '*.request.json' } | Sort-Object FullName) {
    $model = ([System.IO.File]::ReadAllText($sample.FullName) | ConvertFrom-Json).model
    $entities += @($model.entities)
    $patterns += @($model.patterns)
}

# Project context: the app's sources, as the VSIX collects them.
$sources = @()
foreach ($file in Get-ChildItem $appDir -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } | Sort-Object FullName) {
    $sources += [pscustomobject]@{
        path    = $file.FullName.Substring($appDir.Length + 1).Replace('\', '/')
        content = [System.IO.File]::ReadAllText($file.FullName)
    }
}

$request = [pscustomobject]@{
    model          = [pscustomobject]@{ entities = $entities; patterns = $patterns }
    projectContext = [pscustomobject]@{
        projectName     = 'PatternGen.SampleApp'
        rootNamespace   = 'PatternGen.SampleApp'
        targetFramework = 'net8.0'
        outputType      = 'Exe'
        nullable        = 'enable'
        implicitUsings  = $false
        sourceFiles     = $sources
    }
}
$body = [System.Text.Encoding]::UTF8.GetBytes(($request | ConvertTo-Json -Depth 50 -Compress))

Write-Host "Generating $($patterns.Count) patterns against $($sources.Count) source files..."
try {
    $response = Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/generate" -ContentType 'application/json; charset=utf-8' -Body $body
}
catch {
    $details = $_.ErrorDetails.Message
    if ($details) {
        foreach ($d in ($details | ConvertFrom-Json).diagnostics) {
            Write-Warning "$($d.id) $($d.file):$($d.line) $($d.message)"
        }
    }
    throw "Generation failed; nothing was written. $($_.Exception.Message)"
}

foreach ($d in $response.diagnostics | Where-Object { $_.severity -ge 2 }) {
    Write-Warning "$($d.id) [$($d.origin)] $($d.file):$($d.line) $($d.message)"
}

# Regenerated files: replace Generated/ completely.
if (Test-Path $generatedDir) {
    Get-ChildItem $generatedDir -Recurse -Filter '*.cs' | Remove-Item
}
foreach ($file in $response.files | Where-Object { -not $_.scaffold }) {
    $target = Join-Path (Join-Path $generatedDir $file.pattern) $file.relativePath
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    [System.IO.File]::WriteAllText($target, $file.content, $utf8NoBom)
    Write-Host "generated  Generated/$($file.pattern)/$($file.relativePath)"
}

# Scaffolds: user-owned, written once.
foreach ($file in $response.files | Where-Object { $_.scaffold }) {
    $target = Join-Path (Join-Path $appDir $file.pattern) $file.relativePath
    if (Test-Path $target) { continue }
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    [System.IO.File]::WriteAllText($target, $file.content, $utf8NoBom)
    Write-Host "scaffolded $($file.pattern)/$($file.relativePath)  <- fill in the TODOs"
}
