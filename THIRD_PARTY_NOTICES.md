# Third-Party Notices / 第三方元件授權聲明

EZCS (desktop/B3) 使用下列第三方開源元件。授權欄位取自本機 NuGet 快取中各套件的 `.nuspec`
（`~/.nuget/packages/<id>/<version>/`）以及建置時產生的 `desktop/B3/obj/project.assets.json`，
產生日期 2026-12-23。標示「未能由套件 metadata 驗證」者是依專案官方資訊填寫，發佈前請再核對。

各授權全文請見該專案的原始碼庫或 https://licenses.nuget.org/<SPDX 代碼>。
MIT / Apache-2.0 / BSD 要求在散布（含二進位）時保留版權與授權聲明；本檔與安裝檔內附的副本即為此用途。
打包腳本 (`scripts/package/package.py`) 會把本檔放進每一種安裝包：Windows / Linux 在程式資料夾，macOS 在 `EZCS.app/Contents/Resources`。

## 1. 直接相依套件（B3.csproj）

| 套件 | 版本 | 授權（metadata） | 備註 |
| --- | --- | --- | --- |
| Avalonia | 12.0.2 | MIT | UI 框架，https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Desktop | 12.0.2 | MIT | |
| Avalonia.Themes.Fluent | 12.0.2 | MIT | |
| Avalonia.Fonts.Inter | 12.0.2 | MIT（套件程式碼） | 內含 Inter 字型，見第 3 節 |
| Avalonia.Controls.ColorPicker | 12.0.2 | MIT | |
| Avalonia.AvaloniaEdit | 12.0.0 | MIT | 程式碼編輯器，https://github.com/AvaloniaUI/AvaloniaEdit |
| CommunityToolkit.Mvvm | 8.4.1 | MIT | |
| NPOI | 2.8.2 | 套件宣告 `OSMFEULA.txt`（Open Source Maintenance Fee Agreement）；原始碼為 Apache-2.0 | 重要，見第 2 節 |
| System.Security.Cryptography.Xml | 11.0.1 | MIT | 覆寫 NPOI 的舊版相依 |
| System.Security.Cryptography.ProtectedData | 10.0.16 | MIT | 在 Windows 上加密 API Key |
| Microsoft.Extensions.Caching.Memory | 10.0.11 | MIT | |
| Microsoft.EntityFrameworkCore | 10.0.11 | MIT | |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.11 | MIT | |
| Microsoft.EntityFrameworkCore.Design | 10.0.11 | MIT | 設計時工具；其相依（Roslyn 等）不應隨發佈檔散布，見第 4 節 |
| AvaloniaUI.DiagnosticsSupport | 2.2.1 | 套件 metadata 未宣告授權 | 僅 Debug 組態使用，csproj 在非 Debug 時 `IncludeAssets=None`，不隨發佈檔散布 |

## 2. NPOI 2.8.2

- NPOI 原始碼採 Apache-2.0。
- NuGet 上 2.8.2 的預編譯二進位另附「Open Source Maintenance Fee Agreement」(OSMFEULA.txt)；
  EZCS 為非營利的免費專案，不屬於該協議收費對象。詳細條款請見該檔。

## 3. 字型

- Inter（由 Avalonia.Fonts.Inter 內嵌）：Inter 專案 (https://github.com/rsms/inter) 以 SIL Open Font License 1.1 發佈。
  此項未能由套件 metadata 驗證（nuspec 只標示套件程式碼為 MIT），發佈前請對照 Avalonia.Fonts.Inter 內嵌字型檔的授權。
  OFL 允許隨軟體散布，但不得單獨販售字型本身，且需保留版權聲明。
- 介面字型家族設定為 Segoe UI Variable Text / Microsoft JhengHei UI / Noto Sans TC，皆為使用者系統字型，程式不內嵌，無散布問題。

## 4. 傳遞相依（project.assets.json 解析結果）

下列皆由套件 metadata 取得授權代碼。

MIT：
Avalonia.BuildServices 11.3.2、Avalonia.FreeDesktop 12.0.2、Avalonia.FreeDesktop.AtSpi 12.0.2、
Avalonia.HarfBuzz 12.0.2、Avalonia.Native 12.0.2、Avalonia.Remote.Protocol 12.0.2、Avalonia.Skia 12.0.2、
Avalonia.Win32 12.0.2、Avalonia.X11 12.0.2、SkiaSharp 3.119.4（及 NativeAssets.Win32 / macOS / Linux /
Linux.NoDependencies / WebAssembly）、HarfBuzzSharp 8.3.1.3（及 NativeAssets Win32 / macOS / Linux / WebAssembly）、
MicroCom.Runtime 0.11.4、Tmds.DBus.Protocol 0.92.0、Newtonsoft.Json 13.0.4、
Microsoft.Data.Sqlite.Core 10.0.11、Microsoft.EntityFrameworkCore.Abstractions / Analyzers / Relational / Sqlite.Core 10.0.11、
Microsoft.Extensions.Caching.Abstractions / Configuration.Abstractions / DependencyInjection(.Abstractions) /
DependencyModel / Logging(.Abstractions) / Options / Primitives 10.0.11、Microsoft.IO.RecyclableMemoryStream 3.0.1、
System.Formats.Asn1 11.0.1、System.Security.Cryptography.Pkcs 11.0.1、System.CodeDom 6.0.0。

NPOI 的傳遞相依（皆 MIT）：SharpZipLib 1.4.2、BouncyCastle.Cryptography 2.6.2、MathNet.Numerics.Signed 5.0.0、
ExtendedNumerics.BigDecimal 2025.1001.2.129、Enums.NET 5.0.0、ZString 2.6.0。

Apache-2.0：
SQLitePCLRaw.core / provider.e_sqlite3 / lib.e_sqlite3 / bundle_e_sqlite3 2.1.12。
其內含的原生 SQLite 函式庫屬公眾領域 (public domain)，此點未能由套件 metadata 驗證，依 SQLite 官方聲明填寫。

BSD 風格（套件宣告為 LICENSE 檔）：
Avalonia.Angle.Windows.Natives 2.1.25547.20250602（ANGLE，LICENSE 檔開頭為 "Copyright 2018 The ANGLE Project Authors"
並含 BSD 式 redistribution 條款，已讀取確認）。散布時須保留該 LICENSE 檔內容。

僅設計時 / 建置時（由 Microsoft.EntityFrameworkCore.Design 帶入，metadata 皆為 MIT，不應隨發佈檔散布；
若發佈目錄出現請移除，或將該套件設為 `PrivateAssets=all`）：
Microsoft.CodeAnalysis.* 5.0.0、Microsoft.Build.Framework 18.0.2、Microsoft.VisualStudio.SolutionPersistence 1.0.52、
Mono.TextTemplating 3.0.0、Humanizer.Core 2.14.1、System.Composition.* 9.0.0。

底層元件（依各專案官方資訊填寫，未能由套件 metadata 驗證）：Skia 為 BSD-3-Clause；HarfBuzz 為 MIT 風格授權（"Old MIT"）。

自包含發佈檔另外含有 .NET 執行階段（Microsoft.NETCore.App.Runtime 10.0.x，MIT，© .NET Foundation and Contributors）；
其內含元件的聲明見該 NuGet 套件的 `THIRD-PARTY-NOTICES.TXT`，或 https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT。

## 5. 執行時下載或呼叫的外部工具（不隨安裝檔散布）

EZCS 的判題器與設定頁會引導使用者自行安裝下列工具，程式本身不內含其二進位檔。
因為是使用者自行下載、EZCS 只呼叫，通常不產生散布義務；但若日後把任何一項打包進安裝檔，必須另行取得並附上其授權。
以下授權依各專案官方公告填寫，未能由本機 metadata 驗證：

- Python：PSF License。https://www.python.org/downloads/
- Eclipse Temurin / OpenJDK：GPL-2.0 with Classpath Exception。https://adoptium.net/
- .NET SDK：MIT。https://dotnet.microsoft.com/download
- WinLibs (GCC / MinGW-w64)：GPL-3.0 含 GCC Runtime Library Exception，另含多個元件各自授權；
  由 `WinLibsInstaller.cs` 的固定網址從 GitHub (brechtsanders/winlibs_mingw) 下載。https://winlibs.com/
- Ollama：MIT；其下載的模型各有自己的授權（例如 Qwen、Llama、Gemma 系列條款各異），
  使用者自行下載時由使用者遵守。若 EZCS 日後預設推薦或預載特定模型，須先檢查該模型的授權條款。

## 6. 題庫內容

題庫（各 `*-problem-list` 資料夾）不是第三方軟體元件，其著作權依各題庫資料夾內的 README 說明。
