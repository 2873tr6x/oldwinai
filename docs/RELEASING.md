# Release procedure

1. Update Version in Directory.Build.props, changelog, compatibility notes and all localized READMEs. Run `./build.ps1` and the [manual checks](TESTING.md) appropriate to the release. Document gaps.
2. Push main and inspect [Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml). Create an annotated tag matching the assembly version, for example `git tag -a v0.2.1 -m "Release 0.2.1"`, then push that tag.
3. The tag build checks the version and runs the offline suite. The release job verifies the Windows artifact hash and publishes a regular GitHub release with one oldwinai-win-x64.zip and its SHA-256 in the release notes. Only that job receives contents write permission.
4. Download the published ZIP and compare the hash. Report failures and issue a new version for changed code. Never replace an existing release tag. The current workflow marks releases as latest.

## Writing release notes

Start each changelog section with the exact heading format `## 0.4.0 · Short description of the user benefit`. Put upgrade requirements and changes that can affect files first. Explain where to find new controls, then list relevant fixes and remaining limits. The Windows job takes only the matching section, appends download links and the actual ZIP checksum, and fails if the entry is missing or duplicated. The release job publishes the generated text alongside one ZIP.

Use the exact Git tag as the GitHub release title, for example `v0.4.0`. Put feature descriptions and upgrade instructions in the body.
