# Release procedure

1. Update Version in Directory.Build.props, changelog, compatibility notes and all localized READMEs. Run `./build.ps1` and the [manual checks](TESTING.md) appropriate to the release. Document gaps.
2. Push main and inspect [Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml). Create an annotated tag matching the assembly version, for example `git tag -a v0.2.1 -m "Release 0.2.1"`, then push that tag.
3. The tag build checks the version and runs the offline suite. The release job verifies the Windows artifact hash and publishes a regular GitHub release with one oldwinai-win-x64.zip and its SHA-256 in the release notes. Only that job receives contents write permission.
4. Download the published ZIP and compare the hash. Report failures and issue a new version for changed code. Never replace an existing release tag. The current workflow marks releases as latest.
