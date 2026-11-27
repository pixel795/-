$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src\LcFilterDesigner\LcFilterDesigner.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o (Join-Path $PSScriptRoot 'publish\win-x64')
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
Write-Host 'Offline-ready EXE: publish\win-x64\LCFilterDesigner.exe'
