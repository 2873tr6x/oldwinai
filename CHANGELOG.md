# Changelog

## 0.4.1 · Download checksums alongside each release

- Download **SHA256SUMS.txt** alongside the Windows ZIP to verify your copy. Every previous release now has a checksum file for its original download.
- This release changes packaging and documentation only. If you already use v0.4.0, updating is optional.

## 0.4.0 · Update oldwinai from About and connect through SOCKS

### Updating from an earlier version

Download **oldwinai-win-x64.zip** once and extract it into a writable folder. Keep the `tools` folder beside `oldwinai.exe`. Your saved preferences and client folders carry over.

### What's new

- **Check for manager updates.** Open the gear menu and choose **About**. A check contacts GitHub for the latest stable version. You decide whether to download it.
- **Update & restart.** When a newer release is available, one click downloads the ZIP with aria2, checks its SHA-256 and executable version, then restarts oldwinai. No separate updater is required.
- **SOCKS5 and SOCKS4a.** Choose the protocol in Settings, enter an address such as `socks5://127.0.0.1:1080` and save. Catalog checks, client downloads and manager updates use the same preference. SOCKS authentication is unsupported.

### Verification

The Windows suite covers 46 offline checks and a running program replacement test. A separate live test downloaded and verified v0.3.1 through SOCKS5. A complete upgrade between two published WPF versions remains untested.

## 0.3.1 · Show Update all only when every client is ready

**Update all** now appears only when at least two enabled clients have local copies and every one has a newer version available. If a check is pending, a client is busy or just one app needs updating, use the individual cards.

## 0.3.0 · Update clients together and extract directly

### Before you update

**Direct extraction overwrites matching files without a backup or rollback.** Save your work before confirming. If a write fails, fix the reported problem and choose **Retry** to extract the same version again.

### What changed

- **Update all** starts available updates in parallel after one confirmation. Each client keeps its own launch preference.
- Verified packages now extract directly into the client folder, removing a separate pass that moved every file.
- The manager can close while a launch request is pending. A failed SHA-256 check leaves the client untouched, and download cleanup no longer holds the process open.
- Choose **Get** for a first download and **Update** for an existing copy. The gear opens Settings, where you can find **About**.

## 0.2.2 · Fit version comparisons into smaller windows

- Version numbers sit next to their labels. Long versions scale down to fit a narrower dashboard.
- Release builds retry failed dependency downloads and verify the zlib source against the existing SHA-256.

## 0.2.1 · Compare versions and follow each update step

- Compare the local and latest versions side by side. Changed digits are highlighted.
- Follow verification and extraction by size. File counts, filenames and elapsed time show progress during extraction and replacement.
- Sizes and speeds use MB and KB labels with 1024-based calculations.
- Find the manager version and platform in **About**. This is the first stable release.

## 0.2.0 · Download with bundled aria2

**Packaging change.** Extract the entire ZIP. Keep the new `tools` folder beside `oldwinai.exe`.

- Set 1–16 connections per client in Settings. The default is four.
- Track transferred bytes, speed, remaining time, elapsed time and active connections.
- Both projects target .NET Framework 4.7.2 and C# 7.3.

## 0.1.0 · First preview for Windows 10 LTSC 2019

- Choose ChatGPT (Codex), Claude or both. Set a folder for each client and select English, Simplified Chinese or Traditional Chinese.
- Check versions and run independent downloads with system, HTTP or direct networking.
- Review each update before changes begin. This preview verifies downloads and supports rollback and optional cleanup of obsolete files.

Full client updates and launch compatibility on a clean LTSC system remained unverified in this preview.
