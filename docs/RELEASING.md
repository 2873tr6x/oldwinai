# Release procedure

1. Update Version in Directory.Build.props, changelog, compatibility notes and all localized READMEs. Run `./build.ps1` and the [manual checks](TESTING.md) appropriate to the release. Document gaps.
2. Push main and inspect [Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml). Create an annotated tag matching the assembly version, for example `git tag -a v0.1.0 -m "Preview 0.1.0"`, then push that tag.
3. The tag build checks the version and runs the offline suite. The release job verifies the Windows artifact hash and publishes a GitHub prerelease with oldwinai.exe and SHA256SUMS.txt. Only that job receives contents write permission.
4. Download the published files and compare the hash. Report failures and issue a new version for changed code. Never replace an existing release tag. The current workflow always publishes previews.
