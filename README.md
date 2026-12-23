<p align="center"><img src="assets/logo.svg" width="88" alt="oldwinai"></p>
<h1 align="center">oldwinai</h1>
<p align="center"><a href="README.md">English</a> · <a href="README.zh-CN.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a></p>

[![Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/2873tr6x/oldwinai?color=007561)](https://github.com/2873tr6x/oldwinai/releases)
![Target](https://img.shields.io/badge/Windows_10-LTSC_2019_x64-10203b)
![Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-5054aa)
[![MIT](https://img.shields.io/badge/license-MIT-007561)](LICENSE)

**An AI client manager for older Windows PCs.** Choose your desktop apps, compare local versions with the Microsoft catalog, and update each app on its own schedule.

[Releases](https://github.com/2873tr6x/oldwinai/releases) · [Guide](docs/GUIDE.md) · [Add a client](docs/CLIENTS.md) · [Changelog · 更新日志](CHANGELOG.md) · [Report an issue](https://github.com/2873tr6x/oldwinai/issues/new/choose)

![WPF dashboard showing an available update and a first download](assets/dashboard-1.png)

> [!IMPORTANT]
> **For Windows 10 Enterprise LTSC 2019 (1809) x64.** oldwinai extracts the main MSIX or APPX directly, skipping the Windows package installer's minimum-version check. It cannot supply missing Windows APIs, runtimes, registration or services. A successful download does not guarantee the client will launch. [Validation status](docs/TESTING.md)

## Start here

1. Download [oldwinai-win-x64.zip](https://github.com/2873tr6x/oldwinai/releases/latest/download/oldwinai-win-x64.zip). Compare the output of `(Get-FileHash .\oldwinai-win-x64.zip -Algorithm SHA256).Hash` with the first column of [SHA256SUMS.txt](https://github.com/2873tr6x/oldwinai/releases/latest/download/SHA256SUMS.txt) from the same release. Extract the entire ZIP outside client folders. Run **oldwinai.exe** at the root. Keep the tools folder alongside it. The manager is unsigned.
2. Run as a regular user with .NET Framework 4.7.2 or later. Select one or both apps. **Continue** saves the selection. The **Settings** gear lets you pick another writable folder or adopt an existing extracted package.
3. Choose **Launch when ready** or **Do not launch**, then click **Get** or **Update**. **Update all** appears only when at least two clients are enabled and every one can update. Confirm once to start them together. Each client keeps its launch preference. Save work before confirming. Running clients will close and matching files will be overwritten without a backup.

| Client | Microsoft Store | Package | Default folder |
| --- | --- | --- | --- |
| ChatGPT (Codex) | [9PLM9XGG6VKS](https://apps.microsoft.com/detail/9plm9xgg6vks) | `OpenAI.Codex` | `C:\ai_client\Codex` |
| Claude | [9P6K58THS811](https://apps.microsoft.com/detail/9p6k58ths811) | `AnthropicPBC.Claude` | `C:\ai_client\Claude` |

The first listing is specifically **OpenAI.Codex**. A different ChatGPT package cannot be substituted. To adopt an existing portable copy, point Settings at the folder containing its `AppxManifest.xml`. Back it up first.

<details>
<summary>First run and settings</summary>

<img src="assets/welcome.png" width="54%" alt="Client picker"> <img src="assets/settings.png" width="42%" alt="Settings with folder and proxy controls">

System language and proxy are the defaults. Choose English, Simplified Chinese or Traditional Chinese, choose HTTP, SOCKS5 or SOCKS4a without credentials, or connect directly. Deselecting an app hides its card and keeps its files.
</details>

## Two updates, independent controls

All package downloads use bundled aria2. Settings allows 1–16 connections per app (default 4). Watch transferred bytes, total size, percentage, speed, active connections, elapsed time and ETA.

![Illustration of two concurrent jobs](assets/parallel.gif)

The arrow points toward the newer version. Bold digits mark changed fields. A check means both versions match.

Verification and extraction track bytes. Extraction also tracks files. See **Settings → About** for the manager version and platform.

*WPF views rendered with sample versions and simulated progress.* Each card owns its check, download, progress and cancellation. Start a second job while the first runs. Settings stay locked during active work. Checks alone never change client files.

## Update oldwinai

Open **Settings → About** to check GitHub for the latest stable release. Choose **Update & restart** to download and verify the ZIP. Closing the dialog leaves the current version in place. Use a writable folder and save pending settings first. Versions before 0.4.0 require one manual ZIP upgrade.

![About checking the current manager version](assets/about.png)

## What happens on disk

```mermaid
flowchart LR
    A[Check catalog] --> B{Confirm?}
    B -->|No| C[Leave files alone]
    B -->|Yes| D[Recheck and download]
    D --> E[Verify SHA-256 and manifest]
    E --> F[Close target client]
    F --> G[Extract directly into client folder]
    G -->|Failure| H[Mark incomplete for retry]
    G -->|Success| I[Optional launch]
```

**No rollback.** A failed write can leave a partial client. Resolve the error, then choose **Retry**. Optional cleanup uses the previous block map to retire unchanged files that disappeared upstream. Extra files and modified obsolete files stay in place. See [recovery and limitations](docs/GUIDE.md#recovery).

## Build and contribute

On Windows with the Visual Studio Build Tools (MSBuild, .NET desktop build tools) and .NET Framework 4.7.2 targeting pack, run the following from the repository root.

```powershell
./build.ps1
Expand-Archive ./artifacts/release/oldwinai-win-x64.zip ./artifacts/app -Force
./artifacts/app/oldwinai.exe
```

The SDK builds a WPF app targeting **net472**. The portable ZIP includes aria2 and its notices. [aria2 and dependency sources](https://github.com/2873tr6x/oldwinai/tree/380f277afcce5a892eabb3924acb5b79b8bef9be) are available separately. Git tracks source, icons and documentation. Each client lives in its [own module](src/Clients) and can reuse a delivery provider.

[Architecture](docs/ARCHITECTURE.md) · [Tests](docs/TESTING.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [Releasing](docs/RELEASING.md)

[MIT](LICENSE) · [Third-party notices](THIRD_PARTY.md). Independent project. No AI client binaries are bundled.
