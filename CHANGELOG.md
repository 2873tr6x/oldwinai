# Changelog

## 0.3.1

- Show Update all only when at least two clients are enabled and every enabled client can update.

## 0.3.0

- Update all eligible local clients in parallel after one confirmation. Each card keeps its launch choice.
- Extract verified packages directly into the portable folder. Matching files are overwritten without backups or rollback. Retry an interrupted extraction after fixing the error.
- Start from the verified entry point and allow closing the window during launch. Download cleanup no longer holds the process open after a digest error.
- Use Get and Update for portable clients. Open Settings with the gear icon and find About there.

## 0.2.2

- Keep version numbers beside their labels and fit long versions in smaller windows.
- Use a narrower dashboard. Keep the original zlib source digest and retry failed dependency downloads.

## 0.2.1

- Display MB and KB using 1024-based units for sizes and rates.
- Compare local and catalog versions side by side with changed fields highlighted.
- Show bytes during verification and extraction, file counts during extraction and installation, plus filenames and elapsed time.
- Move the manager version and platform from the dashboard footer into About.
- Publish regular releases with a stable download link.

## 0.2.0 · Preview · 2026-12-22

- Use bundled aria2 for package downloads with 1–16 connections per client, default 4.
- Display byte counts, speed, ETA, elapsed time and actual connections.
- Ship one ZIP with a single root launcher. Extract the complete tools folder.
- Enforce C# 7.3 and .NET Framework 4.7.2 for both projects.

## 0.1.0 · Preview · 2026-12-22

- First public WPF manager targeting .NET Framework 4.7.2 x64.
- ChatGPT (Codex) and Claude modules, first-run picker, configurable folders and three interface languages.
- Independent jobs, system/custom/direct networking and explicit install confirmation.
- Verified downloads, same-volume replacement, rollback and optional block-map cleanup.

Full live installations and launch compatibility remain pending. See [validation](docs/TESTING.md).
