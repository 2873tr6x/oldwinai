# Validation

Run from the repository root on Windows.

```powershell
./build.ps1
./tests/bin/Release/net472/Checks.exe --live
./tests/bin/Release/net472/Checks.exe --preview
```

The build runs offline fixtures and writes the EXE and checksum. The optional live probe queries each registered Store product and reads only four CDN bytes. Preview regenerates documentation images using WPF controls, simulated card states and a GIF encoder.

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
- Use disposable client folders. Verify full download, identity, executable, process termination, relaunch and install-only mode. Time staging, commit and cleanup separately for large files.
- Test low disk space, denied writes, locked files, junctions, rollback failure and recovery after interruption. Preserve evidence without signed URLs or personal paths.
