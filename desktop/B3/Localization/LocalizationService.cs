using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace B3.Localization;

/// <summary>
/// 介面語言服務 - 提供字串表與執行期語言切換
/// XAML 透過 {loc:Loc Key} 繫結索引子，語言切換時自動更新
/// </summary>
public class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    public const string ZhTw = "zh-TW";
    public const string EnUs = "en-US";

    private string _currentLanguage = ZhTw;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>語言切換事件 - ViewModel 需重建顯示集合時訂閱</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>目前語言代碼 (zh-TW / en-US)</summary>
    public string CurrentLanguage => _currentLanguage;

    /// <summary>依鍵值取得目前語言的字串</summary>
    public string this[string key]
    {
        get
        {
            if (Strings.TryGetValue(key, out var pair))
            {
                return _currentLanguage == EnUs ? pair.En : pair.Zh;
            }
            return key;
        }
    }

    /// <summary>切換語言並通知所有繫結更新</summary>
    public void SetLanguage(string? languageCode)
    {
        var normalized = languageCode == EnUs ? EnUs : ZhTw;
        if (_currentLanguage == normalized)
        {
            return;
        }

        _currentLanguage = normalized;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>取得字串的靜態捷徑 (供 ViewModel 使用)</summary>
    public static string T(string key) => Instance[key];

    private static readonly Dictionary<string, (string Zh, string En)> Strings = new()
    {
        // 主視窗
        ["AppTitle"] = ("EZCS 簡易 IT 程式設計考照系統", "EZCS - Easy IT Certification System"),
        ["AppName"] = ("EZCS", "EZCS"),
        ["MainMenu"] = ("主選單", "Main Menu"),
        ["Tools"] = ("工具", "Tools"),
        ["Settings"] = ("設定", "Settings"),
        ["NavHome"] = ("開始畫面", "Home"),
        ["NavQuestion"] = ("題目", "Problems"),
        ["NavBank"] = ("已載入題庫", "Loaded Banks"),
        ["NavImport"] = ("匯入", "Import"),
        ["NavStyle"] = ("樣式", "Style"),

        // 共用
        ["Home"] = ("首頁", "Home"),
        ["Edit"] = ("修改", "Edit"),
        ["Delete"] = ("刪除", "Delete"),
        ["Remove"] = ("移除", "Remove"),
        ["Cancel"] = ("取消", "Cancel"),
        ["Language"] = ("語言", "Language"),
        ["Difficulty"] = ("難度", "Difficulty"),
        ["Status"] = ("狀態", "Status"),
        ["Search"] = ("搜尋", "Search"),
        ["QuestionsFmt"] = ("{0} 題", "{0} questions"),
        ["MinutesFmt"] = ("{0} 分鐘", "{0} min"),
        ["CompletedFmt"] = ("已完成 {0}%", "{0}% completed"),
        ["DiffEasy"] = ("簡單", "Easy"),
        ["DiffMedium"] = ("中等", "Medium"),
        ["DiffHard"] = ("困難", "Hard"),
        ["DiffUnknown"] = ("未知", "Unknown"),

        // 設定頁
        ["SettingsSubtitle"] = ("系統設定", "System Settings"),
        ["RestoreDefaults"] = ("恢復預設", "Restore Defaults"),
        ["SaveChanges"] = ("儲存變更", "Save Changes"),
        ["SectionGeneral"] = ("一般", "General"),
        ["SectionExam"] = ("考試設定", "Exam Settings"),
        ["SectionKey"] = ("快捷鍵", "Shortcuts"),
        ["SectionData"] = ("資料管理", "Data Management"),
        ["SectionAi"] = ("AI 模型", "AI Model"),
        ["SectionAbout"] = ("關於", "About"),
        ["SectionEditor"] = ("程式編輯器", "Code Editor"),
        ["EditorHeader"] = ("Code Space 語法上色", "Code Space Syntax Highlighting"),
        ["SyntaxHighlightTitle"] = ("啟用語法上色", "Enable syntax highlighting"),
        ["SyntaxHighlightDesc"] = ("依據選擇的程式語言為關鍵字等元素上色", "Color keywords and other tokens based on the selected language"),
        ["SyntaxColorsTitle"] = ("配色", "Colors"),
        ["SyntaxColorsDesc"] = ("點選色塊調整各類語法元素的顏色，變更會自動儲存", "Click a swatch to adjust each token color; changes are saved automatically"),
        ["SyntaxPreview"] = ("預覽", "Preview"),
        ["SyntaxResetColors"] = ("還原預設配色", "Reset colors"),
        ["SyntaxPlainText"] = ("一般文字", "Plain text"),
        ["SyntaxKeyword"] = ("關鍵字", "Keyword"),
        ["SyntaxType"] = ("型別 / 內建名稱", "Type / built-in"),
        ["SyntaxFunction"] = ("函式呼叫", "Function call"),
        ["SyntaxString"] = ("字串 / 字元", "String / char"),
        ["SyntaxNumber"] = ("數字", "Number"),
        ["SyntaxComment"] = ("註解", "Comment"),
        ["SyntaxPreprocessor"] = ("前置指令 / 裝飾器", "Preprocessor / decorator"),
        ["GeneralHeader"] = ("一般設定", "General Settings"),
        ["UiLanguageTitle"] = ("介面語言", "Interface Language"),
        ["UiLanguageDesc"] = ("選擇應用程式的顯示語言", "Choose the display language of the app"),
        ["ExamBehavior"] = ("考試行為", "Exam Behavior"),
        ["ShowAnswerTitle"] = ("作答後立即顯示答案", "Show answer right after submitting"),
        ["ShowAnswerDesc"] = ("不勾選將在最後統一顯示", "If off, answers are shown at the end"),
        ["CountdownTitle"] = ("倒數計時器", "Countdown timer"),
        ["CountdownDesc"] = ("考試頁面顯示剩餘時間", "Show remaining time during exams"),
        ["ShuffleTitle"] = ("題目隨機排序", "Shuffle questions"),
        ["ShuffleDesc"] = ("每次練習重新洗牌題目順序", "Reshuffle question order each practice"),
        ["QuestionsPerExamTitle"] = ("每次練習題數", "Questions per practice"),
        ["QuestionsPerExamDesc"] = ("單次練習的題目數量", "Number of questions per session"),
        ["DifficultyFilterTitle"] = ("難度篩選", "Difficulty filter"),
        ["DifficultyFilterDesc"] = ("優先出現的題目難易度", "Preferred question difficulty"),
        ["KeyboardShortcuts"] = ("鍵盤快捷鍵", "Keyboard Shortcuts"),
        ["DataManagement"] = ("資料管理", "Data Management"),
        ["RuntimeEnvironment"] = ("執行環境", "Runtime Environment"),
        ["PythonPath"] = ("Python 路徑", "Python Path"),
        ["CppCompiler"] = ("C++ 編譯器", "C++ Compiler"),
        ["DotNetPath"] = ("DotNet 路徑", "DotNet Path"),
        ["JavaPath"] = ("Java 路徑", "Java Path"),
        ["CCompilerPath"] = ("C 編譯器路徑", "C Compiler Path"),
        ["NodePath"] = ("Node.js 路徑", "Node.js Path"),
        ["GoPath"] = ("Go 路徑", "Go Path"),
        ["RustcPath"] = ("Rust (rustc) 路徑", "Rust (rustc) Path"),
        ["RubyPath"] = ("Ruby 路徑", "Ruby Path"),
        ["PhpPath"] = ("PHP 路徑", "PHP Path"),
        ["ImportDropHint"] = ("可一次選取多個檔案，或直接把 CSV / XLSX 拖曳到此頁面；相同題目代碼會合併成同一題。", "Select several files at once, or drag CSV / XLSX files onto this page; rows with the same problem code are merged."),
        ["ImportUrlHint"] = ("或貼上題庫網址 (支援 GitHub 檔案連結，例如 .../blob/main/xxx.csv)", "Or paste a question-bank URL (GitHub file links such as .../blob/main/xxx.csv work)"),
        ["ImportFromUrl"] = ("從網址載入", "Load from URL"),
        ["OverwriteExisting"] = ("題目代碼已存在時覆蓋 (取消勾選則略過已存在的題目)", "Overwrite problems whose code already exists (untick to skip them)"),
        ["OtherLanguages"] = ("其他語言 (C / JavaScript / Go / Rust / Ruby / PHP)", "Other languages (C / JavaScript / Go / Rust / Ruby / PHP)"),
        ["OtherLanguagesDesc"] = ("需自行安裝對應的編譯器或直譯器；已加入系統 PATH 時保留預設值即可", "Install the compiler or interpreter yourself; keep the default if it is already on PATH"),
        ["RuntimeEnvironmentDesc"] = ("自動配置會先偵測已安裝的環境，找不到時透過套件管理員 (Windows: winget) 安裝並填入路徑", "Auto setup detects installed runtimes first, then installs via the package manager (Windows: winget) and fills in the path"),
        ["AutoInstall"] = ("自動安裝", "Auto Install"),
        ["AutoConfigureAll"] = ("全部自動配置", "Auto Setup All"),
        ["RtDetecting"] = ("正在偵測已安裝的環境...", "Detecting installed runtime..."),
        ["RtFoundFmt"] = ("✔ 已找到：{0}", "✔ Found: {0}"),
        ["RtInstalledFmt"] = ("✔ 安裝完成：{0}", "✔ Installed: {0}"),
        ["RtInstallingFmt"] = ("正在安裝 (可能需要數分鐘，請留意系統權限提示)：{0} {1}", "Installing (may take a few minutes, watch for permission prompts): {0} {1}"),
        ["RtVerifying"] = ("安裝程序結束，正在確認...", "Installer finished, verifying..."),
        ["RtInstallFailedFmt"] = ("✘ 安裝失敗 (代碼 {0})：{1}", "✘ Install failed (code {0}): {1}"),
        ["RtUnsupportedFmt"] = ("✘ 此系統無法自動安裝，請手動下載：{0}", "✘ Auto install is not supported on this system. Download manually: {0}"),
        ["RtNoPackageManagerFmt"] = ("✘ 找不到套件管理員 {0}，請手動下載：{1}", "✘ Package manager {0} not found. Download manually: {1}"),
        ["RtErrorFmt"] = ("✘ 發生錯誤：{0}", "✘ Error: {0}"),
        ["DefaultLanguage"] = ("預設語言", "Default Language"),
        ["AiModel"] = ("AI 模型", "AI Model"),
        ["AiProviderTitle"] = ("AI 服務供應商", "AI Provider"),
        ["AiProviderDesc"] = ("選擇要串接的 AI API 服務", "Choose which AI API to connect"),
        ["ApiKeyLabel"] = ("API Key", "API Key"),
        ["OpenAiEndpoint"] = ("OpenAI 端點", "OpenAI Endpoint"),
        ["OllamaEndpoint"] = ("Ollama 端點", "Ollama Endpoint"),
        ["ModelName"] = ("模型名稱", "Model Name"),
        ["UseLocalTransformers"] = ("使用本地 Transformers 模型", "Use local Transformers model"),
        ["LocalModelPath"] = ("本地模型路徑/名稱", "Local model path / name"),
        ["AiApplyNote"] = ("儲存後會套用至 AI 問答與程式分析", "Applied to AI Q&A and code analysis after saving"),
        ["AboutTitle"] = ("關於 EZCS", "About EZCS"),
        ["Version"] = ("版本", "Version"),
        ["BankLastUpdated"] = ("題庫最後更新", "Bank last updated"),
        ["CheckUpdates"] = ("檢查更新", "Check for updates"),
        ["Check"] = ("檢查", "Check"),
        ["Feedback"] = ("意見回饋", "Feedback"),
        ["FeedbackAction"] = ("回饋", "Send"),

        // 快捷鍵清單
        ["KbRunCode"] = ("執行程式碼", "Run code"),
        ["KbNext"] = ("下一題", "Next question"),
        ["KbPrev"] = ("上一題", "Previous question"),
        ["KbMark"] = ("標記題目", "Mark question"),
        ["KbToggleAnswer"] = ("顯示/隱藏答案", "Show / hide answer"),
        ["KbHome"] = ("回到首頁", "Back to home"),
        ["KbOpenSettings"] = ("開啟設定", "Open settings"),

        // 資料管理操作
        ["DaExportTitle"] = ("匯出練習紀錄", "Export practice records"),
        ["DaExportDesc"] = ("將歷史答題資料匯出為 CSV", "Export answer history as CSV"),
        ["DaExport"] = ("匯出", "Export"),
        ["DaBackupTitle"] = ("備份題庫設定", "Back up bank settings"),
        ["DaBackupDesc"] = ("備存目前所有題庫設定", "Back up all current bank settings"),
        ["DaBackup"] = ("備份", "Back up"),
        ["DaClearTitle"] = ("清除快取", "Clear cache"),
        ["DaClearDesc"] = ("清除暫存資料 (不影響題庫)", "Clear temporary data (banks unaffected)"),
        ["DaClear"] = ("清除", "Clear"),
        ["DaResetTitle"] = ("重置所有練習進度", "Reset all practice progress"),
        ["DaResetDesc"] = ("此操作無法復原，請謹慎使用", "This cannot be undone; use with caution"),
        ["DaReset"] = ("重置", "Reset"),

        // 首頁
        ["QuickSim"] = ("快速模擬", "Quick Practice"),
        ["QuickSimDesc"] = ("選擇您需要的考照類型，直接開始練習。", "Pick the certification you need and start practicing right away."),
        ["ImportBank"] = ("匯入題庫", "Import Bank"),
        ["StartPractice"] = ("開始練習", "Start Practice"),
        ["HotBanks"] = ("考照題庫", "Exam Banks"),
        ["HotBanksDesc"] = ("點選題庫卡片查看詳情，或於上方直接選擇並開始練習", "Click a bank card for details, or pick one above and start practicing directly"),
        ["NoBanksTitle"] = ("尚無題庫", "No banks yet"),
        ["NoBanksDesc"] = ("匯入第一份題庫 CSV / XLS / XLSX，即可在這裡看到練習卡片。", "Import your first CSV / XLS / XLSX bank to see practice cards here."),

        // 題庫頁
        ["SearchBankName"] = ("搜尋題庫名稱...", "Search bank name..."),
        ["SyncUpdate"] = ("同步更新", "Sync"),
        ["AddBank"] = ("新增題庫", "Add Bank"),
        ["LoadedBanks"] = ("已載入題庫", "Loaded Banks"),
        ["TotalQuestions"] = ("題目總數", "Total Questions"),
        ["AnsweredQuestions"] = ("已作答題數", "Answered"),
        ["OverallAccuracy"] = ("整體正確率", "Overall Accuracy"),
        ["OfficialBanks"] = ("官方題庫", "Official Banks"),
        ["OfficialBanksDesc"] = ("點選題庫卡片可展開內部題目列表。", "Click a bank card to expand its problem list."),
        ["InnerProblemList"] = ("內部題目列表", "Problems in Bank"),
        ["CustomBanks"] = ("自訂題庫", "Custom Banks"),
        ["CustomBanksEmpty"] = ("目前尚未綁定自訂題庫資料。", "No custom bank data bound yet."),
        ["UpdatedFmt"] = ("更新於 {0}", "Updated {0}"),
        ["PercentDoneFmt"] = ("{0}% 完成", "{0}% done"),
        ["CreatedAtFmt"] = ("新增日期：{0:yyyy-MM-dd HH:mm}", "Added: {0:yyyy-MM-dd HH:mm}"),

        // 題目列表頁
        ["Filter"] = ("篩選", "Filters"),
        ["ExamType"] = ("考照類型", "Exam Type"),
        ["TestCases"] = ("測試案例", "Test Cases"),
        ["FileMenu"] = ("檔案選單", "Files"),
        ["EditorHints"] = ("編輯器提示", "Editor Hints"),
        ["Compile"] = ("編譯", "Compile"),
        ["CompileOptions"] = ("編譯選項", "Compile Options"),
        ["CompileNote"] = ("目前為模擬編譯；之後可接上實際編譯服務。", "Compilation is simulated for now; a real compile service can be attached later."),
        ["TypeFmt"] = ("類型：{0}", "Type: {0}"),
        ["DifficultyFmt"] = ("難度：{0}", "Difficulty: {0}"),
        ["CodeFmt"] = ("代碼：{0}", "Code: {0}"),
        ["ExamKindFmt"] = ("考照種類：{0}", "Exam type: {0}"),

        // 考試頁
        ["ExamSetupTitle"] = ("模擬考試設定", "Mock Exam Setup"),
        ["ExamSetupDesc"] = ("確認題庫、題數與考試時間後再開始。", "Confirm the bank, question count and duration before starting."),
        ["ExamInfo"] = ("考試資訊", "Exam Info"),
        ["SettingItems"] = ("設定項目", "Settings"),
        ["ExamKind"] = ("考試種類", "Exam Type"),
        ["QuestionCount"] = ("考題數量", "Question Count"),
        ["ExamTime"] = ("考試時間", "Duration"),
        ["BankStatus"] = ("題庫狀態", "Bank Status"),
        ["AvailableFmt"] = ("可用題庫：{0} 題", "Available: {0} questions"),
        ["ThisCountFmt"] = ("本次題數：{0} 題", "This session: {0} questions"),
        ["TimePreviewFmt"] = ("時間預覽：{0}", "Time preview: {0}"),
        ["Actions"] = ("操作", "Actions"),
        ["ConfirmStart"] = ("確認開始", "Start"),
        ["RemainingFmt"] = ("剩餘時間：{0}", "Time left: {0}"),
        ["ProblemNoFmt"] = ("題號：{0}", "Question: {0}"),
        ["TotalFmt"] = ("總題數：{0}", "Total: {0}"),
        ["SampleTestCases"] = ("示例測試案例", "Sample Test Cases"),
        ["RunCode"] = ("試跑程式", "Run Code"),
        ["ExecResult"] = ("執行結果", "Output"),
        ["JudgeStatus"] = ("判題狀態", "Judge Status"),
        ["SubmitAnswer"] = ("提交答案", "Submit"),
        ["Skip"] = ("跳過", "Skip"),
        ["EndExam"] = ("結束考試", "End Exam"),
        ["AddFile"] = ("新增檔案", "Add File"),
        ["RenameFile"] = ("重新命名", "Rename"),
        ["DeleteFile"] = ("刪除檔案", "Delete File"),
        ["TimeLeft"] = ("剩餘時間", "Time left"),
        ["GetReady"] = ("準備開始", "Get ready"),

        // Code Space 檔案管理 (考試頁 / 練習頁共用)
        ["Confirm"] = ("確定", "OK"),
        ["MainSourceFile"] = ("主要程式檔", "Main source"),
        ["InputFileDesc"] = ("試跑輸入資料", "Run input (stdin)"),
        ["UserFileDesc"] = ("自訂檔案", "Custom file"),
        ["FileName"] = ("檔案名稱", "File name"),
        ["FileNamePlaceholder"] = ("例如：utils.py", "e.g. utils.py"),
        ["DeleteFileConfirmFmt"] = ("確定要刪除「{0}」嗎？此動作無法復原。", "Delete \"{0}\"? This cannot be undone."),
        ["FileNameEmpty"] = ("請輸入檔案名稱。", "Please enter a file name."),
        ["FileNameTooLong"] = ("檔案名稱過長 (上限 64 字元)。", "File name is too long (max 64 characters)."),
        ["FileNameInvalid"] = ("檔案名稱含有不允許的字元。", "File name contains invalid characters."),
        ["FileNameExists"] = ("已有相同名稱的檔案。", "A file with this name already exists."),
        ["LinesFmt"] = ("{0} 行", "{0} lines"),
        ["PlainTextLabel"] = ("純文字", "Plain text"),

        // AI 服務 (連線、錯誤訊息)
        ["AiCustomDefaultName"] = ("自訂 API", "Custom API"),
        ["AiEmptyMessage"] = ("沒有可送出的訊息。", "Nothing to send."),
        ["AiNoEndpointFmt"] = ("{0} 尚未設定端點，請至「設定 > AI 模型」填入。", "{0} has no endpoint. Set it in Settings > AI Model."),
        ["AiNoKeyFmt"] = ("{0} 尚未設定 API Key，請至「設定 > AI 模型」填入。", "{0} has no API key. Set it in Settings > AI Model."),
        ["AiNoModelFmt"] = ("{0} 尚未設定模型。Ollama 請到「本機 AI」頁面安裝並選用模型，其他服務請至「設定 > AI 模型」填入模型名稱。", "{0} has no model. For Ollama, install and select one on the Local AI page; otherwise enter a model name in Settings > AI Model."),
        ["AiTimeout"] = ("等待 AI 回應逾時。", "Timed out waiting for the AI."),
        ["AiEmptyReply"] = ("模型沒有回傳任何內容，請重試或換一個模型。", "The model returned nothing. Retry or pick another model."),
        ["AiConnectFailedFmt"] = ("無法連線到 {0} ({1})：{2}", "Cannot reach {0} ({1}): {2}"),
        ["AiAuthFailedFmt"] = ("{0} 認證失敗 (HTTP {1})：{2}\n請檢查 API Key 是否正確。", "{0} rejected the credentials (HTTP {1}): {2}\nCheck your API key."),
        ["AiModelNotInstalledFmt"] = ("找不到模型 {0}，請先到「本機 AI」頁面安裝。", "Model {0} was not found. Install it on the Local AI page first."),
        ["AiRateLimitFmt"] = ("{0} 請求過於頻繁或額度不足：{1}", "{0} rate limit or quota exceeded: {1}"),
        ["AiHttpErrorFmt"] = ("{0} 回傳錯誤 (HTTP {1})：{2}", "{0} returned an error (HTTP {1}): {2}"),
        ["AiTestOllamaOkFmt"] = ("✔ 已連線，模型 {0} 已安裝 (本機共 {1} 個模型)", "✔ Connected. Model {0} is installed ({1} models locally)"),
        ["AiTestOllamaNoModelFmt"] = ("✘ 已連線，但尚未安裝模型 {0}。已安裝：{1}", "✘ Connected, but model {0} is not installed. Installed: {1}"),
        ["AiTestOkFmt"] = ("✔ 連線成功：{0} 回覆「{1}」", "✔ Connected: {0} replied \"{1}\""),
        ["AiTransformersStartFailed"] = ("無法啟動本地 Python 進程。", "Could not start the local Python process."),
        ["AiTransformersStartFailedFmt"] = ("無法啟動 Python：{0}。請確認「設定 > 執行環境」的路徑。", "Could not start Python: {0}. Check the path in Settings > Runtime."),
        ["AiTransformersErrorFmt"] = ("本地模型執行錯誤：\n{0}", "Local model error:\n{0}"),

        // 設定頁：自訂 API
        ["AiAddCustom"] = ("＋ 自訂 API", "+ Custom API"),
        ["AiCustomHint"] = ("支援所有相容 OpenAI Chat Completions 格式的服務，例如 OpenRouter、Groq、DeepSeek、Together，以及本機的 LM Studio、vLLM。", "Works with any OpenAI Chat Completions compatible service, such as OpenRouter, Groq, DeepSeek, Together, or local LM Studio / vLLM."),
        ["AiCustomName"] = ("顯示名稱", "Display name"),
        ["AiCustomEndpoint"] = ("API 端點 (到 /v1 為止)", "API endpoint (up to /v1)"),
        ["AiCustomKey"] = ("API Key (本機服務可留空)", "API key (optional for local servers)"),
        ["AiRemoveCustom"] = ("刪除此自訂 API", "Delete this custom API"),
        ["AiTestConnection"] = ("測試連線", "Test connection"),
        ["AiTesting"] = ("測試中…", "Testing…"),
        ["AiManageLocal"] = ("管理本機模型 →", "Manage local models →"),
        ["ClaudeEndpointLabel"] = ("Claude 端點", "Claude endpoint"),

        // C++ 編譯器 (WinLibs) 自動安裝
        ["GccConnecting"] = ("正在連線到下載伺服器…", "Connecting to the download server…"),
        ["GccDownloadingFmt"] = ("下載 C++ 編譯器 {0}% ({1} / {2}) · {3}/s", "Downloading C++ compiler {0}% ({1} / {2}) · {3}/s"),
        ["GccVerifyingHash"] = ("驗證下載檔案 (SHA-256)…", "Verifying download (SHA-256)…"),
        ["GccExtractingFmt"] = ("解壓縮編譯器 {0}%…", "Extracting compiler {0}%…"),
        ["GccHashMismatch"] = ("下載的檔案驗證失敗 (SHA-256 不符)，已捨棄。請檢查網路後重試。", "The downloaded file failed verification (SHA-256 mismatch) and was discarded. Check your network and retry."),
        ["GccBadArchive"] = ("壓縮檔內容不安全，已中止。", "The archive contains unsafe paths. Aborted."),
        ["GccDownloadFailedFmt"] = ("下載失敗：{0}", "Download failed: {0}"),
        ["GccNoSpaceFmt"] = ("磁碟空間不足：安裝需要約 {0} GB，目前可用 {1} GB。", "Not enough disk space: about {0} GB needed, {1} GB available."),
        ["GccVerifyFailed"] = ("已解壓縮但無法執行 g++，請重試或手動安裝。", "Extracted but g++ does not run. Retry or install manually."),

        // 本機 AI 頁面
        ["NavLocalAi"] = ("本機 AI", "Local AI"),
        ["LocalAiTitle"] = ("本機 AI", "Local AI"),
        ["LocalAiSubtitle"] = ("在自己的電腦上執行 AI 助教：免費、離線可用、題目與程式碼不會離開電腦。使用 Ollama 執行模型。", "Run the AI tutor on your own computer: free, works offline, and your code never leaves the machine. Models run on Ollama."),
        ["OllamaInstall"] = ("安裝 Ollama", "Install Ollama"),
        ["OllamaStart"] = ("啟動服務", "Start service"),
        ["OllamaRecheck"] = ("重新偵測", "Re-check"),
        ["OllamaStarting"] = ("正在啟動 Ollama 服務…", "Starting the Ollama service…"),
        ["OllamaMissingText"] = ("尚未安裝 Ollama。按「安裝 Ollama」會透過系統套件管理員自動安裝。", "Ollama is not installed. Click Install to set it up through your package manager."),
        ["OllamaStoppedText"] = ("已安裝 Ollama，但服務沒有執行。", "Ollama is installed but the service is not running."),
        ["PullInstalling"] = ("正在安裝模型", "Installing model"),
        ["PullStarting"] = ("準備下載…", "Preparing…"),
        ["PullDownloading"] = ("下載中", "Downloading"),
        ["PullManifest"] = ("取得模型清單…", "Fetching model manifest…"),
        ["PullVerifying"] = ("驗證檔案完整性…", "Verifying files…"),
        ["PullWriting"] = ("寫入模型…", "Writing model…"),
        ["PullFinished"] = ("完成", "Done"),
        ["PullDoneFmt"] = ("✔ 已安裝 {0}，可在「已安裝的模型」按「使用」。", "✔ Installed {0}. Click Use under Installed models."),
        ["PullCancelled"] = ("已取消。再次安裝同一個模型會從已下載的部分續傳。", "Cancelled. Installing the same model again resumes from what was downloaded."),
        ["LocalInstalled"] = ("已安裝的模型", "Installed models"),
        ["LocalActiveNote"] = ("「使用中」的模型會用於 AI 助教", "The model in use powers the AI tutor"),
        ["LocalNoModels"] = ("目前沒有已安裝的模型。從下方挑一個開始。", "No models installed yet. Pick one below."),
        ["LocalActive"] = ("使用中", "In use"),
        ["LocalUse"] = ("使用", "Use"),
        ["LocalUseOkFmt"] = ("✔ AI 助教將使用 {0}。", "✔ The AI tutor will use {0}."),
        ["LocalDeletedFmt"] = ("已刪除 {0}。", "Deleted {0}."),
        ["LocalDeleteTitle"] = ("刪除模型", "Delete model"),
        ["LocalDeleteConfirmFmt"] = ("確定要刪除模型「{0}」嗎？之後可以重新下載。", "Delete model \"{0}\"? You can download it again later."),
        ["LocalRecommended"] = ("推薦模型", "Recommended models"),
        ["LocalRecommendedDesc"] = ("適合程式題解析的小型模型。沒有獨立顯卡的電腦建議從 1.5B～3B 開始。", "Compact models suited to coding help. Without a dedicated GPU, start with 1.5B–3B."),
        ["LocalInstallModel"] = ("安裝", "Install"),
        ["LocalInstalledTag"] = ("已安裝", "Installed"),
        ["CatQwenSmall"] = ("最小最快，適合一般筆電的程式碼問答。", "Smallest and fastest. Good for code Q&A on a laptop."),
        ["CatQwenMid"] = ("速度與品質平衡，建議的起點。", "Balanced speed and quality. A good starting point."),
        ["CatQwenLarge"] = ("品質最好，需要約 8 GB 以上記憶體。", "Best quality. Needs about 8 GB of RAM or more."),
        ["CatLlama3"] = ("Meta 的通用小模型，對話自然。", "Meta's general-purpose small model with natural chat."),
        ["CatGemma"] = ("Google 的輕量模型，很省資源。", "Google's lightweight model, very resource friendly."),
        ["CatPhi"] = ("Microsoft 的精簡模型，推理能力不錯。", "Microsoft's compact model with solid reasoning."),
        ["HfTitle"] = ("從 Hugging Face 找模型", "Find models on Hugging Face"),
        ["HfDesc"] = ("搜尋公開的 GGUF 模型 (依下載數排序)，選擇量化版本後由 Ollama 直接下載。數字越小檔案越小、品質略低。", "Search public GGUF models (sorted by downloads), pick a quantization and Ollama downloads it directly. Lower numbers mean smaller files and slightly lower quality."),
        ["HfSearchPlaceholder"] = ("輸入模型名稱，例如 qwen coder、llama、gemma", "Model name, e.g. qwen coder, llama, gemma"),
        ["HfSearch"] = ("搜尋", "Search"),
        ["HfNoResults"] = ("找不到符合的 GGUF 模型，換個關鍵字試試。", "No GGUF models found. Try another keyword."),
        ["HfNoQuants"] = ("此模型沒有可直接下載的 GGUF 檔案，或需要登入授權。", "This model has no directly downloadable GGUF files, or requires gated access."),
        ["HfQuantHint"] = ("選擇量化版本 (一般建議 Q4_K_M)", "Pick a quantization (Q4_K_M is the usual choice)"),
        ["HfPickModel"] = ("從左側選一個模型", "Pick a model on the left"),
        ["HfRecommended"] = ("推薦", "Recommended"),

        // AI 聊天室
        ["AiAssistant"] = ("AI 助教", "AI Tutor"),
        ["ChatModelHint"] = ("目前使用的模型，可於「設定 > AI 模型」或「本機 AI」更改", "Current model. Change it in Settings > AI Model or on the Local AI page"),
        ["ChatClear"] = ("清除對話", "Clear chat"),
        ["ChatCopy"] = ("複製", "Copy"),
        ["ChatRetry"] = ("重試", "Retry"),
        ["ChatThinking"] = ("思考中…", "Thinking…"),
        ["ChatEmptyTitle"] = ("有問題就問我", "Ask me anything"),
        ["ChatEmptyDesc"] = ("在左側選一筆提交，我可以分析你的程式碼、給解題提示，或說明標準解法。", "Pick a submission on the left. I can review your code, give hints, or explain the standard solution."),
        ["ChatPlaceholder"] = ("輸入想詢問的問題…", "Type your question…"),
        ["ChatSend"] = ("送出", "Send"),
        ["ChatStop"] = ("停止", "Stop"),
        ["ChatKeyHint"] = ("Enter 送出 · Shift+Enter 換行", "Enter to send · Shift+Enter for a new line"),
        ["ChatQuick1"] = ("分析我的程式碼", "Review my code"),
        ["ChatQuick2"] = ("給我解題提示", "Give me a hint"),
        ["ChatQuick3"] = ("說明標準解法", "Explain the standard solution"),
        ["ChatQuick4"] = ("為什麼沒通過測試？", "Why did it fail?"),

        // Ollama / Hugging Face
        ["OllamaPullIncomplete"] = ("下載未完成，請重試 (已下載的部分會續傳)。", "Download incomplete. Retry to resume."),
        ["OllamaManualInstall"] = ("此系統請依官網說明安裝 Ollama：https://ollama.com/download", "Please install Ollama manually: https://ollama.com/download"),
        ["OllamaRunningFmt"] = ("✔ Ollama 服務運作中 (v{0})", "✔ Ollama is running (v{0})"),
        ["OllamaNotInstalledHint"] = ("尚未安裝 Ollama，請先按「安裝 Ollama」。", "Ollama is not installed. Click Install Ollama first."),
        ["OllamaStartFailedFmt"] = ("無法啟動 Ollama 服務：{0}", "Could not start the Ollama service: {0}"),
        ["HfHttpErrorFmt"] = ("Hugging Face 回應錯誤 (HTTP {0})，請稍後再試。", "Hugging Face returned an error (HTTP {0}). Try again later."),
        ["HfConnectFailedFmt"] = ("無法連線到 Hugging Face：{0}", "Cannot reach Hugging Face: {0}"),

        // 考試結算頁 (摘要 / 提交明細)
        ["StatCorrect"] = ("答對", "Correct"),
        ["StatAnswered"] = ("作答", "Answered"),
        ["StatTotal"] = ("總題數", "Total"),
        ["StatTime"] = ("花費時間", "Time spent"),
        ["ResultCorrect"] = ("正確", "Correct"),
        ["ResultWrong"] = ("錯誤", "Wrong"),
        ["YourCode"] = ("你的程式碼", "Your Code"),
        ["JudgeOutput"] = ("判題輸出", "Judge Output"),
        ["NoSubmission"] = ("本次考試沒有提交記錄。", "No submissions in this exam."),

        // 主題 / 樣式頁
        ["ThemeGalleryDesc"] = ("點選縮圖立即套用，毛玻璃主題會透出桌面背景", "Click a preview to apply. Frosted themes let your desktop show through"),
        ["ThemeTagAuto"] = ("自動", "Auto"),
        ["ThemeTagGlass"] = ("毛玻璃", "Glass"),
        ["ThemeTagDark"] = ("深色", "Dark"),
        ["ThemeTagLight"] = ("淺色", "Light"),
        ["EffectsTitle"] = ("視覺效果與效能", "Effects & Performance"),
        ["TransparencyTitle"] = ("毛玻璃透明效果", "Frosted transparency"),
        ["TransparencyDesc"] = ("毛玻璃主題使用 Windows 系統模糊；關閉後改為不透明底色，可節省 GPU", "Frosted themes use Windows system blur; turn off for an opaque background and lower GPU use"),
        ["ReduceMotionTitle"] = ("減少動畫", "Reduce motion"),
        ["ReduceMotionDesc"] = ("關閉頁面過渡、側欄展開與卡片縮放動畫", "Turns off page transitions, sidebar and card hover animations"),
        ["ShowProgressDesc"] = ("在題庫卡片、考試與結算頁顯示完成度進度條", "Shows completion bars on bank cards, exams and results"),

        // 首頁
        ["GreetingMorning"] = ("早安，準備好開始練習了嗎？", "Good morning! Ready to practice?"),
        ["GreetingAfternoon"] = ("午安，來一場模擬考吧", "Good afternoon! Time for a mock exam"),
        ["GreetingEvening"] = ("晚安，今天也辛苦了", "Good evening! Keep up the good work"),
        ["GreetingNight"] = ("夜深了，練習完記得休息", "It's late. Remember to rest after practicing"),
        ["BankCountFmt"] = ("{0} 個題庫", "{0} banks"),
        ["QuestionTotalFmt"] = ("共 {0} 題", "{0} questions"),

        // 題庫頁刪除確認
        ["DeleteProblemTitle"] = ("刪除題目", "Delete Problem"),
        ["DeleteProblemConfirmFmt"] = ("確定要刪除題目「{0}」嗎？測試資料與作答紀錄會一併刪除，無法復原。", "Delete problem \"{0}\"? Its test cases and submissions will also be removed. This cannot be undone."),

        // 練習頁
        ["ProblemCountFmt"] = ("共 {0} 題", "{0} problems"),
        ["SelectProblemHint"] = ("從左側選擇題目開始練習", "Pick a problem on the left to start practicing"),
        ["SearchPlaceholder"] = ("搜尋題號或標題", "Search code or title"),

        // 考試結算頁
        ["ExamResult"] = ("考試結算", "Exam Results"),
        ["GradeFmt"] = ("等級：{0}", "Grade: {0}"),
        ["CorrectFmt"] = ("答對：{0} 題", "Correct: {0}"),
        ["AnsweredFmt"] = ("作答：{0} 題", "Answered: {0}"),
        ["TotalBankFmt"] = ("題庫總題數：{0} 題", "Total in bank: {0}"),
        ["ElapsedFmt"] = ("花費時間：{0}", "Time spent: {0}"),
        ["AccuracyFmt"] = ("答對率 {0}%", "Accuracy {0}%"),
        ["ReturnHome"] = ("返回首頁", "Back to Home"),
        ["ThisExamProblems"] = ("本次考題", "Exam Problems"),
        ["SubmissionLog"] = ("提交記錄", "Submissions"),
        ["ProblemFmt"] = ("題目：{0}", "Problem: {0}"),
        ["IsCorrectFmt"] = ("是否正確：{0}", "Correct: {0}"),
        ["AiQa"] = ("AI 問答", "AI Q&A"),
        ["AiQuestionPlaceholder"] = ("輸入想詢問的題目或程式碼觀念", "Ask about a problem or coding concept"),
        ["SendQuestion"] = ("送出問題", "Send"),
        ["AnalyzeCode"] = ("分析程式", "Analyze Code"),
        ["AiAnswer"] = ("AI 回答", "AI answer"),
        ["AiAnalysis"] = ("AI 程式分析", "AI code analysis"),

        // 匯入頁
        ["ImportBankTitle"] = ("匯入題庫", "Import Question Bank"),
        ["ImportDesc"] = ("支援單題手動新增，以及 CSV / XLS / XLSX 表單匯入。", "Supports manual single-problem entry and CSV / XLS / XLSX imports."),
        ["SupportedFmt"] = ("支援格式：{0}", "Supported formats: {0}"),
        ["TabSingle"] = ("單題新增", "Single Problem"),
        ["TabSheet"] = ("表單匯入", "Spreadsheet Import"),
        ["BasicInfo"] = ("題目基本資料", "Problem Basics"),
        ["ProblemCode"] = ("題目代碼", "Problem Code"),
        ["ProblemCodePlaceholder"] = ("例如：PYD101", "e.g. PYD101"),
        ["TitleLabel"] = ("題目標題", "Title"),
        ["SolutionLanguage"] = ("解法語言", "Solution Language"),
        ["Description"] = ("題目敘述", "Description"),
        ["DescriptionPlaceholder"] = ("請輸入題目敘述", "Enter the problem description"),
        ["SolutionContent"] = ("解法內容", "Solution"),
        ["SolutionPlaceholder"] = ("貼上解法程式碼", "Paste solution code"),
        ["TestAndValidation"] = ("測試資料與驗證資料", "Test & Validation Data"),
        ["TotalRowsFmt"] = ("共 {0} 筆", "{0} total"),
        ["Add"] = ("新增", "Add"),
        ["AddTestCase"] = ("新增測試資料", "Add Test Case"),
        ["ResetForm"] = ("重設", "Reset"),
        ["ImportUpdate"] = ("匯入 / 更新", "Import / Update"),
        ["Order"] = ("順序", "Order"),
        ["TestData"] = ("測試資料", "Test Input"),
        ["TestDataPlaceholder"] = ("輸入資料", "Input data"),
        ["ValidationData"] = ("驗證資料", "Expected Output"),
        ["ValidationDataPlaceholder"] = ("期望輸出", "Expected output"),
        ["Example"] = ("範例", "Example"),
        ["Show"] = ("顯示", "Show"),
        ["FileImportTemplate"] = ("檔案匯入與模板", "File Import & Template"),
        ["SheetRowDesc"] = ("每一列代表一筆測試資料，相同 ProblemCode 的列會合併成同一題。", "Each row is one test case; rows with the same ProblemCode merge into one problem."),
        ["AddRow"] = ("新增一列", "Add Row"),
        ["PickFile"] = ("選擇 CSV / XLS / XLSX", "Choose CSV / XLS / XLSX"),
        ["ValidateRows"] = ("驗證目前列", "Validate Rows"),
        ["PreviewValidate"] = ("預覽 / 驗證", "Preview / Validate"),
        ["DownloadTemplate"] = ("下載模板", "Download Template"),
        ["NoFileSelected"] = ("尚未選擇檔案", "No file selected"),
        ["TemplateSpec"] = ("模板規格", "Template Spec"),
        ["PreviewResult"] = ("預覽結果", "Preview"),
        ["RowFmt"] = ("第 {0} 列", "Row {0}"),
        ["FieldFmt"] = ("欄位：{0}", "Field: {0}"),
        ["ValidationMessages"] = ("驗證訊息", "Validation Messages"),
        ["ShowInvalidRowsOnly"] = ("只顯示錯誤列", "Show invalid rows only"),

        // 審核頁
        ["PendingProblems"] = ("待審核題目", "Pending Review"),
        ["Reviewer"] = ("審核者:", "Reviewer:"),
        ["ReviewerPlaceholder"] = ("輸入審核者名稱", "Enter reviewer name"),
        ["ReviewComments"] = ("審核意見:", "Review comments:"),
        ["ReviewCommentsPlaceholder"] = ("輸入審核意見...", "Enter review comments..."),
        ["ApproveReview"] = ("通過審核", "Approve"),
        ["RejectReview"] = ("拒絕審核", "Reject"),
        ["UpdateComments"] = ("更新意見", "Update Comments"),

        // 題目頁 (預留)
        ["QuestionHubTitle"] = ("題目", "Problems"),
        ["QuestionHubDesc"] = ("題目瀏覽與練習入口預留", "Placeholder for problem browsing and practice entry"),

        // 樣式頁
        ["StyleSubtitle"] = ("主題、字體與視覺效果", "Themes, fonts and visual effects"),
        ["UiTheme"] = ("介面主題", "UI Theme"),
        ["FontAndSize"] = ("字體與大小", "Font & Size"),
        ["UiFont"] = ("介面字體", "UI Font"),
        ["FontSize"] = ("字體大小", "Font Size"),
        ["OtherOptions"] = ("其他選項", "Other Options"),
        ["ShowProgressBar"] = ("顯示進度條", "Show progress bar"),
        ["LivePreview"] = ("即時預覽", "Live Preview"),
        ["CurrentSummary"] = ("目前設定摘要", "Current Settings Summary"),
        ["ThemeFmt"] = ("主題：{0}", "Theme: {0}"),
        ["FontFmt"] = ("字體：{0}", "Font: {0}"),
        ["FontSizeFmt"] = ("字級：{0}", "Font size: {0}"),
        ["ShowProgressFmt"] = ("顯示進度條：{0}", "Show progress bar: {0}"),
        ["TagRecommended"] = ("推薦", "Featured"),
        ["TagHot"] = ("熱門", "Hot"),
        ["TagNew"] = ("新增", "New"),
        ["PreviewSampleDesc"] = ("TQC+ 程式語言 Python 模擬練習，涵蓋基本語法與流程控制。", "TQC+ Python mock practice covering basic syntax and control flow."),
    };
}
