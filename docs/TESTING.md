# Validation

Run from the repository root on Windows.

```powershell
./build.ps1
./tests/bin/Release/net472/Checks.exe --live
./tests/bin/Release/net472/Checks.exe --preview
```

The build runs offline fixtures and packages the ZIP with pinned upstream downloads and writes a checksum. The optional live probe queries each registered Store product and reads only four CDN bytes. Preview regenerates documentation images using WPF controls, simulated card states and a GIF encoder.

## 2026-12-22 preview checks

Windows build 17763 x64, .NET Framework 4.8 installed, target net472. Release build passed with zero warnings. The standalone manager responded with the window title oldwinai and closed normally. Offscreen views rendered in all three languages. This covers startup and rendering, with interactive DPI and keyboard checks still pending.

29 offline assertions passed. Coverage includes catalog selection, digest metadata, XML decoding, CDN and path filtering, manifests, proxy construction, registry validation, third-client settings roundtrip, synthetic parallel installs, cancellation, bad hashes, wrong identity, downgrade prevention, obsolete file preservation and a forced collision with rollback.

| Client | Catalog snapshot | FE3 | CDN |
| --- | --- | --- | --- |
| ChatGPT (Codex) | 26.1215.9514.0 | Resolved | HTTP 206, ZIP header |
| Claude | 19.39161.7.0 | Resolved | HTTP 206, ZIP header |

These versions are observations. Neither live package was fully downloaded, installed, updated or launched during validation.

## Manual release matrix

- Test a clean 1809 x64 VM with only Framework 4.7.2, standard account, 100% and 150% scaling. Select one client, reopen, add another and change languages.
- Exercise actual traffic through each proxy mode. Confirm a failed check never offers a fabricated version.
- Use disposable client folders. Verify full download, identity, executable, process termination, relaunch and Do not launch mode. Time verification, extraction, launch and cleanup separately for large files.
- Test low disk space, denied writes, locked files, junctions, retry and recovery after interruption. Preserve evidence without signed URLs or personal paths.

## 0.2.0 preview

36 offline checks passed, including default, boundary, invalid and persisted connection settings. Synthetic installs inject a file writer. A separate 32 MiB loopback fixture exercised the actual aria2c.exe with four simultaneous connections, byte counts and throughput. To reproduce, put the release tools folder beside Checks.exe, serve a throttled 33554432-byte /fixture with HTTP Range support on 127.0.0.1:18982 and run Checks.exe --aria-test. Local packaging was inspected for one root EXE. Full live installations and real-world throughput remain unverified.

## 0.2.1

40 offline checks passed, including binary MB/KB formatting and start and completion counts for SHA-256 verification, extraction and installation using a synthetic package. WPF previews were regenerated. [Sample progress](../assets/progress.png) shows simultaneous extraction and installation with simulated values. Full live client installation remains unverified. Narrow-window renders cover [English](../assets/compact.png) and [Simplified Chinese](../assets/comparison.png), including locally newer and equal versions.

## 0.2.2

WPF transfer and installation previews were checked at the new 664-unit default width. Both jobs fit. The zlib 1.3 upstream GitHub archive matched the existing digest.

## 0.3.0 · 2026-12-23

The net472 Release build and 41 offline checks passed. Fixtures covered digest failure before writes, parallel jobs, partial overwrite after a collision and same-version retry. Checks.exe --preview rendered all three languages and ran a WPF test with two simulated sources. The failed SHA-256 card became retryable and the window closed while the other launch was still pending. No live client was replaced or launched. Real startup latency and antivirus effects remain unmeasured.

## 0.3.1

On 2026-12-23 the 41 offline checks and WPF preview tests passed. The [batch control](../assets/batch.png) appeared for two eligible cards and collapsed for single, missing, current, newer-local, unknown and busy cases.

## 0.4.0 · 2026-12-23

46 offline checks passed including release URL and digest rejection, assembly verification and loopback SOCKS5 and SOCKS4a requests. Checks.exe --restart-test replaced a running fixture and a tool file, started its successor and verified cleanup. Checks.exe --preview passed and rendered About.

Checks.exe --manager-live used the release tools directory beside Checks.exe. It downloaded GitHub v0.3.1 via aria2, checked the digest and extracted the expected assembly in isolation. Repeated with OLDWINAI_TEST_SOCKS5 set to a temporary local SOCKS5 server. Observed the API, GitHub and release-assets hosts. SOCKS4a was tested locally only. The actual WPF upgrade across two published manager versions and real AI client updates remain untested.

## 0.4.1

The Windows build passed 46 offline checks and the restart fixture. The generated checksum matched the local ZIP. The release notes linked both files and contained no raw SHA-256 value. Historical verification covered the v0.1.0 EXE and the six original ZIPs through v0.4.0. Each downloaded SHA256SUMS.txt matched the corresponding binary.

## 0.4.2

All nine changelog sections generated bilingual notes. Removing either language heading failed validation. All eight earlier GitHub releases retained their English text, titles, preview flags, asset IDs and digests after the bilingual update. The Windows build passed 46 offline checks and the restart fixture.

## 0.4.3

All 46 offline checks and the isolated restart fixture passed. The local ZIP contained nine files, including the launcher, aria2c.exe and notices, with no source archives. Its size was 2,606,391 bytes. All seven separately hosted archives matched the pinned v0.4.2 hashes before upload.
