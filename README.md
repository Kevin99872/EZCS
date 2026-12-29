<div align="center">

<img src="desktop/B3/Assets/app-icon-128.png" width="96" alt="EZCS logo" />

# EZCS

**Easy IT Programming Certification System — an offline-first, cross-platform practice platform for IT certification exams, with a built-in code runner and an AI tutor.**

`TQC+` · `CPE` · `APCS` · `Technician Class C`

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.0-883AE3)](https://avaloniaui.net/)
[![SQLite](https://img.shields.io/badge/SQLite-local-003B57)](https://www.sqlite.org/)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-informational)]()

**English** · [繁體中文](README-CN.md)

</div>

---

## Why this project

As the software industry evolves, engineers are increasingly measured against certifications — LeetCode, CPE, TQC, and the like. But preparing for them is expensive and time-consuming: registration fees, prep-course costs, and hours that working professionals simply don't have.

**EZCS** removes those barriers. The question banks you import live locally, the whole app runs without an internet connection, and an integrated AI tutor reviews your code — so you can practice anytime, on any OS, for free.

---

## Screenshots

### Home — Quick Simulation
Pick a certification and start practicing right away. Each question bank card shows its size and time limit.

![Home page](Assart/home.png)

### Questions & Code Space
Filter by exam type, difficulty, or status, read the problem, and run your solution in a multi-file editor with syntax highlighting and custom input.

![Question browser and code editor](Assart/problem-list.png)

### Loaded Banks
See your question banks, total questions, attempts, and overall accuracy.

![Loaded question banks](Assart/loaded-banks.png)

### Local AI
Run the AI tutor on your own computer: pick a recommended model or search Hugging Face, all powered by Ollama.

![Local AI model management](Assart/local-ai.png)

### Themes
Dark, light, follow-system, and frosted-glass themes, with font settings and a live preview.

![Theme settings](Assart/themes.png)

<details>
<summary><b>More screens</b> (import, settings)</summary>

<br/>

| Import Questions | Language |
| :---: | :---: |
| ![Import](Assart/import.png) | ![General settings](Assart/settings-general.png) |
| Add single questions or bulk-import via CSV / XLS / XLSX. | Switch between Traditional Chinese and English. |

| Exam Behavior | AI Model | Data & Runtimes |
| :---: | :---: | :---: |
| ![Exam settings](Assart/settings-exam.png) | ![AI settings](Assart/settings-ai.png) | ![Data settings](Assart/settings-data.png) |
| Toggle instant answers, countdown, shuffle, question count, and difficulty. | Choose Ollama, OpenAI, Claude, or a custom API. | Export records, back up and restore banks, and set or auto-install runtimes (Python, C++, .NET, Java). |

</details>

---

## Features

- **Works fully offline** — Imported question banks are stored locally and managed with **SQLite**. Practising and judging need no network.
- **Truly cross-platform** — Built on **Avalonia**; every release ships builds for **Windows, Linux, and macOS** (Intel & Apple Silicon).
- **Multi-language code runner** — Compile and test with **Python, C, C++, C#, Java, JavaScript, Go, Rust, Ruby, and PHP** (v2.1.0 added C, JavaScript, Go, Rust, Ruby and PHP); the judge runs your code and compares actual output against expected output.
- **Built-in AI tutor** — Chat with a local **Ollama** model (no API key required), or connect OpenAI, Claude, or any OpenAI-compatible service.
- **Progress tracking** — Per-bank progress, attempt counts, and overall accuracy at a glance.
- **Flexible import** — Add questions one at a time or bulk-import from `CSV` / `XLS` / `XLSX`, including multiple test cases per question.
- **Large question banks** — 1,307 problems in 14 downloadable banks, 500 of them CPE. The app itself starts empty; import the banks you want.
- **Themes & languages** — Multiple themes, with a Traditional Chinese or English interface.
- **Adjustable layout** — Drag panels to rearrange, resize or stack them as tabs; the layout and window position are remembered.

---

## Question Bank Downloads

The app does not bundle any question bank: on first launch the database is empty, and you import the banks you want.

Easiest: copy a CSV link below and paste it into the **Import** page's URL box (**Load from URL**; GitHub file links work). Or save the file and pick / drag it onto the page.

| Question bank | Questions | Download | Folder |
| --- | :---: | --- | --- |
| TQC+ Python | 90 | [TQC-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-problem-list/TQC-problems.csv) | [Browse](TQC-problem-list) |
| TQC+ C# | 60 | [TQC-CSharp-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-CSharp-problem-list/TQC-CSharp-problems.csv) | [Browse](TQC-CSharp-problem-list) |
| TQC+ Java | 54 | [TQC-Java-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/TQC-Java-problem-list/TQC-Java-problems.csv) | [Browse](TQC-Java-problem-list) |
| CPE | 500 | [CPE-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/CPE-problem-list/CPE-problems.csv) | [Browse](CPE-problem-list) |
| ICPC World Finals selection (1991–2025) | 105 | [ICPC-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/ICPC-problem-list/ICPC-problems.csv) | [Browse](ICPC-problem-list) |
| APCS Concepts | 57 | [APCS-concept-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/APCS-concept-problem-list/APCS-concept-problems.csv) | [Browse](APCS-concept-problem-list) |
| APCS Implementation | 52 | [APCS-implementation-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/APCS-implementation-problem-list/APCS-implementation-problems.csv) | [Browse](APCS-implementation-problem-list) |
| Software Design, Class C | 55 | [SWD-C-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/SWD-C-problem-list/SWD-C-problems.csv) | [Browse](SWD-C-problem-list) |
| Software Design, Class B | 20 | [SWD-B-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/SWD-B-problem-list/SWD-B-problems.csv) | [Browse](SWD-B-problem-list) |
| Skills Competition, Software Design | 114 | [Skills-Contest-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/Skills-Contest-problem-list/Skills-Contest-problems.csv) | [Browse](Skills-Contest-problem-list) |
| EZCS Original · Python Basics | 50 | [EZCS-Original-Python-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-Python-problem-list/EZCS-Original-Python-problems.csv) | [Browse](EZCS-Original-Python-problem-list) |
| EZCS Original · Algorithms | 50 | [EZCS-Original-Algorithms-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-Algorithms-problem-list/EZCS-Original-Algorithms-problems.csv) | [Browse](EZCS-Original-Algorithms-problem-list) |
| EZCS Original · Data Structures | 50 | [EZCS-Original-DataStructures-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-DataStructures-problem-list/EZCS-Original-DataStructures-problems.csv) | [Browse](EZCS-Original-DataStructures-problem-list) |
| EZCS Original · Strings & Math | 50 | [EZCS-Original-StringsMath-problems.csv](https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-StringsMath-problem-list/EZCS-Original-StringsMath-problems.csv) | [Browse](EZCS-Original-StringsMath-problem-list) |

---

## Quick Start

### System requirements (Windows)

| Item | Minimum |
| --- | --- |
| OS | Windows 10 22H2 (build 19045) or Windows 11, 64-bit (x64) |
| CPU | 64-bit, dual-core |
| Memory | 4 GB |
| Disk space | About 200 MB, plus about 1 GB if you install the C/C++ compiler (2.5 GB free during its installation) |
| Graphics | No dedicated GPU needed |

Earlier Windows 10 builds may work but are not supported. Windows 7, Windows 8.1 and 32-bit Windows are not supported. Local AI models need extra memory and disk space, depending on the model.

### Install (recommended)

Download the installer for your OS from the **[Releases](../../releases)** page (current version: **v2.2.0**). Builds are self-contained — no .NET install needed.

| OS | File | Install |
| --- | --- | --- |
| Windows 10 22H2 / 11 (x64) | `EZCS-<version>-windows-x64.msi` | Double-click and follow the wizard (per-user install, no admin rights needed). A portable `.zip` is also provided. |
| Debian / Ubuntu (x64) | `ezcs_<version>_amd64.deb` | `sudo apt install ./ezcs_<version>_amd64.deb` |
| Other Linux (x64) | `EZCS-<version>-linux-x64.tar.gz` | Extract, then run `./install.sh` (installs to `~/.local`; run with `sudo` for all users). |
| macOS (Apple Silicon / Intel) | `EZCS-<version>-macos-arm64.dmg` / `-x64.dmg` | Open the `.dmg` and drag the app to Applications. The app is not notarized: open it once (macOS blocks it), then go to **System Settings → Privacy & Security** and click **Open Anyway**. |

Your progress and settings are stored in your user profile, so upgrading or uninstalling never deletes them.

### First launch: import a question bank

The app starts with an empty database. Open the **Import** page, paste a CSV link from [Question Bank Downloads](#question-bank-downloads) and choose **Load from URL** (or pick / drag a downloaded file), then import. The bank appears on the home page right after.

### Configure compiler paths

Go to **Settings → Data Management → Runtime Environment** and set the paths for your platform:

| Runtime | Default | Notes |
| --- | --- | --- |
| Python | `python` / full path to `python.exe` | Required for Python questions |
| C++ | `g++` | Required for C++ questions. On Windows, **Auto Install** downloads and installs the compiler (WinLibs GCC) for you. |
| .NET | `dotnet` | Required for C# questions |
| Java | `java` | Required for Java questions (Java 11 or later) |
| C / JavaScript / Go / Rust / Ruby / PHP | `gcc` / `node` / `go` / `rustc` / `ruby` / `php` | Use the one-click script below or install them yourself; set the path under **Other languages** in the same section if it is not on PATH |

**Auto Install** next to Python, C++, .NET and Java (or **Auto Setup All**) first looks for an existing installation, then installs through winget (Windows), Homebrew (macOS) or apt (Debian / Ubuntu).

### Install every language at once

The scripts in [`scripts/setup`](scripts/setup) install whatever is missing among Python, C, C++, C#, Java, JavaScript, Go, Rust, Ruby and PHP, then compile and run a small program in each to confirm it works. [Download the repository](https://github.com/Kevin99872/EZCS/archive/refs/heads/main.zip), extract it, then:

- **Windows:** double-click `scripts\setup\install-languages.cmd`. It uses winget, plus the same WinLibs GCC download as the app.
- **Linux (apt / dnf / pacman) and macOS (Homebrew):** run `bash scripts/setup/install-languages.sh`.

Both list what they will do and ask before installing. Restart EZCS afterwards.

| Purpose | Windows | Linux / macOS |
| --- | --- | --- |
| Check only | `-Check` | `--check` |
| Show the plan without installing | `-DryRun` | `--dry-run` |
| Selected languages only | `-Only go,rust` | `--only go,rust` |
| Skip the question | `-Yes` | `--yes` |

### (Optional) Enable the AI tutor

- **Local & free:** open the **Local AI** page — it installs and starts Ollama, searches Hugging Face for GGUF models, downloads the one you pick, and sets it as the tutor's model.
- **Cloud:** in **Settings → AI Model**, enter an API key for OpenAI / Claude, or add any OpenAI-compatible service (OpenRouter, Groq, DeepSeek, LM Studio ...) as a custom API.
- Ask questions in the chat on the results page; it knows the problem, your code, and the judge output.

---

## Build from Source

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download). Building installers also needs Python 3.

```bash
git clone https://github.com/Kevin99872/EZCS.git
cd EZCS/desktop/B3

# Run (from source, the app uses the database in desktop/B3/Data)
dotnet run

# Build installers (from the repo root; output goes to dist/<version>/, which is git-ignored)
cd ../..
python scripts/package/package.py all
```

The version number lives in one place: `<Version>` in `desktop/B3/B3.csproj`. The script builds what the current machine can: the Windows `.msi` needs Windows (WiX), the macOS `.dmg` needs macOS, and the Linux `.deb` / `.tar.gz` build anywhere.

**Releasing:** bump `<Version>`, commit, then push a tag such as `v2.1.0`. The `Release` workflow builds every installer on Windows / Linux / macOS runners and publishes them to GitHub Releases.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| UI framework | Avalonia 12.0 (Fluent theme), MVVM via CommunityToolkit.Mvvm |
| Runtime | .NET 10.0 |
| Database | SQLite via Entity Framework Core 10 |
| Spreadsheet import | NPOI |
| AI backend | Ollama / OpenAI / Claude / OpenAI-compatible APIs / local Transformers |
| Code judging | External Python / g++ / gcc / dotnet / Java / Node.js / Go / Rust / Ruby / PHP processes |

---

## Adjusting the Layout

The **Problems**, **Exam**, **Results** and **Style** pages are made of panels you can rearrange:

- **Move** — Drag a panel title to the top, bottom, left or right of another panel, or onto its title bar to stack them as tabs. A highlight shows where it will land; hold `Shift` to swap the two panels, press `Esc` to cancel.
- **Resize** — Drag the gap between panels. Double-click it to split the space evenly.
- **Collapse or close** — Use the arrow or `×` in the title bar. Reopen closed panels from **Layout** in the sidebar.
- **Sidebar** — Drag its top area to the other side of the window, or drag its edge to change the width.
- **Reset** — **Layout** can restore the current page or every page to the default.

Panel layout, sidebar, and window size and position are restored the next time you open the app. They are stored in `layout.json`, next to the settings file.

---

## Importing Question Banks

The **Import** page supports two methods:

- **Single question** — Enter the problem code, exam type, title, description, and solution code, plus one or more test/verification data rows.
- **Bulk import** — Pick several `.csv` / `.xls` / `.xlsx` files at once, drag them onto the page, or paste a URL. Each row is one test case; rows sharing the same `ProblemCode` merge into a single question (even across files). Untick **Overwrite** to skip codes that already exist; the result shows how many were added, updated or skipped. Language aliases such as `py`, `cpp`, `js` are normalised automatically.

### Column specification

Build your import sheet in this column order:

```
ProblemCode, ExamType, Title, Description, Difficulty, Status,
SolutionLanguage, SolutionCode, OrderIndex, IsExample, TestInput, ExpectedOutput
```

### Example values

| Field | Example |
| --- | --- |
| `ProblemCode` | `PYD101` |
| `ExamType` | `TQC` |
| `Difficulty` | `1 / 2 / 3` (easy / medium / hard) or `簡單 / 中等 / 困難` |
| `Status` | `Draft` or `Active` (only `Active` questions appear in exams) |
| `IsExample` | `True / False` |

> You can download a ready-made CSV template directly from the **Import** page, edit it in Excel / LibreOffice, and re-import it.

---

## Acknowledgements

- **EZTest** — English certification practice
- **TronClass** — university learning platform
- The certification-prep computer schools that inspired this project

## License

- **App, website and scripts**: [MIT](LICENSE).
- **The four EZCS Original question banks**: [MIT-NC](LICENSE-QUESTION-BANKS.md). Free to use, change and share, but not commercially.
- **Other question banks**: covered by neither licence. See the README in each folder.
- **Third-party components**: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

---

<div align="center">
<sub>Built with Avalonia · Made for learners who'd rather practice than pay.</sub>
</div>
