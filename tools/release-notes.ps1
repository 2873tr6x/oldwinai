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
$blocks = @($changes.Trim() -split '(?m)^### ')
if ($blocks.Count -ne 3 -or $blocks[0] -ne '' -or
    $blocks[1] -cnotmatch '\AEnglish\r?\n[\s\S]*[a-zA-Z]' -or
    $blocks[2] -cnotmatch '\A简体中文\r?\n[\s\S]*[\u4e00-\u9fff]') {
    throw "Expected English and Simplified Chinese notes for $Version"
}
$base = "https://github.com/2873tr6x/oldwinai/blob/v$Version"
if ($changes -match '[a-f0-9]{64}') { throw 'Keep checksums in SHA256SUMS.txt' }
$asset = "https://github.com/2873tr6x/oldwinai/releases/download/v$Version"
$notes = @"
$($changes.Trim())

### Download · 下载

[Windows x64 ZIP]($asset/oldwinai-win-x64.zip) · [SHA256SUMS.txt]($asset/SHA256SUMS.txt) · [English]($base/README.md) · [简体中文]($base/README.zh-CN.md) · [繁體中文]($base/README.zh-TW.md)

Requires .NET Framework 4.7.2 or later. Extract the complete ZIP and run **oldwinai.exe**. Keep the bundled aria2 tools in place. The build is unsigned. Back up client folders before updating them.

需要 .NET Framework 4.7.2 或更高版本。请完整解压 ZIP，保留内置的 aria2 工具，然后运行 **oldwinai.exe**。程序未签名，更新客户端前请先备份客户端目录。
"@
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$notes | Set-Content (Join-Path $OutputDirectory 'release-notes.md') -Encoding utf8NoBOM
