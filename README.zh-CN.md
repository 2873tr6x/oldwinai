<p align="center"><img src="assets/logo.svg" width="88" alt="oldwinai"></p>
<h1 align="center">oldwinai</h1>
<p align="center"><a href="README.md">English</a> · <a href="README.zh-CN.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a></p>

[![Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/2873tr6x/oldwinai?color=007561)](https://github.com/2873tr6x/oldwinai/releases)
![Target](https://img.shields.io/badge/Windows_10-LTSC_2019_x64-10203b)
![Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-5054aa)
[![MIT](https://img.shields.io/badge/license-MIT-007561)](LICENSE)

**面向旧版 Windows 的 AI 客户端管理器。** 自选客户端，查看本地和最新版本，独立获取、更新和启动。

[下载正式版](https://github.com/2873tr6x/oldwinai/releases) · [使用与恢复](docs/GUIDE.md) · [新增客户端](docs/CLIENTS.md) · [反馈问题](https://github.com/2873tr6x/oldwinai/issues/new/choose)

![oldwinai](assets/dashboard-2.png)

> [!IMPORTANT]
> 目标系统为 Windows 10 LTSC 2019（1809）x64。通过解压 MSIX／APPX 主包跳过安装器的版本检查。不会注册包、安装依赖、补齐系统 API 或配置服务。即使解压成功，客户端仍可能无法运行。

## 快速开始

1. 下载 [oldwinai-win-x64.zip](https://github.com/2873tr6x/oldwinai/releases/latest/download/oldwinai-win-x64.zip)，用 PowerShell 的 Get-FileHash 核对同一版本 [SHA256SUMS.txt](https://github.com/2873tr6x/oldwinai/releases/latest/download/SHA256SUMS.txt) 中的 SHA-256，完整解压后运行根目录的 **oldwinai.exe**，保留 tools 子目录。内置 aria2，无需单独安装。[aria2 和依赖库源码](https://github.com/2873tr6x/oldwinai/tree/380f277afcce5a892eabb3924acb5b79b8bef9be)可单独下载。每个客户端下载线程数可在设置中选择 1–16，默认 4。界面显示进度、大小、速度、实际连接数、已用和剩余时间。程序未签名。
2. 首次打开时勾选所需客户端并继续。可在设置中更改目录、语言、启动时检查和清理选项。默认使用系统代理，也支持无需认证的 HTTP、SOCKS5、SOCKS4a 代理或直连。
3. 选择完成后是否启动，点击「获取」或「更新」。启用至少两个客户端且全部可更新时，才显示「全部更新」。一次确认即可并行更新，保留各自的启动选项。更新会结束对应目录内的客户端进程，请先保存工作。
4. 打开「设置 → 关于」会检查 GitHub 正式版。发现新版后，可选择「更新并重启」。请先保存设置，确保程序目录可写。早于 0.4.0 的版本需先手动下载并解压一次。

| 客户端 | 微软商店 | 包身份 | 默认目录 |
| --- | --- | --- | --- |
| ChatGPT (Codex) | [9PLM9XGG6VKS](https://apps.microsoft.com/detail/9plm9xgg6vks) | `OpenAI.Codex` | `C:\ai_client\Codex` |
| Claude | [9P6K58THS811](https://apps.microsoft.com/detail/9p6k58ths811) | `AnthropicPBC.Claude` | `C:\ai_client\Claude` |

已有解压版请先备份，再把目录指向含有 `AppxManifest.xml` 的根目录。ChatGPT (Codex) 只匹配 `OpenAI.Codex`。取消勾选只会隐藏卡片。

![WPF](assets/parallel.gif)

箭头指向较新的版本，变化的数字段加粗显示。对勾表示版本一致。

校验和解压按字节显示进度，解压时也显示文件数。点击右上角齿轮，再选「关于」查看版本和平台。

动图使用模拟进度。每个客户端可独立下载和取消。校验完成才关闭对应进程，开始覆盖后不可取消。直接解压并覆盖同名文件，**不备份、不回滚**。写入中断后请排除故障，再点击「重试」。清理仅处理旧包块映射能验证且新版不再提供的文件。

## 本地构建

Windows · Visual Studio Build Tools (MSBuild, .NET desktop build tools) · .NET Framework 4.7.2 Targeting Pack

```powershell
./build.ps1
Expand-Archive ./artifacts/release/oldwinai-win-x64.zip ./artifacts/app -Force
./artifacts/app/oldwinai.exe
```

[Releases](https://github.com/2873tr6x/oldwinai/releases) · [Guide](docs/GUIDE.md) · [Add a client](docs/CLIENTS.md) · [更新日志（中英双语）](CHANGELOG.md) · [Report an issue](https://github.com/2873tr6x/oldwinai/issues/new/choose)

[MIT](LICENSE) · [第三方声明](THIRD_PARTY.md) · [测试记录](docs/TESTING.md)
