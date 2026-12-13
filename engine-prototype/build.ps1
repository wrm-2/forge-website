$ErrorActionPreference = 'Stop'

$Output = Join-Path $PSScriptRoot 'publish'
if (Test-Path $Output) {
    Remove-Item $Output -Recurse -Force
}

dotnet publish (Join-Path $PSScriptRoot 'FORGE.Desktop.csproj') `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeAllContentForSelfExtract=true `
    -o $Output

$Exe = Join-Path $Output 'FORGE.exe'
if (!(Test-Path $Exe)) {
    throw "FORGE.exe was not generated at $Exe"
}
Write-Host "Build successful: $Exe"