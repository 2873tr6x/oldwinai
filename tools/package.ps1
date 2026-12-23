$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$cache = Join-Path $root 'artifacts'
$release = Join-Path $cache 'release'
$stage = Join-Path $cache ('stage-' + [guid]::NewGuid().ToString('N'))
$source = Join-Path $stage 'tools/aria2/source'
New-Item -ItemType Directory -Force $source, $release | Out-Null

# Use exact upstream releases, including the libraries in README.mingw.
$files = [ordered]@{
    'https://github.com/aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0-win-64bit-build1.zip' = '67D015301EEF0B612191212D564C5BB0A14B5B9C4796B76454276A4D28D9B288'
    'https://github.com/aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0.tar.xz' = '60A420AD7085EB616CB6E2BDF0A7206D68FF3D37FB5A956DC44242EB2F79B66B'
    'https://ftp.gnu.org/gnu/gmp/gmp-6.3.0.tar.xz' = 'A3C2B80201B89E68616F4AD30BC66AEE4927C3CE50E33929CA819D5C43538898'
    'https://github.com/libexpat/libexpat/releases/download/R_2_5_0/expat-2.5.0.tar.bz2' = '6F0E6E01F7B30025FA05C85FDAD1E5D0EC7FD35D9F61B22F34998DE11969FF67'
    'https://www.sqlite.org/2023/sqlite-autoconf-3430100.tar.gz' = '39116C94E76630F22D54CD82C3CEA308565F1715F716D1B2527F1C9C969BA4D9'
    'https://github.com/madler/zlib/releases/download/v1.3/zlib-1.3.tar.gz' = 'FF0BA4C292013DBC27530B3A81E1F9A813CD39DE01CA5E0F8BF355702EFA593E'
    'https://github.com/c-ares/c-ares/releases/download/cares-1_19_1/c-ares-1.19.1.tar.gz' = '321700399B72ED0E037D0074C629E7741F6B2EC2DDA92956ABE3E9671D3E268E'
    'https://libssh2.org/download/libssh2-1.11.0.tar.bz2' = 'E56D81F01F090D3C6EAF5F56C645610FD1A90D92819541D0079AE363D1EED11E'
}
foreach ($url in $files.Keys) {
    $path = Join-Path $cache ([IO.Path]::GetFileName($url))
    if (!(Test-Path -LiteralPath $path)) {
        for ($attempt = 1; $attempt -le 3; $attempt++) {
            try {
                Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path -TimeoutSec 120 -ErrorAction Stop
                if ((Get-FileHash $path).Hash -eq $files[$url]) { break }
                throw "SHA-256 mismatch for $url"
            } catch {
                if ($attempt -eq 3) { throw }
                Start-Sleep -Seconds (2 * $attempt)
            }
        }
    }
    if ((Get-FileHash $path).Hash -ne $files[$url]) { throw "SHA-256 mismatch for $url" }
    if ($path.EndsWith('.zip')) {
        $unpack = Join-Path $cache 'aria2-upstream'
        Expand-Archive -LiteralPath $path -DestinationPath $unpack -Force
        $folder = Join-Path $unpack 'aria2-1.37.0-win-64bit-build1'
        foreach ($name in 'aria2c.exe','AUTHORS','COPYING','ChangeLog','LICENSE.OpenSSL','NEWS','README.html','README.mingw') {
            Copy-Item -LiteralPath (Join-Path $folder $name) -Destination (Split-Path $source)
        }
    } else {
        Copy-Item -LiteralPath $path -Destination $source
    }
}
Copy-Item "$cache/oldwinai.exe" $stage
Copy-Item "$root/LICENSE","$root/THIRD_PARTY.md","$root/assets/LICENSE-LobeHub" "$stage/tools"
$executables = @(Get-ChildItem $stage -File -Filter *.exe)
if ($executables.Count -ne 1 -or $executables[0].Name -ne 'oldwinai.exe') { throw 'Unexpected entry point' }
$zip = Join-Path $release 'oldwinai-win-x64.zip'
Compress-Archive -Path "$stage/*" -DestinationPath $zip -Force
$hash = (Get-FileHash $zip).Hash.ToLowerInvariant()
"$hash  oldwinai-win-x64.zip`n" | Set-Content "$release/SHA256SUMS.txt" -Encoding ascii -NoNewline
Write-Output $hash
