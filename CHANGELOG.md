# Changelog · 更新日志

## 0.4.3 · Smaller portable download / 精简便携包

### English

- The Windows ZIP still includes aria2. [aria2 and its library sources](https://github.com/2873tr6x/oldwinai/tree/380f277afcce5a892eabb3924acb5b79b8bef9be) are now a separate download. No extra setup is needed.
- Updating in place leaves the previous `tools/aria2/source` folder on disk. You can delete that folder to reclaim space. Keep `tools/aria2/aria2c.exe`.

### 简体中文

- Windows 便携包保留了内置下载器，[aria2 和依赖库源码](https://github.com/2873tr6x/oldwinai/tree/380f277afcce5a892eabb3924acb5b79b8bef9be)改为按需下载，无需额外配置。
- 覆盖升级后，旧版的 `tools/aria2/source` 目录会保留。可以删除该目录释放空间，请保留 `tools/aria2/aria2c.exe`。

## 0.4.2 · Bilingual release notes / 双语更新日志

### English

- Read English and Simplified Chinese notes on the same page for every release since v0.1.0.
- Only documentation and publishing have changed. You can read the bilingual notes without upgrading from v0.4.1.

### 简体中文

- 在同一页面即可阅读英文和简体中文更新说明，涵盖从 v0.1.0 起的所有版本。
- 本次仅更新文档和发布流程。使用 v0.4.1 的用户无需升级即可阅读双语说明。

## 0.4.1 · Download checksums alongside each release / 校验文件随发布包一起提供

### English

- Download **SHA256SUMS.txt** alongside the Windows ZIP to verify your copy. Every previous release now has a checksum file for its original download.
- This release changes packaging and documentation only. If you already use v0.4.0, updating is optional.

### 简体中文

- 下载 Windows 版 ZIP 时，可同时下载 **SHA256SUMS.txt** 核对文件。历史版本也都提供与原始下载文件对应的校验文件。
- 本次仅调整打包方式和文档。已使用 v0.4.0 的用户可自行决定是否升级。

## 0.4.0 · Update oldwinai from About and connect through SOCKS / 在「关于」中更新 oldwinai，支持 SOCKS 代理

### English

#### Updating from an earlier version

Download **oldwinai-win-x64.zip** once and extract it into a writable folder. Keep the `tools` folder beside `oldwinai.exe`. Your saved preferences and client folders carry over.

#### What's new

- **Check for manager updates.** Open the gear menu and choose **About**. A check contacts GitHub for the latest stable version. You decide whether to download it.
- **Update & restart.** When a newer release is available, one click downloads the ZIP with aria2, checks its SHA-256 and executable version, then restarts oldwinai. No separate updater is required.
- **SOCKS5 and SOCKS4a.** Choose the protocol in Settings, enter an address such as `socks5://127.0.0.1:1080` and save. Catalog checks, client downloads and manager updates use the same preference. SOCKS authentication is unsupported.

#### Verification

The Windows suite covers 46 offline checks and a running program replacement test. A separate live test downloaded and verified v0.3.1 through SOCKS5. A complete upgrade between two published WPF versions remains untested.

### 简体中文

#### 从旧版升级

首次升级到此版本，请手动下载 **oldwinai-win-x64.zip** 并完整解压到可写目录。请将 `tools` 文件夹和 `oldwinai.exe` 放在同一目录。原有设置和客户端目录会保留。

#### 新功能

- **检查 oldwinai 更新**。点击齿轮打开「设置」，再选择「关于」。程序会向 GitHub 查询最新正式版，由你决定是否下载。
- **更新并重启**。发现新版后，点击一次即可通过 aria2 下载 ZIP。程序会校验 SHA-256 和可执行文件版本，然后重启，无需单独的更新器。
- **SOCKS5 和 SOCKS4a**。在设置中选择协议，输入代理地址（例如 `socks5://127.0.0.1:1080`）并保存。版本检查、客户端下载和 oldwinai 自更新共用这项设置。暂不支持需要身份验证的 SOCKS 代理。

#### 验证情况

Windows 测试包括 46 项离线检查和运行中程序的替换测试。另已通过 SOCKS5 实际下载并校验 v0.3.1。尚未验证两个已发布 WPF 版本之间的完整升级流程。

## 0.3.1 · Show Update all only when every client is ready / 所有客户端都可更新时才显示「全部更新」

### English

**Update all** now appears only when at least two enabled clients have local copies and every one has a newer version available. If a check is pending, a client is busy or just one app needs updating, use the individual cards.

### 简体中文

只有在至少启用两个客户端、每个客户端都有本机版本且都发现新版时，才会显示**「全部更新」**。如果还有检查未完成、某个客户端正在执行任务，或只有一个客户端需要更新，请使用各自卡片上的按钮。

## 0.3.0 · Update clients together and extract directly / 批量更新与直接解压

### English

#### Before you update

**Direct extraction overwrites matching files without a backup or rollback.** Save your work before confirming. If a write fails, fix the reported problem and choose **Retry** to extract the same version again.

#### What changed

- **Update all** starts available updates in parallel after one confirmation. Each client keeps its own launch preference.
- Verified packages now extract directly into the client folder, removing a separate pass that moved every file.
- The manager can close while a launch request is pending. A failed SHA-256 check leaves the client untouched, and download cleanup no longer holds the process open.
- Choose **Get** for a first download and **Update** for an existing copy. The gear opens Settings, where you can find **About**.

### 简体中文

#### 更新前请注意

**直接解压会覆盖同名文件，不保留备份，也不支持回滚。** 请在确认前保存工作。如果写入失败，请先解决提示的问题，再点击「重试」重新解压同一版本。

#### 功能变化

- 点击**「全部更新」**，一次确认即可并行更新多个客户端。每个客户端保留各自的启动选项。
- 校验通过后，程序直接将包解压到客户端目录，省去逐个移动文件的步骤。
- 等待客户端启动时可以关闭 oldwinai。SHA-256 校验失败不会改动客户端文件，清理下载文件也不会阻碍程序退出。
- 首次下载请选择「获取」，已有本机版本时请选择「更新」。点击齿轮打开「设置」即可找到「关于」。

## 0.2.2 · Fit version comparisons into smaller windows / 小窗口中的版本对比更紧凑

### English

- Version numbers sit next to their labels. Long versions scale down to fit a narrower dashboard.
- Release builds retry failed dependency downloads and verify the zlib source against the existing SHA-256.

### 简体中文

- 版本号紧跟对应标签。窗口较窄时，较长的版本号会自动缩小显示。
- 构建发布包时，依赖下载失败会自动重试，并使用原有的 SHA-256 校验 zlib 源码包。

## 0.2.1 · Compare versions and follow each update step / 对比版本并查看各阶段进度

### English

- Compare the local and latest versions side by side. Changed digits are highlighted.
- Follow verification and extraction by size. File counts, filenames and elapsed time show progress during extraction and replacement.
- Sizes and speeds use MB and KB labels with 1024-based calculations.
- Find the manager version and platform in **About**. This is the first stable release.

### 简体中文

- 并排显示本机版本和最新版本，突出显示有变化的数字。
- 校验和解压时显示已处理的数据量。解压和替换文件时显示文件数、文件名和已用时间。
- 文件大小和速度使用 MB、KB 标注，仍按 1024 进制计算。
- 在「关于」中可查看 oldwinai 版本和运行平台。这是首个正式版。

## 0.2.0 · Download with bundled aria2 / 内置 aria2 下载工具

### English

**Packaging change.** Extract the entire ZIP. Keep the new `tools` folder beside `oldwinai.exe`.

- Set 1–16 connections per client in Settings. The default is four.
- Track transferred bytes, speed, remaining time, elapsed time and active connections.
- Both projects target .NET Framework 4.7.2 and C# 7.3.

### 简体中文

**打包方式有变。** 请完整解压 ZIP，将新增的 `tools` 文件夹和 `oldwinai.exe` 放在同一目录。

- 在设置中可将每个客户端的下载连接数设为 1–16，默认 4。
- 下载时显示已传输的数据量、速度、预计剩余时间、已用时间和实际连接数。
- 主程序和测试项目均使用 .NET Framework 4.7.2 和 C# 7.3。

## 0.1.0 · First preview for Windows 10 LTSC 2019 / 面向 Windows 10 LTSC 2019 的首个预览版

### English

- Choose ChatGPT (Codex), Claude or both. Set a folder for each client and select English, Simplified Chinese or Traditional Chinese.
- Check versions and run independent downloads with system, HTTP or direct networking.
- Review each update before changes begin. This preview verifies downloads and supports rollback and optional cleanup of obsolete files.

Full client updates and launch compatibility on a clean LTSC system remained unverified in this preview.

### 简体中文

- 可选择 ChatGPT (Codex)、Claude 或两者，并分别指定目录。界面支持英文、简体中文和繁体中文。
- 可独立检查版本和下载，支持系统代理、自定义 HTTP 代理及直连。
- 每次更新前均需确认。此预览版支持下载校验、回滚和可选的旧文件清理。

此预览版尚未在全新 LTSC 系统上验证客户端的完整更新流程和启动兼容性。
