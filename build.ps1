param([string]$MSBuild = 'MSBuild.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & $MSBuild tests/Checks.csproj /restore /p:Configuration=Release /verbosity:minimal
    if ($LASTEXITCODE) { throw 'Build failed' }
    & ./tests/bin/Release/net472/Checks.exe
    if ($LASTEXITCODE) { throw 'Offline checks failed' }
    New-Item -Type Directory -Force artifacts | Out-Null
    Copy-Item src/bin/Release/net472/oldwinai.exe artifacts/oldwinai.exe
    & ./tools/package.ps1
} finally {
    Pop-Location
}
