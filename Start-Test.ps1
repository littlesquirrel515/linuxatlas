param(
    [switch]$SkipBuild,
    [switch]$SkipPrepare,
    [switch]$SkipBrowserChecks,
    [switch]$RunMutationSuite,
    [string]$TestAdminPassword
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $projectDirectory

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker was not found. Install or start Docker Desktop, then run this script again.'
}
if (-not (Test-Path -LiteralPath '.env')) {
    throw '.env was not found. Copy .env.example and configure ATLAS_CONNECTION_STRING first.'
}

# This is intentionally a shared-development database workflow. It is not a
# disposable isolated-database test runner. Keep the warning explicit so a
# future production deployment cannot mistake it for one.
Write-Warning 'This test host uses ATLAS_CONNECTION_STRING from .env. Migrations, seed imports and mutation tests can change that remote development/operational database.'
Write-Host 'Scheduled news and software-monitoring workers are disabled for this test host.'

$compose = @('compose', '--env-file', '.env', '-f', 'compose.test.yaml')

if (-not $SkipBuild) {
    Write-Host 'Building the Linux Atlas test image...'
    & docker @compose build
    if ($LASTEXITCODE -ne 0) { throw 'Docker image build failed.' }
}

if (-not $SkipPrepare) {
    Write-Host 'Applying append-only database migrations...'
    & docker @compose run --rm app --migrate
    if ($LASTEXITCODE -ne 0) { throw 'Database migration failed.' }

    Write-Host 'Importing curated seed data (existing slugs are preserved)...'
    & docker @compose run --rm app --seed-content
    if ($LASTEXITCODE -ne 0) { throw 'Content seed failed.' }
}

& docker @compose up -d
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose startup failed.' }

$envFile = Get-Content -LiteralPath '.env'
$portLine = $envFile | Where-Object { $_ -match '^\s*ATLAS_TEST_HTTP_PORT\s*=' } | Select-Object -First 1
$port = if ($portLine) { [int](($portLine -split '=',2)[1].Trim().Trim('"').Trim("'")) } else { 5081 }
$baseUrl = "http://127.0.0.1:$port"

Write-Host "Waiting for $baseUrl/health/ready ..."
$ready = $false
for ($attempt = 1; $attempt -le 30; $attempt++) {
    try {
        $response = Invoke-WebRequest -Uri "$baseUrl/health/ready" -UseBasicParsing -TimeoutSec 2
        if ($response.StatusCode -eq 200) { $ready = $true; break }
    }
    catch { Start-Sleep -Seconds 1 }
}
if (-not $ready) {
    & docker @compose logs app
    throw "The test host did not become ready at $baseUrl."
}
Write-Host "Linux Atlas test host is available at $baseUrl"

if (-not $SkipBrowserChecks) {
    if (-not (Get-Command node -ErrorAction SilentlyContinue)) { throw 'Node.js is required for browser regression checks.' }
    if (-not (Test-Path -LiteralPath (Join-Path $projectDirectory 'tests\node_modules\playwright'))) {
        throw 'Playwright dependencies are missing. Run npm install from the tests directory first.'
    }

    if (-not $env:CHROME_PATH) {
        foreach ($candidate in @('C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe','C:\Program Files\Google\Chrome\Application\chrome.exe')) {
            if (Test-Path -LiteralPath $candidate) { $env:CHROME_PATH = $candidate; break }
        }
    }

    $previousBaseUrl = $env:TEST_BASE_URL
    try {
        $env:TEST_BASE_URL = $baseUrl
        Push-Location (Join-Path $projectDirectory 'tests')
        Write-Host 'Running read-only browser regression checks (v09-live.mjs)...'
        & node v09-live.mjs
        if ($LASTEXITCODE -ne 0) { throw 'Read-only browser regression checks failed.' }
        Write-Host 'Running toolbox, sharing and community browser checks...'
        & node engagement.mjs
        if ($LASTEXITCODE -ne 0) { throw 'Engagement browser checks failed.' }
    }
    finally {
        Pop-Location
        $env:TEST_BASE_URL = $previousBaseUrl
    }
}

if ($RunMutationSuite) {
    if ([string]::IsNullOrWhiteSpace($TestAdminPassword)) { $TestAdminPassword = $env:TEST_ADMIN_PASSWORD }
    if ([string]::IsNullOrWhiteSpace($TestAdminPassword)) {
        $securePassword = Read-Host -Prompt 'Administrator password for mutation tests' -AsSecureString
        $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
        try { $TestAdminPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer) }
        finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer) }
    }

    $previousBaseUrl = $env:TEST_BASE_URL
    $previousPassword = $env:TEST_ADMIN_PASSWORD
    $previousConfirmation = $env:CONFIRM_ISOLATED_TEST_DB
    try {
        $env:TEST_BASE_URL = $baseUrl
        $env:TEST_ADMIN_PASSWORD = $TestAdminPassword
        # The existing smoke script requires this acknowledgement before it writes.
        # Here it means the operator has explicitly approved mutation testing.
        $env:CONFIRM_ISOLATED_TEST_DB = 'yes'
        Push-Location (Join-Path $projectDirectory 'tests')
        Write-Warning 'Running mutation suite: it creates and updates sample records, and temporarily changes the admin password.'
        & npm test
        if ($LASTEXITCODE -ne 0) { throw 'Mutation test suite failed.' }
    }
    finally {
        Pop-Location
        $env:TEST_BASE_URL = $previousBaseUrl
        $env:TEST_ADMIN_PASSWORD = $previousPassword
        $env:CONFIRM_ISOLATED_TEST_DB = $previousConfirmation
    }
}
