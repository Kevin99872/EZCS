namespace B3.Models;

/// <summary>
/// 本機設定模型
/// </summary>
public class AppSettings
{
    /// <summary>AI 服務供應商 (Ollama / OpenAI / Claude)</summary>
    public string AiProvider { get; set; } = "Ollama";

    /// <summary>Ollama 端點</summary>
    public string OllamaEndpoint { get; set; } = "http://localhost:11434";

    /// <summary>OpenAI 端點 (相容 API 亦可)</summary>
    public string OpenAiEndpoint { get; set; } = "https://api.openai.com/v1";

    /// <summary>OpenAI API Key</summary>
    public string OpenAiApiKey { get; set; } = string.Empty;

    /// <summary>OpenAI 模型名稱</summary>
    public string OpenAiModel { get; set; } = "gpt-4o-mini";

    /// <summary>Claude API Key</summary>
    public string ClaudeApiKey { get; set; } = string.Empty;

    /// <summary>Claude API 端點 (使用代理或相容服務時可修改)</summary>
    public string ClaudeEndpoint { get; set; } = "https://api.anthropic.com";

    /// <summary>自訂 AI 服務清單 (OpenAI 相容 API)；AiProvider 以 "custom:{Id}" 選用</summary>
    public System.Collections.Generic.List<CustomAiProvider> CustomAiProviders { get; set; } = new();

    /// <summary>Claude 模型名稱</summary>
    public string ClaudeModel { get; set; } = "claude-opus-4-8";

    /// <summary>Ollama 模型名稱</summary>
    public string OllamaModel { get; set; } = "llama3";

    /// <summary>是否使用本地 Transformers 模型</summary>
    public bool UseLocalTransformers { get; set; } = false;

    /// <summary>本地 Transformers 模型路徑或名稱（例如 local_model 或 huggingface repo 名稱）</summary>
    public string LocalTransformersModelPath { get; set; } = string.Empty;

    /// <summary>Python 執行路徑</summary>
    public string PythonPath { get; set; } = "python";

    /// <summary>C++ 編譯器路徑</summary>
    public string CppCompilerPath { get; set; } = "g++";

    /// <summary>DotNet 執行路徑</summary>
    public string DotNetPath { get; set; } = "dotnet";

    /// <summary>Java 執行路徑</summary>
    public string JavaPath { get; set; } = "java";

    /// <summary>C 編譯器路徑</summary>
    public string CCompilerPath { get; set; } = "gcc";

    /// <summary>Node.js (JavaScript) 執行路徑</summary>
    public string NodePath { get; set; } = "node";

    /// <summary>Go 執行路徑</summary>
    public string GoPath { get; set; } = "go";

    /// <summary>Rust 編譯器 (rustc) 路徑</summary>
    public string RustcPath { get; set; } = "rustc";

    /// <summary>Ruby 執行路徑</summary>
    public string RubyPath { get; set; } = "ruby";

    /// <summary>PHP 執行路徑</summary>
    public string PhpPath { get; set; } = "php";

    /// <summary>預設語言</summary>
    public string DefaultLanguage { get; set; } = "Python";

    /// <summary>每次練習題數</summary>
    public int QuestionsPerExam { get; set; } = 20;

    /// <summary>作答後立即顯示答案</summary>
    public bool ShowAnswerOnSubmit { get; set; } = true;

    /// <summary>倒數計時器</summary>
    public bool EnableCountdown { get; set; } = true;

    /// <summary>題目隨機排序</summary>
    public bool ShuffleQuestions { get; set; } = true;

    /// <summary>優先出現的難度 (全部 / 簡單 / 中等 / 困難)；全部表示不偏重</summary>
    public string Difficulty { get; set; } = "全部";

    /// <summary>介面主題鍵值 (dark / light / system / glass-night ...，見 ThemeService.All；舊版中文名稱會自動轉換)</summary>
    public string ThemeName { get; set; } = "dark";

    /// <summary>毛玻璃主題是否使用視窗透明效果 (關閉可節省 GPU)</summary>
    public bool EnableTransparency { get; set; } = true;

    /// <summary>減少動畫 (關閉頁面過渡、側欄動畫與卡片懸停縮放)</summary>
    public bool ReduceMotion { get; set; }

    /// <summary>介面字體</summary>
    public string FontFamily { get; set; } = "Segoe UI Variable Text, Microsoft JhengHei UI, Noto Sans TC";

    /// <summary>字體大小</summary>
    public int FontSize { get; set; } = 14;

    /// <summary>是否顯示進度條</summary>
    public bool ShowProgress { get; set; } = true;

    /// <summary>介面語言 (zh-TW / en-US)</summary>
    public string UiLanguage { get; set; } = "zh-TW";

    /// <summary>考試頁 Code Space 是否啟用語法上色</summary>
    public bool EnableSyntaxHighlighting { get; set; } = true;

    /// <summary>Code Space 語法上色配色</summary>
    public SyntaxColorSettings SyntaxColors { get; set; } = new();
}

/// <summary>
/// 自訂 AI 服務 - 任何相容 OpenAI Chat Completions 格式的服務
/// (OpenRouter、Groq、DeepSeek、Together、LM Studio、vLLM、Azure 代理 ...)
/// </summary>
public class CustomAiProvider
{
    /// <summary>唯一識別碼 (AiProvider 以 custom:{Id} 引用，改名不影響選用狀態)</summary>
    public string Id { get; set; } = System.Guid.NewGuid().ToString("N");

    /// <summary>顯示名稱</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>API 端點，例如 https://openrouter.ai/api/v1</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>API Key (本機服務如 LM Studio 可留空)</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>模型名稱</summary>
    public string Model { get; set; } = string.Empty;
}

/// <summary>
/// 程式碼語法上色配色 (十六進位色碼，例如 #569CD6)
/// </summary>
public class SyntaxColorSettings
{
    /// <summary>一般文字</summary>
    public string PlainText { get; set; } = "#D4D4D4";

    /// <summary>關鍵字 (if / for / class ...)</summary>
    public string Keyword { get; set; } = "#569CD6";

    /// <summary>型別與內建名稱 (int / string / print ...)</summary>
    public string Type { get; set; } = "#4EC9B0";

    /// <summary>函式呼叫</summary>
    public string Function { get; set; } = "#DCDCAA";

    /// <summary>字串與字元</summary>
    public string String { get; set; } = "#CE9178";

    /// <summary>數字</summary>
    public string Number { get; set; } = "#B5CEA8";

    /// <summary>註解</summary>
    public string Comment { get; set; } = "#6A9955";

    /// <summary>前置處理指令 / 裝飾器 (#include / @decorator)</summary>
    public string Preprocessor { get; set; } = "#C586C0";
}
