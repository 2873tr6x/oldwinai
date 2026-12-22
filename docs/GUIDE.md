# User guide

## Setup

Keep oldwinai outside all client trees. Use short, separate, local paths that only trusted users can write. If Windows denies creation under `C:\ai_client`, browse to a writable folder inside your profile. A client folder must be empty, absent or contain the matching extracted package with a working manifest entry point. Do not select WindowsApps or a shared documents folder.

Settings stores selection, paths, language, startup checks, cleanup and network mode in `%LOCALAPPDATA%\oldwinai\settings.xml`. Changing a path does not move files. To reset, exit oldwinai and rename the XML file. To remove the manager, close it and remove the EXE and settings. Removing a card keeps client files.

## Networking

System proxy is the default. Custom HTTP accepts an address like `http://127.0.0.1:8080` without credentials. Direct bypasses the proxy. This choice affects the manager's catalog, FE3 and downloads, independently of the installed clients. Version checks send product IDs to Microsoft. No analytics are included.

| Symptom | Next step |
| --- | --- |
| Catalog or FE3 failure | Check the system clock, network and proxy. Retry later if the catalog and delivery service disagree. |
| SHA-256 failure | Stop and check the connection. Never install the failed download manually. |
| Manifest error | Verify the exact product, folder root and publisher. Use a fresh empty directory for a clean installation. |
| Access denied or path too long | Choose a shorter private path, check free space and close processes holding files. Allow room for archive, staging and existing files. |
| Client exits immediately | Check the vendor's runtime and OS requirements. A newer package may require APIs missing in 1809. |

## Recovery

Back up existing clients before the first update. Matching paths are replaced even when modified. Only obsolete files get the optional block-map comparison. Files left over from versions older than the previous block map cannot be reliably attributed.

If replacement fails, oldwinai attempts to restore files. If a backup location is shown, stop further updates and copy that workspace and the target to a safe location first. Inspect the `old` tree relative to the target. It contains only moved files. Restore your complete backup if uncertain. After a crash, preserve any sibling `.oldwinai-*` directories until recovery is complete. Never delete an active workspace.

Do not update a client that hosts work you cannot interrupt. Save conversations and files first. A successful file replacement and successful client startup are separate results.

## Downloads

Extract the entire ZIP. Keep tools/aria2/aria2c.exe alongside the manager. Restore the original archive if verification fails. No PATH lookup, global installation or RPC service is needed.

Settings controls maximum connections per app from 1 to 16, default 4. Small packages and servers without range support may use fewer. aria2 handles transient retries with up to three attempts. Cancel stops that job before commit. A fresh attempt starts a new workspace. In system mode oldwinai resolves the proxy for the initial URL. Authenticated proxies may require additional configuration.
