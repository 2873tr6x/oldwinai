# Release procedure

1. Update Version in Directory.Build.props, changelog, compatibility notes and all localized READMEs. Run `./build.ps1` and the [manual checks](TESTING.md) appropriate to the release. Document gaps.
2. Push main and inspect [Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml). Create an annotated tag matching the assembly version, for example `git tag -a v0.2.1 -m "Release 0.2.1"`, then push that tag.
3. The tag build checks the version and runs the offline suite. The release job verifies the Windows artifact hash and publishes a regular GitHub release with two assets, oldwinai-win-x64.zip and SHA256SUMS.txt. Only that job receives contents write permission.
4. Download both assets from the same release and verify the ZIP against SHA256SUMS.txt. Report failures and issue a new version for changed code. Never replace an existing release tag. The current workflow marks releases as latest.

## Writing release notes

Start each changelog section with the exact heading format `## 0.4.2 · English summary / 中文摘要`. Use `### English` and `### 简体中文` in that order. Both sections must include release details. Use `####` for subheadings. Put upgrade requirements and changes that can affect files first. Explain where to find new controls, then list relevant fixes and remaining limits. The Windows job takes only the matching section, links both assets, and fails if the entry is missing, duplicated, missing either language or contains a raw SHA-256 value.

Use the exact Git tag as the GitHub release title, for example `v0.4.0`. Put feature descriptions and upgrade instructions in the body.

## Updating aria2

Before changing the Windows build, add the matching upstream archives and all libraries listed in README.mingw to the separate aria2-sources branch. Verify the upstream hashes, then pin the new source commit in THIRD_PARTY.md, all READMEs and the release notes. Keep the portable ZIP limited to runtime files and notices. Retain previous source commits.
