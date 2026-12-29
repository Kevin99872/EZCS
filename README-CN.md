<div align="center">

<img src="desktop/B3/Assets/app-icon-128.png" width="96" alt="EZCS Logo" />

# EZCS｜簡易 IT 程式設計考照系統

**離線優先、跨平台的資訊類證照練習平台 — 讓你直接在軟體裡進行考照練習，內建程式碼執行環境與 AI 助教。**

`TQC+` · `CPE` · `APCS` · `電腦軟體設計丙級技術士`

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.0-883AE3)](https://avaloniaui.net/)
[![SQLite](https://img.shields.io/badge/SQLite-local-003B57)](https://www.sqlite.org/)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-informational)]()

[English](README.md) · **繁體中文**

</div>

---

## 啟發原因

因應時代的快速發展，軟體工程師不再侷限於大學所學的技能。為了更準確地評估個人實力，企業常會參考 LeetCode、CPE、TQC 等證照。然而困境在於：每個人的時間有限，平日除了工作，還要應付各種繁忙事務，更需要支付大筆金錢給考照機構報名與學習。

**EZCS (簡易 IT 程式設計考照系統)** 正是為了解決這些痛點而生 —— 匯入的題庫皆儲存在本地、整個程式無需網路即可運行，並內建 AI 助教協助檢視程式碼。讓你隨時、在任何作業系統上，免費練習。

---

## 畫面預覽

### 開始畫面 — 快速模擬
選擇考照類型即可立即開始練習，題庫卡片顯示題數與考試時間。

![開始畫面](Assart/home.png)

### 題目與 Code Space
依考照類型、難度、狀態篩選題目，並在支援多檔案、語法上色與自訂輸入的編輯器中試跑程式。

![題目瀏覽與程式編輯器](Assart/problem-list.png)

### 已載入題庫
一眼掌握題庫數量、題目總數、作答題數與整體正確率。

![已載入題庫](Assart/loaded-banks.png)

### 本機 AI
在自己的電腦上執行 AI 助教：挑選推薦模型或從 Hugging Face 搜尋，透過 Ollama 運行。

![本機 AI 模型管理](Assart/local-ai.png)

### 主題樣式
深色、淺色、跟隨系統與毛玻璃主題，可調整字型並即時預覽。

![主題設定](Assart/themes.png)

<details>
<summary><b>更多畫面</b>（匯入、設定）</summary>

<br/>

| 匯入題庫 | 介面語言 |
| :---: | :---: |
| ![匯入](Assart/import.png) | ![一般設定](Assart/settings-general.png) |
| 可單題新增，或以 CSV / XLS / XLSX 批次匯入。 | 切換繁體中文與英文。 |

| 考試行為 | AI 模型 | 資料與執行環境 |
| :---: | :---: | :---: |
| ![考試設定](Assart/settings-exam.png) | ![AI 設定](Assart/settings-ai.png) | ![資料設定](Assart/settings-data.png) |
| 切換即時顯示答案、倒數計時、隨機排序、題數與難度。 | 選擇 Ollama、OpenAI、Claude 或自訂 API。 | 匯出作答紀錄、備份與還原題庫，並設定或自動安裝執行環境（Python、C++、.NET、Java）。 |

</details>

---

## 軟體特點

- **無網路環境可執行** —— 匯入的題庫皆為本地儲存，使用 **SQLite** 進行規劃及管理，作答與判題無需連網。
- **多系統泛用** —— 不管你是 Linux、macOS 還是 Windows，因 **Avalonia** 框架所帶來的便利性，每次 Release 都提供各系統的安裝檔（macOS 含 Intel 與 Apple Silicon）。
- **多種編譯方式通用** —— 支援 **Python、C、C++、C#、Java、JavaScript、Go、Rust、Ruby、PHP** 編譯及測試（v2.1.0 新增 C、JavaScript、Go、Rust、Ruby、PHP），判題引擎會實際執行你的程式碼並比對輸出是否與預期一致。
- **內建 AI 助教** —— 可使用本地 **Ollama** 模型對話（無需 API Key），也能串接 OpenAI、Claude 或任何相容 OpenAI 格式的服務。
- **進度追蹤** —— 一眼掌握各題庫進度、作答題數與整體正確率。
- **彈性匯入** —— 可單題新增，也可從 `CSV` / `XLS` / `XLSX` 批次匯入，並支援單題多筆測試資料。
- **豐富題庫** —— 提供 14 份題庫、共 1,307 題可下載，其中 CPE 500 題。程式本身不附題庫，請匯入你需要的題庫。
- **主題與語言** —— 多款介面主題，支援繁體中文與英文。
- **可調整的版面** —— 面板可拖曳換位置、調整大小或合併成分頁，版面與視窗位置會自動記住。

---

## 題庫下載

程式不內附題庫：第一次啟動時資料庫是空的，由你匯入需要的題庫。

最簡單：複製下方 CSV 連結，貼到程式 **匯入** 頁面的網址欄按 **從網址載入**（可直接貼 GitHub 檔案連結）；也可以另存檔案後，用選擇檔案或拖曳的方式載入。

| 題庫 | 題數 | 下載 | 資料夾 |
| --- | :---: | --- | --- |
| TQC+ Python | 90 | [TQC-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-problem-list/TQC-problems.csv) | [瀏覽](TQC-problem-list) |
| TQC+ C# | 60 | [TQC-CSharp-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-CSharp-problem-list/TQC-CSharp-problems.csv) | [瀏覽](TQC-CSharp-problem-list) |
| TQC+ Java | 54 | [TQC-Java-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-Java-problem-list/TQC-Java-problems.csv) | [瀏覽](TQC-Java-problem-list) |
| CPE | 500 | [CPE-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/CPE-problem-list/CPE-problems.csv) | [瀏覽](CPE-problem-list) |
| ICPC 世界總決賽精選（1991–2025） | 105 | [ICPC-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/ICPC-problem-list/ICPC-problems.csv) | [瀏覽](ICPC-problem-list) |
| APCS 觀念題 | 57 | [APCS-concept-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/APCS-concept-problem-list/APCS-concept-problems.csv) | [瀏覽](APCS-concept-problem-list) |
| APCS 實作題 | 52 | [APCS-implementation-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/APCS-implementation-problem-list/APCS-implementation-problems.csv) | [瀏覽](APCS-implementation-problem-list) |
| 電腦軟體設計丙級 | 55 | [SWD-C-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/SWD-C-problem-list/SWD-C-problems.csv) | [瀏覽](SWD-C-problem-list) |
| 電腦軟體設計乙級 | 20 | [SWD-B-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/SWD-B-problem-list/SWD-B-problems.csv) | [瀏覽](SWD-B-problem-list) |
| 工科技藝競賽 電腦軟體設計 | 114 | [Skills-Contest-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/Skills-Contest-problem-list/Skills-Contest-problems.csv) | [瀏覽](Skills-Contest-problem-list) |
| EZCS 原創 · Python 基礎 | 50 | [EZCS-Original-Python-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-Python-problem-list/EZCS-Original-Python-problems.csv) | [瀏覽](EZCS-Original-Python-problem-list) |
| EZCS 原創 · 演算法 | 50 | [EZCS-Original-Algorithms-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-Algorithms-problem-list/EZCS-Original-Algorithms-problems.csv) | [瀏覽](EZCS-Original-Algorithms-problem-list) |
| EZCS 原創 · 資料結構 | 50 | [EZCS-Original-DataStructures-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-DataStructures-problem-list/EZCS-Original-DataStructures-problems.csv) | [瀏覽](EZCS-Original-DataStructures-problem-list) |
| EZCS 原創 · 字串處理與數學 | 50 | [EZCS-Original-StringsMath-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-StringsMath-problem-list/EZCS-Original-StringsMath-problems.csv) | [瀏覽](EZCS-Original-StringsMath-problem-list) |

---

## 快速開始

### 系統需求（Windows）

| 項目 | 最低需求 |
| --- | --- |
| 作業系統 | Windows 10 22H2（組建 19045）或 Windows 11，64 位元 (x64) |
| 處理器 | 64 位元雙核心 |
| 記憶體 | 4 GB |
| 磁碟空間 | 約 200 MB；安裝 C/C++ 編譯器需再加約 1 GB（安裝過程需要 2.5 GB 可用空間） |
| 顯示卡 | 不需要獨立顯示卡 |

較舊的 Windows 10 版本或許可以執行，但不在支援範圍。不支援 Windows 7、Windows 8.1 與 32 位元 Windows。使用本機 AI 需要更多記憶體與磁碟空間，用量依模型而定。

### 安裝（推薦）

到 **[Releases](../../releases)** 頁面下載對應系統的安裝檔（目前版本：**v2.2.0**）。安裝檔已內含執行環境，不需另外安裝 .NET。

| 系統 | 檔案 | 安裝方式 |
| --- | --- | --- |
| Windows 10 22H2 / 11 (x64) | `EZCS-<版本>-windows-x64.msi` | 雙擊後依精靈操作 (每位使用者安裝，不需要系統管理員權限)。另提供免安裝的 `.zip`。 |
| Debian / Ubuntu (x64) | `ezcs_<版本>_amd64.deb` | `sudo apt install ./ezcs_<版本>_amd64.deb` |
| 其他 Linux (x64) | `EZCS-<版本>-linux-x64.tar.gz` | 解壓縮後執行 `./install.sh` (安裝到 `~/.local`；用 `sudo` 執行則安裝給所有使用者)。 |
| macOS (Apple Silicon / Intel) | `EZCS-<版本>-macos-arm64.dmg` / `-x64.dmg` | 開啟 `.dmg` 並把 App 拖到「應用程式」。App 未經 Apple 公證：先開啟一次 (會被 macOS 擋下)，再到 **系統設定 → 隱私權與安全性** 按 **強制打開**。 |

作答紀錄與設定都存放在使用者資料夾，升級或解除安裝不會刪除它們。

### 第一次啟動：匯入題庫

程式一開始是空的資料庫。到 **匯入** 頁面貼上[題庫下載](#題庫下載)的 CSV 連結，按 **從網址載入** (或選擇 / 拖曳已下載的檔案)，再執行匯入，首頁就會出現該題庫。

### 設定編譯路徑

進入 **設定 → 資料管理 → 執行環境**，依自己的系統設定路徑：

| 執行環境 | 預設值 | 說明 |
| --- | --- | --- |
| Python | `python` / `python.exe` 完整路徑 | Python 題目所需 |
| C++ | `g++` | C++ 題目所需。Windows 按 **自動安裝** 會自動下載並安裝編譯器 (WinLibs GCC) |
| .NET | `dotnet` | C# 題目所需 |
| Java | `java` | Java 題目所需（Java 11 以上） |
| C / JavaScript / Go / Rust / Ruby / PHP | `gcc` / `node` / `go` / `rustc` / `ruby` / `php` | 可用下方的一鍵腳本安裝，或自行安裝；不在 PATH 時，到同一區塊的 **其他語言** 填入路徑 |

Python、C++、.NET、Java 旁的 **自動安裝** (或 **全部自動配置**) 會先偵測已安裝的環境，找不到才透過 winget (Windows)、Homebrew (macOS) 或 apt (Debian / Ubuntu) 安裝。

### 一鍵安裝所有語言

[`scripts/setup`](scripts/setup) 內的腳本會補齊 Python、C、C++、C#、Java、JavaScript、Go、Rust、Ruby、PHP 中缺少的語言，並各編譯執行一個小程式確認可用。先[下載專案](https://github.com/Kevin99872/EZCS/archive/refs/heads/main.zip)並解壓縮，然後：

- **Windows：** 雙擊 `scripts\setup\install-languages.cmd`。使用 winget，C/C++ 則下載與程式內建相同的 WinLibs GCC。
- **Linux (apt / dnf / pacman) 與 macOS (Homebrew)：** 執行 `bash scripts/setup/install-languages.sh`。

兩者都會先列出要做的事，詢問後才安裝。完成後請重新啟動 EZCS。

| 用途 | Windows | Linux / macOS |
| --- | --- | --- |
| 只檢查 | `-Check` | `--check` |
| 列出計畫但不安裝 | `-DryRun` | `--dry-run` |
| 只處理指定語言 | `-Only go,rust` | `--only go,rust` |
| 不詢問 | `-Yes` | `--yes` |

### （選用）啟用 AI 助教

- **本機免費：** 開啟 **本機 AI** 頁面 —— 可自動安裝並啟動 Ollama、搜尋 Hugging Face 的 GGUF 模型、下載你挑選的模型，並設為 AI 助教使用的模型。
- **雲端：** 於 **設定 → AI 模型** 填入 OpenAI / Claude 的 API Key，或新增任何相容 OpenAI 格式的服務 (OpenRouter、Groq、DeepSeek、LM Studio ...) 作為自訂 API。
- 在結算頁的聊天室提問，AI 助教會知道題目、你的程式碼與判題輸出。

---

## 從原始碼建置

**前置需求：** [.NET 10 SDK](https://dotnet.microsoft.com/download)。打包安裝檔另需 Python 3。

```bash
git clone https://github.com/Kevin99872/EZCS.git
cd EZCS/desktop/B3

# 執行（從原始碼執行時，使用 desktop/B3/Data 內的資料庫）
dotnet run

# 打包安裝檔（於專案根目錄執行；輸出在 dist/<版本>/，已被 git 忽略）
cd ../..
python scripts/package/package.py all
```

版本號只有一個來源：`desktop/B3/B3.csproj` 的 `<Version>`。腳本會產生「這台機器做得到」的部分：Windows 的 `.msi` 需要在 Windows 上 (WiX)、macOS 的 `.dmg` 需要在 macOS 上，Linux 的 `.deb` / `.tar.gz` 在任何系統都能產生。

**發布新版：** 修改 `<Version>`、commit，然後推送標籤 (例如 `v2.1.0`)。`Release` 工作流程會在 Windows / Linux / macOS 的 runner 上各自打包，並發布到 GitHub Releases。

---

## 技術框架

| 層級 | 技術 |
| --- | --- |
| UI 框架 | Avalonia 12.0（Fluent 主題），以 CommunityToolkit.Mvvm 實作 MVVM |
| 執行環境 | .NET 10.0 |
| 資料庫 | SQLite（透過 Entity Framework Core 10） |
| 試算表匯入 | NPOI |
| AI 後端 | Ollama / OpenAI / Claude / 相容 OpenAI 的 API / 本地 Transformers |
| 程式碼判題 | 外部 Python / g++ / gcc / dotnet / Java / Node.js / Go / Rust / Ruby / PHP 程序 |

---

## 調整版面

**題目**、**考試**、**考試結果**與**樣式**頁面由多個面板組成，可以自由調整：

- **移動**：拖曳面板標題到另一個面板的上、下、左、右；放到標題列上則合併成分頁。拖曳時會標示放下後的位置，按住 `Shift` 改為兩個面板互換，按 `Esc` 取消。
- **調整大小**：拖曳面板之間的間隙；按兩下可平均分配。
- **收合與關閉**：使用標題列的箭頭或 `×`。關閉的面板可從側欄的「版面」重新開啟。
- **側欄**：拖曳上方區域可移到視窗另一側，拖曳邊緣可調整寬度。
- **還原**：「版面」選單可還原目前頁面或所有頁面的預設版面。

面板版面、側欄、視窗大小與位置會在下次開啟時還原，存放在設定檔旁的 `layout.json`。

---

## 題庫匯入格式

匯入頁面支援兩種方式：

- **單題新增**：直接輸入題目代碼、考照種類、題目敘述、解法程式碼，以及多筆測試資料與驗證資料。
- **表單匯入**：支援 `.csv`、`.xls`、`.xlsx`，可一次選多個檔案、直接拖曳到頁面，或貼上網址載入；每一列代表一筆測試資料，相同 `ProblemCode` 的列會合併成同一題（跨檔案也會合併）。取消勾選「覆蓋」可略過已存在的題目代碼，匯入結果會顯示新增、更新、略過的題數；`py`、`cpp`、`js` 等語言簡稱會自動轉成標準名稱。

### 欄位規格

匯入表單請依下列欄位順序建立：

```
ProblemCode, ExamType, Title, Description, Difficulty, Status,
SolutionLanguage, SolutionCode, OrderIndex, IsExample, TestInput, ExpectedOutput
```

### 範例值

| 欄位 | 範例 |
| --- | --- |
| `ProblemCode` | `PYD101` |
| `ExamType` | `TQC` |
| `Difficulty` | `1 / 2 / 3` 或 `簡單 / 中等 / 困難` |
| `Status` | `Draft` 或 `Active`（只有 `Active` 的題目會出現在考試中） |
| `IsExample` | `True / False`、`是 / 否` |

> 在應用程式的「匯入題庫」頁面可直接下載 CSV 模板，下載後可用 Excel、LibreOffice 或其他試算表工具編輯，再匯入系統。

---

## 參考

- **EZTest** —— 英文考照
- **TronClass** —— 大學學習網站
- 啟發本專案的考照電腦補習班

## 授權

- **程式、網站與腳本**：[MIT](LICENSE)。
- **四份 EZCS 原創題庫**：[MIT-NC](LICENSE-QUESTION-BANKS.md)，可自由使用、修改與分享，但不得作商業用途。
- **其他題庫**：不在上述授權範圍內，請見各資料夾的 README。
- **第三方元件**：[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

---

<div align="center">
<sub>以 Avalonia 打造 · 獻給寧願動手練習也不想付大錢的學習者。</sub>
</div>
