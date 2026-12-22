# Add a client

Each client owns its metadata and icon. Each source owns its protocol and installation rules. The dashboard and settings views enumerate the registry. A new client does not require a new card class, language branch or settings field.

## Reuse the Microsoft Store source

1. Create `src/Clients/Example/Module.cs` beside [Claude](../src/Clients/Claude/Module.cs). Choose a permanent, unique lowercase key. Changing it later disconnects saved settings.
2. Add a uniquely named SVG in the same directory. The build embeds it by filename. The current renderer reads one path with WPF-compatible geometry and an optional solid hex fill. Record provenance and redistribution terms in [THIRD_PARTY.md](../THIRD_PARTY.md).
3. Confirm the product ID from the Microsoft listing and the exact Identity Name, Publisher and x64 Application Executable from a trusted package. A localized display title alone is insufficient. Use a short, dedicated default path.
4. Register `Clients.Example.Module.Describe()` once in [Catalog.cs](../src/Catalog.cs). Defaults for new modules are unselected. No migration is needed for existing keys.

```csharp
namespace OldWinAI.Clients.Example;

internal static class Module
{
    internal static ClientSpec Describe() =>
        new ClientSpec("example", "Example", @"C:\ai_client\Example", "example.svg",
            new StoreSource("PRODUCT_ID", "PACKAGE_IDENTITY", "CN=PUBLISHER"));
}
```

The values above are placeholders. The Store provider supports only standalone x64 packages with an executable that runs unpacked. Products that need bundles, Store licensing, registration or services require separate evaluation.

## Add a delivery source

Implement `IClientSource` under `src/Sources/<Provider>/`. Keep source-specific metadata in classes implementing value equality and deriving from `Installed` and `ReleaseInfo`. The UI compares them by value after confirmation. Keep expiring URLs out of version checks.

| Member | Contract |
| --- | --- |
| ProductPage | Trusted HTTPS product page |
| Local | Return null for an empty or missing destination. Reject incompatible nonempty folders. |
| Check | Read metadata only, using the supplied proxy-aware HTTP client and cancellation token. |
| Install | Revalidate the approved release, verify the payload before closing processes, restrict writes, and roll back on failure. |
| Launch | Run only the verified local entry point in its own working directory. |

Current progress values are 0 for resolution, separate Transfer callbacks for aria2 statistics, 70 for extraction, 75 for checking files, 80 for the commit boundary, 90 for replacement and 100 for completion. Before committing, check cancellation again. Do not run arbitrary user-supplied installers or load DLLs from settings.

## Acceptance

Add provider fixtures for positive and negative paths. Run the [offline suite](TESTING.md), test the third card beside an active job, reorder modules and reload settings. Verify every language and a first-time install in an isolated account. Record the Windows build, package version and launch result separately. Update all three READMEs, attribution and the changelog.
