# Architecture

```mermaid
flowchart TB
  A[Client picker and settings] --> B[Catalog and saved choices]
  B --> C[ChatGPT module]
  B --> D[Claude module]
  C --> E[IClientSource]
  D --> E
  E --> F[Microsoft Store provider]
  F --> G[Display catalog]
  F --> H[FE3 and CDN]
  F --> I[Local package transaction]
```

## Boundaries

- [Catalog](../src/Catalog.cs) registers [modules](../src/Clients) in display order, rejecting duplicate keys, missing icons and non-HTTPS product pages. [Settings](../src/Core.cs) binds paths and visibility by key. It saves XML via a temporary file and replace operation.
- [Dashboard](../src/Views/Dashboard.cs) gives each card an independent cancellation source and HTTP client. All disk and network operations for updates run on a worker. WPF receives phase changes and bounded progress updates. A session mutex prevents duplicate manager windows. Update all snapshots eligible local cards for a single confirmation, then runs their independent jobs. Launch requests keep the card busy but allow the window to close.
- [Paths](../src/Paths.cs) rejects overlapping roots, traversal, device names, streams and reparse points. Use private local directories. Path checks cannot protect against a hostile concurrent writer.
- [Microsoft Store](../src/Sources/MicrosoftStore) contains the provider, parser and transaction. [Extension guide](CLIENTS.md).

## Store protocol

The HTTPS display catalog uses market US and language en-US. Select the highest numeric version for the configured identity with x64 architecture, no resource ID and MSIX or APPX format. Confirm again if catalog data changes.

FE3 runs GetCookie, up to eight SyncUpdates rounds, then GetExtendedUpdateInfo2. The fixed device profile and baseline IDs may need maintenance. Expand escaped XML fragments and correlate the full package name, numeric update ID, revision and file digest. No account cookie is required.

Only delivery.mp.microsoft.com and its subdomains are accepted. Metadata redirects are disabled. aria2 handles CDN redirects. Some Microsoft CDN links use HTTP. Pass the approved URL via stdin to the fingerprint-checked tools/aria2/aria2c.exe process. Read numeric summaries from redirected output. After successful exit, open the payload exclusively and check its SHA-256 against the HTTPS catalog before extraction. This is separate from Authenticode verification, which is not implemented.

## Direct extraction

Download into a random sibling directory. After SHA-256 verification, read the manifest inside the archive, verify identity, publisher, architecture, version and entry point, reject duplicate paths, and recheck the destination. Compare obsolete files with the previous AppxBlockMap using 64 KiB SHA-256 blocks. Missing maps and incomplete clients disable pruning.

Cancellation ends before stopping matching processes or writing files. Write a .oldwinai-incomplete marker with the package identity and intended version. Extract directly into the destination, replacing matching files and removing verified obsolete files. There is no backup or rollback. Remove the marker after verifying the executable. A remaining marker blocks launch and allows a same-version retry.

The provider returns the validated local record for immediate launch. The manager does not wait for the client to exit. Download cleanup runs on a background thread and may be interrupted by exit.

## Manager releases and SOCKS

[ManagerUpdate](../src/ManagerUpdate.cs) checks the fixed GitHub releases/latest endpoint. It accepts a stable numeric tag and a matching official asset URL with a SHA-256 digest. User approval starts aria2. The same open file is hashed and unpacked into a private staging directory under the manager. Validate ZIP paths, size, launcher assembly version and presence of aria2. Replace bundled files, rename the running executable and start its replacement. The child waits for the parent before acquiring the session mutex and removes the old image. The digest trusts the release repository. There is no independent code signature. Replacement across multiple files is not atomic.

[SocksBridge](../src/SocksBridge.cs) exposes an ephemeral loopback HTTP proxy to Framework HttpClient and aria2. Each job owns its bridge. It accepts CONNECT for HTTPS and forwards GET and HEAD for HTTP package endpoints. Hostnames are restricted to supported Microsoft and GitHub services. The upstream SOCKS5 or SOCKS4a server resolves names. TLS terminates at the original client and service. Closing the job closes the listener and active connections.
