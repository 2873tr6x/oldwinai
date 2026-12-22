# Notices

The OpenAI and Claude symbols in [client modules](src/Clients) come from [LobeHub Icons](https://github.com/lobehub/lobe-icons) via `@lobehub/icons-static-svg` (openai.svg and claude-color.svg). The [MIT notice](assets/LICENSE-LobeHub) is also embedded in the executable. The symbols identify third-party products. All trademarks belong to their respective owners.

oldwinai is independent of Microsoft, OpenAI and Anthropic. No client packages are distributed here. Their terms continue to apply.

The Microsoft update protocol implementation was adapted from the author's earlier AI Client Updater project. Protocol research references include [StoreLib](https://github.com/StoreDev/StoreLib), [Get-MSStoreDownloadLinks](https://github.com/1NobleCyber/Get-MSStoreDownloadLinks) and [ms-store-download](https://github.com/Dj0ulo/ms-store-download). None is required at runtime.

## aria2

The ZIP includes the unmodified [aria2 1.37.0 Windows x64 build 1](https://github.com/aria2/aria2/releases/tag/release-1.37.0) as an independent command-line program. See tools/aria2/COPYING (GPL v2) and accompanying notices. The MIT grant for oldwinai does not cover this executable or its dependencies. Corresponding upstream source archives in tools/aria2/source include Windows build instructions in the aria2 archive and the libraries listed by README.mingw. See tools/package.ps1 for URLs and digests.
