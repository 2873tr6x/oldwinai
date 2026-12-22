param([string]$Dotnet = 'dotnet')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & $Dotnet build tests/Checks.csproj -c Release
    if ($LASTEXITCODE) { throw 'Build failed' }
    & ./tests/bin/Release/net472/Checks.exe
    if ($LASTEXITCODE) { throw 'Offline checks failed' }
    New-Item -Type Directory -Force artifacts | Out-Null
    Copy-Item src/bin/Release/net472/oldwinai.exe artifacts/oldwinai.exe
    $hash = (Get-FileHash artifacts/oldwinai.exe -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  oldwinai.exe" | Set-Content artifacts/SHA256SUMS.txt -Encoding ascii -NoNewline
    Write-Output $hash
} finally {
    Pop-Location
}
