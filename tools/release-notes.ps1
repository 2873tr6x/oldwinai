param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$Hash,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$' -or $Hash -notmatch '^[a-f0-9]{64}$') { throw 'Invalid version or checksum' }
$log = Get-Content (Join-Path $PSScriptRoot '../CHANGELOG.md') -Raw -Encoding UTF8
$sections = @($log -split '(?m)^## ' | Where-Object { $_.StartsWith("$Version · ") })
if ($sections.Count -ne 1) { throw "Expected one changelog entry for $Version" }
$heading, $changes = $sections[0].Trim() -split '\r?\n', 2
if ([string]::IsNullOrWhiteSpace($changes)) { throw 'Missing release details' }
$base = "https://github.com/2873tr6x/oldwinai/blob/v$Version"
$asset = "https://github.com/2873tr6x/oldwinai/releases/download/v$Version/oldwinai-win-x64.zip"
$notes = @"
$($changes.Trim())

### Download

[Download oldwinai for Windows x64]($asset) · [English]($base/README.md) · [简体中文]($base/README.zh-CN.md) · [繁體中文]($base/README.zh-TW.md)

Requires .NET Framework 4.7.2 or later. Extract the complete ZIP and run **oldwinai.exe**. Keep the bundled aria2 tools in place. The build is unsigned. Back up client folders before updating them.

**SHA-256** for oldwinai-win-x64.zip

    $Hash
"@
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$notes | Set-Content (Join-Path $OutputDirectory 'release-notes.md') -Encoding utf8NoBOM
"oldwinai v$heading" | Set-Content (Join-Path $OutputDirectory 'release-title.txt') -Encoding utf8NoBOM
