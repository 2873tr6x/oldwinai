$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$cache = Join-Path $root 'artifacts'
$release = Join-Path $cache 'release'
$stage = Join-Path $cache ('stage-' + [guid]::NewGuid().ToString('N'))
$tools = Join-Path $stage 'tools/aria2'
New-Item -ItemType Directory -Force $tools, $release | Out-Null

$url = 'https://github.com/aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0-win-64bit-build1.zip'
$expected = '67D015301EEF0B612191212D564C5BB0A14B5B9C4796B76454276A4D28D9B288'
$path = Join-Path $cache ([IO.Path]::GetFileName($url))
if (!(Test-Path -LiteralPath $path)) {
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path -TimeoutSec 120 -ErrorAction Stop
            if ((Get-FileHash $path).Hash -eq $expected) { break }
            throw "SHA-256 mismatch for $url"
        } catch {
            if ($attempt -eq 3) { throw }
            Start-Sleep -Seconds (2 * $attempt)
        }
    }
}
if ((Get-FileHash $path).Hash -ne $expected) { throw "SHA-256 mismatch for $url" }
$unpack = Join-Path $cache 'aria2-upstream'
Expand-Archive -LiteralPath $path -DestinationPath $unpack -Force
$folder = Join-Path $unpack 'aria2-1.37.0-win-64bit-build1'
foreach ($name in 'aria2c.exe','AUTHORS','COPYING','LICENSE.OpenSSL','README.mingw') {
    Copy-Item -LiteralPath (Join-Path $folder $name) -Destination $tools
}
Copy-Item "$cache/oldwinai.exe" $stage
Copy-Item "$root/LICENSE","$root/THIRD_PARTY.md","$root/assets/LICENSE-LobeHub" "$stage/tools"
$executables = @(Get-ChildItem $stage -File -Filter *.exe)
if ($executables.Count -ne 1 -or $executables[0].Name -ne 'oldwinai.exe') { throw 'Unexpected entry point' }
$zip = Join-Path $release 'oldwinai-win-x64.zip'
Compress-Archive -Path "$stage/*" -DestinationPath $zip -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = $archive.Entries.FullName -replace '\\','/'
    if ($entries -match '/source/|[.]tar[.]|[.]zip$') { throw 'Unexpected archive in portable ZIP' }
    foreach ($required in 'oldwinai.exe','tools/aria2/aria2c.exe','tools/aria2/COPYING','tools/THIRD_PARTY.md') {
        if ($entries -cnotcontains $required) { throw "Missing $required" }
    }
} finally {
    $archive.Dispose()
}
$hash = (Get-FileHash $zip).Hash.ToLowerInvariant()
"$hash  oldwinai-win-x64.zip`n" | Set-Content "$release/SHA256SUMS.txt" -Encoding ascii -NoNewline
Write-Output $hash
