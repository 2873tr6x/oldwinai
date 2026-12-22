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
- [Dashboard](../src/Views/Dashboard.cs) gives each card an independent cancellation source and HTTP client. All disk and network operations for installation run on a worker. WPF receives phase changes and bounded progress updates. A session mutex prevents duplicate manager windows. Active work blocks settings changes and closing the window.
- [Paths](../src/Paths.cs) rejects overlapping roots, traversal, device names, streams and reparse points. Use private local directories. Path checks cannot protect against a hostile concurrent writer.
- [Microsoft Store](../src/Sources/MicrosoftStore) contains the provider, parser and transaction. [Extension guide](CLIENTS.md).

## Store protocol

The HTTPS display catalog uses market US and language en-US. Select the highest numeric version for the configured identity with x64 architecture, no resource ID and MSIX or APPX format. Confirm again if catalog data changes.

FE3 runs GetCookie, up to eight SyncUpdates rounds, then GetExtendedUpdateInfo2. The fixed device profile and baseline IDs may need maintenance. Expand escaped XML fragments and correlate the full package name, numeric update ID, revision and file digest. No account cookie is required.

Only delivery.mp.microsoft.com and its subdomains are accepted. Metadata redirects are disabled. aria2 handles CDN redirects. Some Microsoft CDN links use HTTP. Pass the approved URL via stdin to the fingerprint-checked tools/aria2/aria2c.exe process. Read numeric summaries from redirected output. After successful exit, open the payload exclusively and check its SHA-256 against the HTTPS catalog before extraction. This is separate from Authenticode verification, which is not implemented.

## Transaction

Stage beside the target in a random `.oldwinai-*` folder. Inspect identity, publisher, architecture, version and executable. Re-read the destination. Compare missing incoming paths with the old AppxBlockMap and its SHA-256 hashes over 64 KiB blocks. A missing map disables pruning. Untracked files, modified obsolete files and empty directories may remain.

After the cancellation boundary, identify processes by full executable path, stop only matches, and retry if necessary. Inaccessible processes can be missed. Move replaced files and approved obsolete files into `old`, then move staged files into place. Replay inverse operations in reverse order on failure. Preserve the workspace if restoration fails. A background cleanup thread removes other workspaces and may outlive the window. There is no durable crash journal or whole-directory atomic swap.
