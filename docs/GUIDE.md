# User guide

## Setup

Keep oldwinai outside all client trees. Use short, separate, local paths that only trusted users can write. If Windows denies creation under `C:\ai_client`, browse to a writable folder inside your profile. A client folder must be empty, absent or contain the matching extracted package with a working manifest entry point. Do not select WindowsApps or a shared documents folder.

Settings stores selection, paths, language, startup checks, cleanup and network mode in `%LOCALAPPDATA%\oldwinai\settings.xml`. Changing a path does not move files. To reset, exit oldwinai and rename the XML file. To remove the manager, close it and remove the EXE and settings. Removing a card keeps client files.

## Networking

System proxy is the default. Select HTTP, SOCKS5 or SOCKS4a and enter the full address, for example http://127.0.0.1:8080, socks5://127.0.0.1:1080 or socks4a://127.0.0.1:1080. Custom proxies require no authentication. SOCKS resolves destination names remotely. Save before checking for updates. Direct bypasses the proxy. This choice affects the manager's catalog, FE3, GitHub checks and downloads, independently of the portable clients. Version checks send product IDs to Microsoft. No analytics are included.

| Symptom | Next step |
| --- | --- |
| Catalog or FE3 failure | Check the system clock, network and proxy. Retry later if the catalog and delivery service disagree. |
| SHA-256 failure | Stop and check the connection. Never use the failed download manually. |
| Manifest error | Verify the exact product, folder root and publisher. Use a fresh empty directory for a fresh copy. |
| Access denied or path too long | Choose a shorter private path, check free space and close processes holding files. Allow room for the archive and extracted files. |
| Client exits immediately | Check the vendor's runtime and OS requirements. A newer package may require APIs missing in 1809. |

## Recovery

Back up existing clients before the first update. Matching paths are replaced even when modified. Only obsolete files get the optional block-map comparison. Files left over from versions older than the previous block map cannot be reliably attributed.

There is no automatic backup or rollback. If extraction fails, leave the .oldwinai-incomplete marker in place, fix the reported problem, then choose **Retry**. The client stays unavailable until extraction succeeds. If the marker is damaged, choose a fresh folder. Download cleanup can be interrupted on exit. Inspect any leftover sibling .oldwinai-* folders before removing them, especially backups from older releases. Never delete an active workspace.

**Update all** appears only when at least two clients are enabled and all are ready to update. Review paths and launch options before confirming once. First downloads and retries stay separate. Cancel individual jobs before the overwrite begins. Closing the manager while Windows processes a launch request can interrupt that request. Use **Launch** if needed.

Do not update a client that hosts work you cannot interrupt. Save conversations and files first. A successful file replacement and successful client startup are separate results.

## Downloads

Extract the entire ZIP. Keep tools/aria2/aria2c.exe alongside the manager. Restore the original archive if verification fails. No PATH lookup, global installation or RPC service is needed.

Settings controls maximum connections per app from 1 to 16, default 4. Small packages and servers without range support may use fewer. aria2 handles transient retries with up to three attempts. Cancel stops that job before commit. A fresh attempt starts a new workspace. In system mode oldwinai resolves the proxy for the initial URL.

## Manager updates

Version 0.4.0 adds a GitHub check when you open Settings → About. Save pending edits before updating. The check uses saved network preferences. Select Update & restart to fetch the stable x64 ZIP. You can cancel until replacement starts. Manager updates require the original oldwinai.exe filename, bundled aria2 and a writable program directory. Client folders and saved preferences remain separate.

If replacement fails, close the manager and unpack a verified release into a fresh writable folder. Start oldwinai.exe there. GitHub API rate limits can temporarily interrupt checks. Use the GitHub button to open the public release page.
