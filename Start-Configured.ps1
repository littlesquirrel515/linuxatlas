$ErrorActionPreference='Stop'
dotnet run --project (Join-Path $PSScriptRoot 'src/LinuxAtlas.Web/LinuxAtlas.Web.csproj') --launch-profile Local
