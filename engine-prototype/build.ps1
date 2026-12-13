$ErrorActionPreference = 'Stop'

$Output = Join-Path $PSScriptRoot 'publish'
if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }

dotnet publish (Join-Path $PSScriptRoot 'FORGE.Desktop.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -o $Output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$Exe = Join-Path $Output 'FORGE.exe'
if (!(Test-Path $Exe)) { throw "FORGE.exe was not generated at $Exe" }

$Iscc = "$env:ProgramFiles(x86)\Inno Setup 6\ISCC.exe"
if (!(Test-Path $Iscc)) { throw "Install Inno Setup 6 first. Compiler not found: $Iscc" }
& $Iscc (Join-Path $PSScriptRoot 'installer\FORGE-Setup.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE" }

$Dist = Join-Path $PSScriptRoot '..\dist'
$Setup = Join-Path $Dist 'FORGE-Setup-0.1.0-preview-Windows-x64.exe'
if (!(Test-Path $Setup)) { throw "Setup installer was not generated at $Setup" }
Write-Host "Build successful: $Setup"
