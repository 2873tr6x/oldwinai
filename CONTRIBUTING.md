# Contributing

Start with an issue describing the Windows build, client and expected behavior. For new clients, include the official distribution page and evidence about running unpacked. Follow [Add a client](docs/CLIENTS.md).

Use a focused branch. Keep network changes in the provider, preserve the three UI languages and include offline fixtures. Run `./build.ps1` on Windows. Update relevant docs and describe any untested live behavior in the pull request. Redact credentials, temporary URLs and local paths.

Be considerate and focus on reproducible evidence. Contributions are accepted under the [MIT license](LICENSE).

## Commits

Use a short English subject describing one observable change. For behavior changes, explain the previous problem, the new behavior and the tests or remaining limitations in the body. Keep independent changes in separate commits. Add matching English and Simplified Chinese entries for release changes. Follow the [release notes format](docs/RELEASING.md#writing-release-notes).
