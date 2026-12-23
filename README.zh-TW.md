<p align="center"><img src="assets/logo.svg" width="88" alt="oldwinai"></p>
<h1 align="center">oldwinai</h1>
<p align="center"><a href="README.md">English</a> · <a href="README.zh-CN.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a></p>

[![Windows CI](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/2873tr6x/oldwinai/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/2873tr6x/oldwinai?color=007561)](https://github.com/2873tr6x/oldwinai/releases)
![Target](https://img.shields.io/badge/Windows_10-LTSC_2019_x64-10203b)
![Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-5054aa)
[![MIT](https://img.shields.io/badge/license-MIT-007561)](LICENSE)

**為舊版 Windows 設計的 AI 用戶端管理器。** 自選用戶端、比較本機與最新版本，分別取得、更新及啟動。

[下載正式版](https://github.com/2873tr6x/oldwinai/releases) · [使用與復原](docs/GUIDE.md) · [新增用戶端](docs/CLIENTS.md) · [回報問題](https://github.com/2873tr6x/oldwinai/issues/new/choose)

![oldwinai](assets/dashboard-3.png)

> [!IMPORTANT]
> 目標系統為 Windows 10 LTSC 2019（1809）x64。直接解壓縮 MSIX／APPX 主套件，略過安裝程式的版本檢查。程式不會註冊套件、安裝相依元件、補足系統 API 或設定服務。即使解壓縮成功，用戶端仍可能無法執行。

## 快速開始

1. 下載 [oldwinai-win-x64.zip](https://github.com/2873tr6x/oldwinai/releases/latest/download/oldwinai-win-x64.zip)，用 PowerShell 的 Get-FileHash 核對同一版本 [SHA256SUMS.txt](https://github.com/2873tr6x/oldwinai/releases/latest/download/SHA256SUMS.txt) 中的 SHA-256，完整解壓縮後執行根目錄的 **oldwinai.exe**，保留 tools 子資料夾。內附 aria2，無需另行安裝。[aria2 與相依函式庫原始碼](https://github.com/2873tr6x/oldwinai/tree/380f277afcce5a892eabb3924acb5b79b8bef9be)可另行下載。每個用戶端下載執行緒數可在設定中選擇 1–16，預設 4。介面顯示進度、大小、速度、實際連線數、已用與剩餘時間。程式未簽署。
2. 首次開啟時勾選需要的用戶端並繼續。可在設定中更改資料夾、語言、啟動時檢查與清理選項。預設使用系統代理，也支援免驗證的 HTTP、SOCKS5、SOCKS4a 代理或直接連線。
3. 選擇完成後是否啟動，按「取得」或「更新」。啟用至少兩個用戶端且全部可更新時，才會顯示「全部更新」。一次確認即可同時更新，保留各自的啟動選項。更新會結束對應資料夾內的用戶端程序，請先儲存工作。
4. 開啟「設定 → 關於」會檢查 GitHub 正式版。發現新版後，可選擇「更新並重新啟動」。請先儲存設定，確保程式資料夾可寫入。早於 0.4.0 的版本需先手動下載並解壓縮一次。

| 用戶端 | 微軟商店 | 套件識別碼 | 預設資料夾 |
| --- | --- | --- | --- |
| ChatGPT (Codex) | [9PLM9XGG6VKS](https://apps.microsoft.com/detail/9plm9xgg6vks) | `OpenAI.Codex` | `C:\ai_client\Codex` |
| Claude | [9P6K58THS811](https://apps.microsoft.com/detail/9p6k58ths811) | `AnthropicPBC.Claude` | `C:\ai_client\Claude` |

已有解壓縮版本請先備份，再將路徑指向含有 `AppxManifest.xml` 的根資料夾。ChatGPT (Codex) 只接受 `OpenAI.Codex`。取消勾選只會隱藏卡片。

![WPF](assets/parallel.gif)

箭頭指向較新的版本，變動的數字段以粗體顯示。勾號表示版本一致。

驗證與解壓縮按位元組顯示進度，解壓縮時也會顯示檔案數量。按右上角齒輪，再選「關於」查看版本與平台。

動圖使用模擬進度。每個用戶端可獨立下載及取消。驗證完成才關閉對應程序，開始覆蓋後無法取消。直接解壓縮並覆蓋同名檔案，**不備份、不復原**。寫入中斷後請排除故障，再按「重試」。清理只處理舊套件區塊對應表能驗證且新版不再提供的檔案。

## 本機建置

Windows · Visual Studio Build Tools (MSBuild, .NET desktop build tools) · .NET Framework 4.7.2 Targeting Pack

```powershell
./build.ps1
Expand-Archive ./artifacts/release/oldwinai-win-x64.zip ./artifacts/app -Force
./artifacts/app/oldwinai.exe
```

[Releases](https://github.com/2873tr6x/oldwinai/releases) · [Guide](docs/GUIDE.md) · [Add a client](docs/CLIENTS.md) · [更新紀錄（英文／簡體中文）](CHANGELOG.md) · [Report an issue](https://github.com/2873tr6x/oldwinai/issues/new/choose)

[MIT](LICENSE) · [第三方聲明](THIRD_PARTY.md) · [測試紀錄](docs/TESTING.md)
