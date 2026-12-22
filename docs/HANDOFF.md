# Maintainer handoff

Read the [README](../README.md), [architecture](ARCHITECTURE.md), [extension guide](CLIENTS.md) and [validation record](TESTING.md). The preview targets net472 WPF x64 and has two registered modules. Build and test with `./build.ps1`. Follow [release steps](RELEASING.md) for tags.

Priorities are full installs on a disposable 1809 machine, proxy traffic validation and large-package timing. Do not test by terminating the client hosting a development session. Preserve explicit confirmation, separate per-client tasks, publisher checks, rollback and conservative cleanup. The display name ChatGPT (Codex) is pinned to OpenAI.Codex.

Record new evidence with date and boundaries. Never commit captured SOAP cookies, temporary URLs, local settings, real client data or build outputs.
