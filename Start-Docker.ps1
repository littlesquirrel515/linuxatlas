param(
    [switch]$SkipBuild,
    [switch]$SkipSeed
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $projectDirectory

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker was not found. Install or start Docker Desktop, then run this script again.'
}

$compose = @('compose', '--env-file', '.env', '-f', 'compose.local.yaml')

if (-not $SkipBuild) {
    Write-Host 'Building the Linux Atlas container image...'
    & docker @compose build
    if ($LASTEXITCODE -ne 0) { throw 'Docker image build failed.' }
}

Write-Host 'Applying Linux Atlas database migrations...'
& docker @compose run --rm app --migrate
if ($LASTEXITCODE -ne 0) { throw 'Database migration failed.' }

if (-not $SkipSeed) {
    Write-Host 'Importing curated catalog entries (existing slugs are preserved)...'
    & docker @compose run --rm app --seed-content
    if ($LASTEXITCODE -ne 0) { throw 'Content seed failed.' }
}

& docker @compose up -d
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose startup failed.' }

Write-Host 'Linux Atlas is available at http://127.0.0.1:5080'
