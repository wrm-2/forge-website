$ErrorActionPreference = 'Stop'

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $RepoRoot
try {
    $Output = Join-Path $PSScriptRoot 'publish'
    if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }

    $SdkVersion = (& dotnet --version).Trim()
    if ($SdkVersion -ne '10.0.106') {
        throw "FORGE pins .NET SDK 10.0.106 to avoid a known WPF single-file startup regression. Found $SdkVersion."
    }

    dotnet publish (Join-Path $PSScriptRoot 'FORGE.Desktop.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $Output
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

    foreach ($name in @('FORGE.exe','FORGE.dll','FORGE.deps.json','FORGE.runtimeconfig.json')) {
        if (!(Test-Path (Join-Path $Output $name))) { throw "Publish output is missing required file $name" }
    }

    $Iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    if (!(Test-Path $Iscc)) { throw "Install Inno Setup 6 first. Compiler not found: $Iscc" }
    & $Iscc (Join-Path $PSScriptRoot 'installer\FORGE-Setup.iss')
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE" }

    $Dist = Join-Path $RepoRoot 'dist'
    $Setup = Join-Path $Dist 'FORGE-Setup-0.1.1-preview-Windows-x64.exe'
    if (!(Test-Path $Setup)) { throw "Setup installer was not generated at $Setup" }
    Write-Host "Build successful: $Setup"
}
finally {
    Pop-Location
}
