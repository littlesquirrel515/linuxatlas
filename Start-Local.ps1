param([string]$DatabaseHost='127.0.0.1',[int]$DatabasePort=5432,[string]$DatabaseName='postgres',[string]$DatabaseUser='postgres',[string]$SslMode='VerifyFull',[int]$WebPort=5080)
$ErrorActionPreference='Stop'
$projectPath=Join-Path $PSScriptRoot 'src/LinuxAtlas.Web/LinuxAtlas.Web.csproj'
$secret=Read-Host 'Database password (not saved)' -AsSecureString
$databasePassword=[System.Net.NetworkCredential]::new('', $secret).Password
$builder=[System.Data.Common.DbConnectionStringBuilder]::new()
$builder.set_Item('Host',$DatabaseHost)
$builder.set_Item('Port',$DatabasePort)
$builder.set_Item('Database',$DatabaseName)
$builder.set_Item('Username',$DatabaseUser)
$builder.set_Item('Password',$databasePassword)
$builder.set_Item('SSL Mode',$SslMode)
$builder.set_Item('Include Error Detail','false')
$env:ConnectionStrings__Atlas=$builder.get_ConnectionString()
$env:ASPNETCORE_ENVIRONMENT='Development'
try {
    dotnet run --project $projectPath -- --migrate
    if($LASTEXITCODE -ne 0){throw 'Database migration failed.'}
    $env:Bootstrap__Username=Read-Host 'Administrator username (existing account is preserved)'
    $adminSecret=Read-Host 'Administrator password (14+ characters, only used to create a new account)' -AsSecureString
    $env:Bootstrap__Password=[System.Net.NetworkCredential]::new('', $adminSecret).Password
    dotnet run --no-build --project $projectPath -- --create-admin
    if($LASTEXITCODE -ne 0){throw 'Administrator initialization failed.'}
    Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue
    Write-Host "Website: http://localhost:$WebPort/  Admin: http://localhost:$WebPort/admin"
    dotnet run --no-build --project $projectPath -- --urls "http://127.0.0.1:$WebPort"
} finally {
    Remove-Item Env:ConnectionStrings__Atlas,Env:Bootstrap__Password -ErrorAction SilentlyContinue
}
