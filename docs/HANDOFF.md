# Maintainer handoff

Read the [README](../README.md), [architecture](ARCHITECTURE.md), [extension guide](CLIENTS.md) and [validation record](TESTING.md). The manager targets net472 WPF x64 and has two registered modules. Build and test with `./build.ps1`. Follow [release steps](RELEASING.md) for tags.

Priorities are full installs on a disposable 1809 machine, proxy traffic validation and large-package timing. Do not test by terminating the client hosting a development session. Preserve explicit confirmation, separate per-client tasks, publisher checks, direct extraction and conservative cleanup. The display name ChatGPT (Codex) is pinned to OpenAI.Codex.

Record new evidence with date and boundaries. Never commit captured SOAP cookies, temporary URLs, local settings, real client data or build outputs.

## 0.2.0

Use MSBuild with the Framework 4.7.2 targeting pack and C# 7.3. Package downloads use only tools/aria2/aria2c.exe. Update the engine fingerprint, distribution hashes and corresponding sources together. See TESTING.md for the local checks. Keep one ZIP and one root launcher.

## 0.2.1

The About dialog holds version and platform details. The dashboard displays stage-specific progress with throttled updates. Publish completed iterations on main with matching release tags after validation. The workflow now publishes regular releases.

## 0.2.2

Version tiles use centered rows with downscaling for long versions. The zlib source now comes from the upstream GitHub release with the same pinned SHA-256.

## 0.3.0

Direct overwrite has no rollback by design. Keep the incomplete marker until successful extraction. Update all excludes first downloads and incomplete copies. About is under Settings. Local checks and WPF previews passed on 2026-12-23. Measure the launch delay with real packages on a disposable system.

## 0.3.1

Update all requires two or more enabled clients and every card must be eligible. The preview checks cover both visibility states.

## 0.4.0

About checks stable GitHub releases on demand and can restart into a newer manager without a separate updater. Keep the ZIP name, numeric tag, digest and restart protocol compatible. Proxy mode 3 selects SOCKS5 and mode 4 selects SOCKS4a. See TESTING.md for the 2026-12-23 isolated restart and download results.

## 0.4.1

Publish SHA256SUMS.txt alongside the ZIP. Keep raw checksum values out of release bodies. The original v0.1.0 checksum was verified and six missing checksum files were added to v0.2.0 through v0.4.0 without replacing binaries. The built-in updater still uses the GitHub asset digest.

## 0.4.2

Keep English and Simplified Chinese together in each CHANGELOG.md entry. Follow docs/RELEASING.md for the heading levels used by the release notes generator. All eight earlier release bodies were updated and verified.

## 0.4.3

The portable ZIP keeps aria2c.exe and notices. The seven verified source archives live on the separate aria2-sources branch. Keep the commit links in sync when upgrading aria2. In-place upgrades preserve old source folders.
