param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version' }
$log = Get-Content (Join-Path $PSScriptRoot '../CHANGELOG.md') -Raw -Encoding UTF8
$sections = @($log -split '(?m)^## ' | Where-Object { $_.StartsWith("$Version · ") })
if ($sections.Count -ne 1) { throw "Expected one changelog entry for $Version" }
$null, $changes = $sections[0].Trim() -split '\r?\n', 2
if ([string]::IsNullOrWhiteSpace($changes)) { throw 'Missing release details' }
$base = "https://github.com/2873tr6x/oldwinai/blob/v$Version"
if ($changes -match '[a-f0-9]{64}') { throw 'Keep checksums in SHA256SUMS.txt' }
$asset = "https://github.com/2873tr6x/oldwinai/releases/download/v$Version"
$notes = @"
$($changes.Trim())

### Download

[Download oldwinai for Windows x64]($asset/oldwinai-win-x64.zip) · [SHA256SUMS.txt]($asset/SHA256SUMS.txt) · [English]($base/README.md) · [简体中文]($base/README.zh-CN.md) · [繁體中文]($base/README.zh-TW.md)

Requires .NET Framework 4.7.2 or later. Extract the complete ZIP and run **oldwinai.exe**. Keep the bundled aria2 tools in place. The build is unsigned. Back up client folders before updating them.
"@
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$notes | Set-Content (Join-Path $OutputDirectory 'release-notes.md') -Encoding utf8NoBOM
