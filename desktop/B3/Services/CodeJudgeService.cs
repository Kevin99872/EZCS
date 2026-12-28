using B3.Localization;
using B3.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace B3.Services;

/// <summary>
/// 程式碼判題Service - 執行用戶程式碼並與預期輸出比對
/// 職責: 執行 Python / C# / C++ / Java / C / JavaScript / Go / Rust / Ruby / PHP 程式碼 比較輸出結果 判斷答題正確性
/// </summary>
public sealed class CodeJudgeService : IDisposable
{
    /// <summary>執行逾時 (毫秒) - 所有語言相同，不含編譯時間</summary>
    private const int RunTimeoutMs = 5000;

    /// <summary>編譯逾時 (毫秒) - dotnet / g++ / javac 較久，首次執行或電腦忙碌時更久</summary>
    private const int CompileTimeoutMs = 60000;

    /// <summary>執行使用者程式的記憶體上限 (整個程序樹合計；僅 Windows)</summary>
    private const long RunMemoryLimitBytes = 2L << 30;

    /// <summary>編譯步驟的記憶體上限 (dotnet build / g++ 用量較大；僅 Windows)</summary>
    private const long CompileMemoryLimitBytes = 4L << 30;

    /// <summary>原始碼以無 BOM 的 UTF-8 寫出 (BOM 會讓部分編譯器報錯)</summary>
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    private readonly Func<AppSettings> _loadSettings;
    private readonly HttpClient _httpClient;
    private bool _isDisposed;

    public CodeJudgeService() : this(null)
    {
    }

    /// <summary>可注入設定來源 (測試用)；null 表示讀取本機設定檔</summary>
    public CodeJudgeService(Func<AppSettings>? settingsProvider)
    {
        var settingsService = new LocalSettingsService();
        _loadSettings = settingsProvider ?? settingsService.Load;
        // 共用 HttpClient 實例，避免頻繁建立/銷毀導致 Socket 耗盡
        _httpClient = new HttpClient(new HttpClientHandler
        {
            // 不自動處理轉址，避免洩漏原始回應位置
            AllowAutoRedirect = false
        })
        {
            // 合理的預設逾時，防止 AI 呼叫永遠掛住
            Timeout = TimeSpan.FromSeconds(120)
        };
    }

    /// <summary>暫存工作目錄的位置：一般使用系統暫存資料夾，第二個是路徑含非 ASCII 字元時的替代位置 (僅 Windows)</summary>
    internal static IEnumerable<string> WorkRoots
    {
        get
        {
            yield return Path.Combine(Path.GetTempPath(), "B3Exec");
            if (OperatingSystem.IsWindows())
            {
                yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "B3Exec");
            }
        }
    }

    /// <summary>建立暫存工作目錄</summary>
    private static string CreateWorkDir()
    {
        var name = Guid.NewGuid().ToString("N");
        var dir = Path.Combine(WorkRoots.First(), name);
        // Windows 上的 MinGW gcc 以 ANSI 讀命令列，使用者名稱含中文時暫存路徑會變成 '?' 而找不到檔案；
        // 改用純 ASCII 的共用資料夾 (例如 C:\ProgramData)
        if (OperatingSystem.IsWindows() && dir.Any(c => c > 127))
        {
            try
            {
                var alt = Path.Combine(WorkRoots.Last(), name);
                if (!alt.Any(c => c > 127))
                {
                    Directory.CreateDirectory(alt);
                    return alt;
                }
            }
            catch
            {
                // 無法建立就沿用原本的暫存路徑
            }
        }

        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>清理工作目錄（若存在）</summary>
    private static void CleanupWorkDir(string? workDir)
    {
        if (string.IsNullOrWhiteSpace(workDir)) return;
        // 剛被終止的程序可能還在釋放檔案鎖，短暫重試
        for (var attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                if (Directory.Exists(workDir))
                {
                    Directory.Delete(workDir, true);
                }
                return;
            }
            catch
            {
                // 清理失敗不影響主流程
                System.Threading.Thread.Sleep(150);
            }
        }
    }

    /// <summary>啟動程式的方式</summary>
    internal readonly record struct Launch(string FileName, string Args, string? ExtraPath = null);

    /// <summary>
    /// 已準備好、可用不同輸入重複執行的程式 (編譯式語言只編譯一次)
    /// 每次執行都使用全新的工作目錄，前一次執行留下的檔案不會影響下一次
    /// 連結: CodeJudgeService.PrepareAsync
    /// </summary>
    public sealed class PreparedProgram : IAsyncDisposable
    {
        private readonly string _language;
        private readonly string _mainFile;
        private readonly string _code;
        private readonly IReadOnlyDictionary<string, string>? _extraFiles;
        private readonly string[] _reserved;

        /// <summary>參數為本次執行的工作目錄</summary>
        private readonly Func<string, Launch>? _launch;

        /// <summary>編譯成品所在目錄；直譯式語言為 null</summary>
        private readonly string? _buildDir;

        /// <summary>無法執行的原因 (編譯錯誤等)；此時每次執行都回傳這段訊息</summary>
        private readonly string? _error;

        internal PreparedProgram(string error)
        {
            _error = error;
            _language = _mainFile = _code = string.Empty;
            _reserved = [];
        }

        internal PreparedProgram(string language, string mainFile, string code, IReadOnlyDictionary<string, string>? extraFiles,
            string[] reserved, string? buildDir, Func<string, Launch> launch)
        {
            _language = language;
            _mainFile = mainFile;
            _code = code;
            _extraFiles = extraFiles;
            _reserved = reserved;
            _buildDir = buildDir;
            _launch = launch;
        }

        /// <summary>以指定輸入執行一次，返回輸出 (或錯誤訊息)</summary>
        public Task<string> RunAsync(string input) =>
            // 移到背景執行：否則讀取輸出的每一小段都會排回介面執行緒，程式大量輸出時畫面會凍結
            Task.Run(() => RunCoreAsync(input));

        private async Task<string> RunCoreAsync(string input)
        {
            if (_launch == null)
            {
                return _error ?? string.Empty;
            }

            var runDir = CreateWorkDir();
            try
            {
                await File.WriteAllTextAsync(Path.Combine(runDir, _mainFile), _code, Utf8NoBom);
                await WriteExtraFilesAsync(runDir, _extraFiles, _reserved);
                var launch = _launch(runDir);
                return await RunProcessAsync(launch.FileName, launch.Args, input, runDir, launch.ExtraPath);
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                return CannotStart(_language, ex);
            }
            finally
            {
                CleanupWorkDir(runDir);
            }
        }

        public ValueTask DisposeAsync() => new(Task.Run(() => CleanupWorkDir(_buildDir)));
    }

    /// <summary>找不到直譯器 / 編譯器 (未安裝或設定頁路徑錯誤)</summary>
    private static string CannotStart(string language, Exception ex) =>
        string.Format(LocalizationService.T("JudgeCannotStartFmt"), language, ex.Message);

    /// <summary>
    /// 準備程式：編譯式語言在此編譯一次，之後以 RunAsync 逐筆測資執行。編譯失敗不會丟出例外，RunAsync 會回傳錯誤訊息
    /// extraFiles: 主要程式檔以外的檔案 (檔名 → 內容)，會寫入同一工作目錄
    /// 連結: EditorWorkspace.ExtraFiles
    /// </summary>
    public Task<PreparedProgram> PrepareAsync(string language, string code, IReadOnlyDictionary<string, string>? extraFiles = null) =>
        Task.Run(() => PrepareCoreAsync(language, code, extraFiles));

    private async Task<PreparedProgram> PrepareCoreAsync(string language, string code, IReadOnlyDictionary<string, string>? extraFiles)
    {
        var s = _loadSettings();
        PreparedProgram Interpreted(string interpreter, string fileName, string preArgs = "") =>
            new(language, fileName, code, extraFiles, [fileName], null,
                dir => new Launch(interpreter, $"{preArgs}\"{Path.Combine(dir, fileName)}\""));

        try
        {
            return language switch
            {
                "Python" => Interpreted(s.PythonPath, "main.py"),
                "JavaScript" => Interpreted(s.NodePath, "main.js"),
                "Ruby" => Interpreted(s.RubyPath, "main.rb", "-E UTF-8:UTF-8 "),
                "PHP" => Interpreted(s.PhpPath, "main.php", "-f "),
                "C#" => await CompileProgramAsync(language, "Program.cs", code, extraFiles, ["Program.cs", "B3Run.csproj", CSharpEncodingFile],
                    (dir, _) => BuildCSharpAsync(s, dir)),
                "C++" => await CompileProgramAsync(language, "main.cpp", code, extraFiles, ["main.cpp", "main.exe"],
                    (dir, extra) => BuildNativeAsync(s.CppCompilerPath, dir, "main.cpp", extra, [".cpp", ".cc", ".cxx", ".c"], "-std=c++17 -O2", "")),
                "C" => await CompileProgramAsync(language, "main.c", code, extraFiles, ["main.c", "main.exe"],
                    (dir, extra) => BuildNativeAsync(s.CCompilerPath, dir, "main.c", extra, [".c"], "-std=gnu11 -O2", " -lm")),
                "Go" => await CompileProgramAsync(language, "main.go", code, extraFiles, ["main.go", "main.exe"],
                    (dir, _) => BuildToExeAsync(s.GoPath, dir, exe => $"build -o \"{exe}\" \"{Path.Combine(dir, "main.go")}\"")),
                "Rust" => await CompileProgramAsync(language, "main.rs", code, extraFiles, ["main.rs", "main.exe"],
                    (dir, _) => BuildToExeAsync(s.RustcPath, dir, exe => $"\"{Path.Combine(dir, "main.rs")}\" -O --edition 2021 -o \"{exe}\"")),
                "Java" => await PrepareJavaAsync(s, code, extraFiles),
                _ => new PreparedProgram(LocalizationService.T("JudgeBadLanguage"))
            };
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            return new PreparedProgram(CannotStart(language, ex));
        }
    }

    /// <summary>編譯結果：成功時 Launch 產生執行方式 (參數為執行時的工作目錄)，失敗時 Error 為可顯示的訊息</summary>
    private readonly record struct BuildResult(string? Error, Func<string, Launch>? Launch);

    /// <summary>
    /// 編譯共用流程：寫出原始碼並編譯；失敗時立即清理，成功時成品留到 PreparedProgram 釋放
    /// build 參數: 編譯目錄、實際寫入的附加檔名
    /// </summary>
    private static async Task<PreparedProgram> CompileProgramAsync(string language, string mainFile, string code, IReadOnlyDictionary<string, string>? extraFiles,
        string[] reserved, Func<string, List<string>, Task<BuildResult>> build)
    {
        var buildDir = CreateWorkDir();
        var keep = false;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(buildDir, mainFile), code, Utf8NoBom);
            var written = await WriteExtraFilesAsync(buildDir, extraFiles, reserved);
            var result = await build(buildDir, written);
            if (result.Launch == null)
            {
                return new PreparedProgram(result.Error ?? string.Empty);
            }

            keep = true;
            return new PreparedProgram(language, mainFile, code, extraFiles, reserved, buildDir, result.Launch);
        }
        finally
        {
            if (!keep)
            {
                CleanupWorkDir(buildDir);
            }
        }
    }

    /// <summary>編譯 C# (工作目錄內其他 .cs 檔會一併編譯)</summary>
    private static async Task<BuildResult> BuildCSharpAsync(AppSettings settings, string dir)
    {
        var projectPath = Path.Combine(dir, "B3Run.csproj");
        await File.WriteAllTextAsync(projectPath, CSharpProject, Utf8NoBom);
        await File.WriteAllTextAsync(Path.Combine(dir, CSharpEncodingFile), CSharpEncodingSource, Utf8NoBom);

        // 不使用 dotnet run：編譯與執行會共用逾時，編譯警告也會混進程式輸出而誤判
        var outDir = Path.Combine(dir, "bin");
        var build = await CompileAsync(settings.DotNetPath, $"build \"{projectPath}\" -o \"{outDir}\" --nologo -v q -clp:ErrorsOnly", dir);
        return build.Success
            ? new BuildResult(null, _ => new Launch(settings.DotNetPath, $"\"{Path.Combine(outDir, "B3Run.dll")}\""))
            : new BuildResult(build.Output, null);
    }

    /// <summary>以 gcc / g++ 編譯；附加檔中副檔名符合 sourceExtensions 的會一併編譯</summary>
    private static async Task<BuildResult> BuildNativeAsync(string compiler, string dir, string mainFile, List<string> extra, string[] sourceExtensions, string options, string libraries)
    {
        var exePath = Path.Combine(dir, "main.exe");
        var sources = string.Join(' ', extra
            .Where(name => sourceExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            .Prepend(mainFile)
            .Select(name => $"\"{Path.Combine(dir, name)}\""));
        string Args(bool isStatic) => $"{sources} {options}{(isStatic ? " -static" : string.Empty)} -o \"{exePath}\"{libraries}";

        // Windows 的 MinGW 預設動態連結，編出的程式執行時需要 libstdc++-6.dll 等檔案，
        // 這些 DLL 在編譯器目錄、不在 PATH 上，程式會直接啟動失敗且沒有任何輸出。
        // 因此優先靜態連結 (-static，執行檔可獨立執行)
        var useStatic = OperatingSystem.IsWindows();
        var compile = await CompileAsync(compiler, Args(useStatic), dir);
        if (!compile.Success && useStatic && compile.Output.Contains("cannot find", StringComparison.OrdinalIgnoreCase))
        {
            // 編譯器沒有附靜態函式庫：改用動態連結
            useStatic = false;
            compile = await CompileAsync(compiler, Args(false), dir);
        }

        if (!compile.Success)
        {
            return new BuildResult(compile.Output, null);
        }

        // 動態連結時把編譯器目錄加入 PATH，讓執行檔找得到執行階段 DLL
        var compilerDir = OperatingSystem.IsWindows() && !useStatic && Path.IsPathRooted(compiler) ? Path.GetDirectoryName(compiler) : null;
        return new BuildResult(null, _ => new Launch(exePath, string.Empty, compilerDir));
    }

    /// <summary>編譯成單一執行檔 (go build / rustc)</summary>
    private static async Task<BuildResult> BuildToExeAsync(string compiler, string dir, Func<string, string> args)
    {
        var exePath = Path.Combine(dir, "main.exe");
        var compile = await CompileAsync(compiler, args(exePath), dir);
        return compile.Success
            ? new BuildResult(null, _ => new Launch(exePath, string.Empty))
            : new BuildResult(compile.Output, null);
    }

    /// <summary>編譯 Java (需 JDK 11 以上)</summary>
    private static Task<PreparedProgram> PrepareJavaAsync(AppSettings settings, string code, IReadOnlyDictionary<string, string>? extraFiles)
    {
        var (fileName, mainClass) = FindJavaMainClass(code);
        return CompileProgramAsync("Java", fileName, code, extraFiles, [fileName], async (dir, _) =>
        {
            // 不使用單檔原始碼模式 (java Main.java)：編譯與執行會共用逾時。
            // 編譯器以 java -m 啟動，不必另外尋找 javac 的路徑
            var outDir = Path.Combine(dir, "out");
            var compile = await CompileAsync(settings.JavaPath,
                $"{JavaOptions} -m jdk.compiler/com.sun.tools.javac.Main -encoding UTF-8 -proc:none -cp \"{dir}\" -d \"{outDir}\" \"{Path.Combine(dir, fileName)}\"", dir);
            return compile.Success
                ? new BuildResult(null, runDir => new Launch(settings.JavaPath, $"{JavaOptions} -cp \"{outDir}{Path.PathSeparator}{runDir}\" {mainClass}"))
                : new BuildResult(compile.Output, null);
        });
    }

    /// <summary>
    /// Java 共用參數：強制以 UTF-8 讀寫標準輸入 / 輸出 (預設為系統編碼，中文會變亂碼)；
    /// 限制堆積大小，否則 JVM 依實體記憶體決定初始用量，大記憶體電腦會直接超過 RunMemoryLimitBytes 而無法啟動
    /// </summary>
    private const string JavaOptions = "-Xmx1024m -Dfile.encoding=UTF-8 -Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8";

    /// <summary>Java 的文字區塊 / 字串 / 字元 / 註解 (尋找類別前先移除，避免其中的大括號與關鍵字干擾)</summary>
    private static readonly Regex JavaLiteralsAndComments = new(
        """"
        """(?:\\.|[^\\])*?"""|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])*'|//[^\n]*|/\*.*?\*/
        """", RegexOptions.Singleline);

    private static readonly Regex JavaDeclarations = new(
        @"[{}]|\bpackage\s+(?<package>[\w.]+)|(?<public>\bpublic\s+(?:(?:abstract|final|sealed|non-sealed|strictfp)\s+)*)?\b(?:class|interface|enum|record)\s+(?<type>\w+)|(?<main>\bvoid\s+main\s*\()");

    /// <summary>
    /// 找出 Java 原始檔應使用的檔名 (javac 要求與 public 類別同名) 與含有 main 的類別全名；
    /// 使用者的類別不一定叫 Main，也不一定寫在檔案最前面
    /// </summary>
    private static (string FileName, string MainClass) FindJavaMainClass(string code)
    {
        string package = string.Empty;
        string? publicType = null, current = null, mainType = null, firstType = null;
        var depth = 0;
        foreach (Match m in JavaDeclarations.Matches(JavaLiteralsAndComments.Replace(code, " ")))
        {
            if (m.Value == "{")
            {
                depth++;
            }
            else if (m.Value == "}")
            {
                depth--;
            }
            else if (m.Groups["package"].Success && depth == 0)
            {
                package = m.Groups["package"].Value + ".";
            }
            else if (m.Groups["type"].Success && depth == 0)
            {
                current = m.Groups["type"].Value;
                firstType ??= current;
                if (m.Groups["public"].Success)
                {
                    publicType ??= current;
                }
            }
            else if (m.Groups["main"].Success && depth <= 1)
            {
                // depth 0：新版 Java 省略類別的寫法，類別名稱等於檔名
                mainType ??= depth == 0 ? "Main" : current;
            }
        }

        return ((publicType ?? "Main") + ".java", package + (mainType ?? firstType ?? "Main"));
    }

    /// <summary>執行指定語言程式碼一次；同一份程式要跑多筆輸入時改用 PrepareAsync，才不會重複編譯</summary>
    public Task<string> ExecuteAsync(string language, string code, string input, IReadOnlyDictionary<string, string>? extraFiles = null) =>
        // 整段在背景執行，不逐步排回介面執行緒
        Task.Run(async () =>
        {
            await using var program = await PrepareCoreAsync(language, code, extraFiles);
            return await program.RunAsync(input);
        });

    /// <summary>
    /// 將額外檔案寫入工作目錄，回傳實際寫入的檔名
    /// reserved: 不可覆寫的檔名 (主要程式檔等)
    /// </summary>
    private static async Task<List<string>> WriteExtraFilesAsync(string workDir, IReadOnlyDictionary<string, string>? extraFiles, params string[] reserved)
    {
        var written = new List<string>();
        if (extraFiles == null)
        {
            return written;
        }

        foreach (var (rawName, content) in extraFiles)
        {
            // 只取檔名，避免寫到工作目錄之外
            var name = Path.GetFileName(rawName);
            // 檔名含雙引號會破壞編譯器命令列 (Linux / macOS 允許此字元)，一併略過
            if (string.IsNullOrWhiteSpace(name) || name.Contains('"') ||
                Array.Exists(reserved, r => r.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            await File.WriteAllTextAsync(Path.Combine(workDir, name), content ?? string.Empty, Utf8NoBom);
            written.Add(name);
        }

        return written;
    }

    /// <summary>
    /// 比較實際輸出與期望輸出
    /// </summary>
    public bool CompareOutput(string actual, string expected)
    {
        // 標準化換行符和空白，並逐行比對
        var actualNorm = NormalizeOutput(actual);
        var expectedNorm = NormalizeOutput(expected);
        return string.Equals(actualNorm, expectedNorm, StringComparison.Ordinal);
    }

    /// <summary>
    /// 標準化輸出字符串
    /// </summary>
    private string NormalizeOutput(string output)
    {
        if (string.IsNullOrEmpty(output)) return string.Empty;
        // Split into lines, trim each line, collapse inner whitespace, then join with '\n'
        var lines = output.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var s = lines[i].Trim();
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ");
            lines[i] = s;
        }
        // remove empty trailing lines
        int last = lines.Length - 1;
        while (last >= 0 && string.IsNullOrEmpty(lines[last])) last--;
        if (last < 0) return string.Empty;
        return string.Join("\n", lines, 0, last + 1);
    }

    /// <summary>程式結束的方式：自行結束、逾時被終止，或已結束但無法確認輸出是否完整</summary>
    private enum RunOutcome { Exited, TimedOut, Incomplete }

    /// <summary>執行結果；Success 表示在期限內結束且結束代碼為 0</summary>
    private readonly record struct ProcessResult(bool Success, string Output, int ExitCode = 0, RunOutcome Outcome = RunOutcome.Exited);

    /// <summary>執行編譯步驟；失敗時 Output 一定有可顯示的訊息</summary>
    private static async Task<ProcessResult> CompileAsync(string fileName, string args, string workingDir)
    {
        var result = await RunProcessCoreAsync(fileName, args, string.Empty, workingDir, null, CompileTimeoutMs, CompileMemoryLimitBytes);
        if (result.Success)
        {
            return result;
        }

        // 編譯是否成功只看結束代碼，成功時的訊息收不完整沒有影響
        if (result.Outcome == RunOutcome.Incomplete && result.ExitCode == 0)
        {
            return result with { Success = true };
        }

        return result with
        {
            Output = result.Outcome == RunOutcome.TimedOut ? LocalizationService.T("JudgeCompileTimeout")
                : result.Output.Length == 0 ? LocalizationService.T("JudgeCompileFailed")
                : result.Output
        };
    }

    /// <summary>執行使用者程式並返回輸出 (或逾時 / 錯誤訊息)</summary>
    private static async Task<string> RunProcessAsync(string fileName, string args, string input, string workingDir, string? extraPath = null)
    {
        var result = await RunProcessCoreAsync(fileName, args, input, workingDir, extraPath, RunTimeoutMs, RunMemoryLimitBytes);
        if (result.Success || result.Output.Length > 0)
        {
            return result.Output;
        }

        // 崩潰但沒有任何訊息 (例如記憶體存取違規)：Windows 的例外代碼以十六進位顯示較易查詢
        return string.Format(LocalizationService.T("JudgeCrashFmt"), result.ExitCode < 0 ? $"0x{result.ExitCode:X8}" : result.ExitCode);
    }

    /// <summary>主程式結束後，等待子孫程序關閉輸出的寬限時間 (毫秒)</summary>
    private const int OutputGraceMs = 2000;

    /// <summary>終止殘留的子孫程序後，等待剩餘輸出讀完的時間 (毫秒)</summary>
    private const int OutputDrainMs = 5000;

    /// <summary>
    /// 執行程序並返回輸出
    /// </summary>
    private static async Task<ProcessResult> RunProcessCoreAsync(string fileName, string args, string input, string workingDir, string? extraPath, int timeoutMs, long memoryLimitBytes)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            WorkingDirectory = workingDir,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            UseShellExecute = false,
            // 統一以 UTF-8 收送資料，避免中文輸入 / 輸出變亂碼
            // (.NET 與 g++ 編出的程式本來就輸出 UTF-8；Python / Java 以下方設定強制改用 UTF-8)
            StandardInputEncoding = Utf8NoBom,
            StandardOutputEncoding = Utf8NoBom,
            StandardErrorEncoding = Utf8NoBom
        };
        startInfo.Environment["PYTHONIOENCODING"] = "utf-8";
        startInfo.Environment["PYTHONUTF8"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        // go run 需要可寫入的快取目錄；CI / 精簡環境沒有 HOME 時 go 會直接失敗
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GOCACHE")) &&
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOME")) &&
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LOCALAPPDATA")) &&
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("XDG_CACHE_HOME")))
        {
            startInfo.Environment["GOCACHE"] = Path.Combine(Path.GetTempPath(), "B3Exec", "gocache");
        }

        if (!string.IsNullOrEmpty(extraPath))
        {
            startInfo.Environment["PATH"] = extraPath + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        }

        // 避免 dotnet 編譯常駐程序 (MSBuild 節點 / 編譯伺服器) 在逾時或結束後殘留並鎖住工作目錄
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = new Process { StartInfo = startInfo };
        // 宣告在 process 之後、方法結束時先釋放：關閉工作物件會一併終止使用者程式留下的子孫程序
        using var job = OperatingSystem.IsWindows() ? JudgeJob.TryCreate(memoryLimitBytes) : null;
        process.Start();
        job?.Add(process);

        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();
        var outputTask = ReadCappedAsync(process.StandardOutput, outputBuilder);
        var errorTask = ReadCappedAsync(process.StandardError, errorBuilder);
        // 輸入在獨立工作中寫出：程式不讀 stdin 時不會卡住主流程，也受逾時控制
        _ = WriteInputAsync(process.StandardInput, input);

        using var timeout = new System.Threading.CancellationTokenSource(timeoutMs);
        var completed = true;
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            completed = false;
        }
        finally
        {
            // 逾時或任何例外都要終止整個程序樹，避免殭屍程序
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(true);
                }
                catch
                {
                    // ignore
                }

                try
                {
                    using var killWait = new System.Threading.CancellationTokenSource(2000);
                    await process.WaitForExitAsync(killWait.Token);
                }
                catch
                {
                    // ignore
                }
            }
        }

        if (!completed)
        {
            return new ProcessResult(false, LocalizationService.T("JudgeTimeout"), Outcome: RunOutcome.TimedOut);
        }

        // 讀到管線結尾才算收完整。子孫程序若仍握著管線就不會有結尾：寬限後終止它們，管線隨之關閉，主程式寫出的內容仍讀得到
        var readTask = Task.WhenAll(outputTask, errorTask);
        await Task.WhenAny(readTask, Task.Delay(OutputGraceMs));
        if (!readTask.IsCompleted)
        {
            job?.KillAll();
            await Task.WhenAny(readTask, Task.Delay(OutputDrainMs));
        }

        if (!outputTask.IsCompletedSuccessfully || !outputTask.Result)
        {
            return new ProcessResult(false, LocalizationService.T("JudgeIncomplete"), process.ExitCode, RunOutcome.Incomplete);
        }

        string output;
        string error;
        lock (outputBuilder) { output = outputBuilder.ToString(); }
        lock (errorBuilder) { error = errorBuilder.ToString(); }
        if (process.ExitCode == 0)
        {
            return new ProcessResult(true, output.Trim());
        }

        var detail = string.IsNullOrWhiteSpace(error) ? output.Trim() : error.Trim();
        // .NET 與 Java 會自行遵守上限並回報 OutOfMemory (.NET 有時只印出 Out of memory.)，不會觸發工作物件的通知
        if (job?.MemoryLimitExceeded() == true || detail.Contains("OutOfMemoryE", StringComparison.Ordinal) ||
            detail.StartsWith("Out of memory.", StringComparison.Ordinal))
        {
            detail = $"{LocalizationService.T("JudgeMemoryLimit")}\n{detail}".Trim();
        }

        return new ProcessResult(false, detail, process.ExitCode);
    }

    /// <summary>單一輸出串流最多保留的字元數，避免無限輸出吃光記憶體</summary>
    private const int MaxOutputChars = 1_000_000;

    /// <summary>
    /// 在專用執行緒上執行會阻塞的管線讀寫。Windows 的匿名管線不支援非同步，ReadAsync 實際上是占用一條集區執行緒等待；
    /// 集區忙碌時讀取會排在其他工作之後，程式結束很久仍未開始，輸出因此遺失
    /// </summary>
    private static Task<T> RunBlockingAsync<T>(Func<T> action) =>
        Task.Factory.StartNew(action, System.Threading.CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>讀取串流並限制保留長度；超過上限仍持續排空管線，避免子程序被阻塞。返回是否讀到管線結尾</summary>
    private static Task<bool> ReadCappedAsync(StreamReader reader, StringBuilder sink) =>
        RunBlockingAsync(() => ReadCapped(reader, sink));

    private static bool ReadCapped(StreamReader reader, StringBuilder sink)
    {
        var buffer = new char[4096];
        var truncated = false;
        var reachedEnd = false;
        try
        {
            int n;
            while ((n = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                lock (sink)
                {
                    var room = MaxOutputChars - sink.Length;
                    if (room > 0)
                    {
                        sink.Append(buffer, 0, Math.Min(n, room));
                    }
                    if (n > room)
                    {
                        truncated = true;
                    }
                }
            }
            reachedEnd = true;
        }
        catch (IOException)
        {
            // 程序被終止時管線中斷
        }
        catch (ObjectDisposedException)
        {
        }

        if (truncated)
        {
            lock (sink)
            {
                sink.Append($"\n...({LocalizationService.T("JudgeTruncated")})");
            }
        }

        return reachedEnd;
    }

    /// <summary>寫入標準輸入後關閉；程式提早結束造成的管線錯誤直接忽略</summary>
    private static Task WriteInputAsync(StreamWriter writer, string input) =>
        RunBlockingAsync(() =>
        {
            WriteInput(writer, input);
            return true;
        });

    private static void WriteInput(StreamWriter writer, string input)
    {
        try
        {
            if (!string.IsNullOrEmpty(input))
            {
                writer.Write(input);
                writer.Flush();
            }
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            try
            {
                writer.Close();
            }
            catch
            {
                // ignore
            }
        }
    }

    private const string CSharpEncodingFile = "B3ConsoleEncoding.g.cs";

    /// <summary>
    /// 一併編譯進使用者 C# 程式的初始化碼：.NET 的主控台預設使用系統編碼 (繁體中文 Windows 為 Big5)，改為 UTF-8 中文才不會變亂碼
    /// </summary>
    private const string CSharpEncodingSource = """
internal static class B3ConsoleEncoding
{
    [global::System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init()
    {
        global::System.Console.OutputEncoding = new global::System.Text.UTF8Encoding(false);
        global::System.Console.InputEncoding = new global::System.Text.UTF8Encoding(false);
    }
}
""";

    /// <summary>C# 專案檔</summary>
    private const string CSharpProject = """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>
""";

    /// <summary>釋放資源</summary>
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _httpClient?.Dispose();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Windows 工作物件 (Job Object) - 限制判題程序樹的記憶體總量，並在關閉時終止其中所有程序
/// 控制代碼由作業系統在本程式結束 (含當機) 時關閉，因此使用者的程式不會殘留
/// 建立或加入失敗時不影響判題，只是沒有這層保護
/// 連結: CodeJudgeService.RunProcessCoreAsync
/// </summary>
internal sealed class JudgeJob : IDisposable
{
    private const int AssociateCompletionPortInformation = 7;
    private const int ExtendedLimitInformation = 9;
    private const uint LimitJobMemory = 0x200;
    private const uint LimitKillOnJobClose = 0x2000;
    private const uint MessageJobMemoryLimit = 10;

    private readonly SafeFileHandle _job;

    /// <summary>接收「超過記憶體上限」通知的完成埠</summary>
    private readonly SafeFileHandle _port;

    private JudgeJob(SafeFileHandle job, SafeFileHandle port)
    {
        _job = job;
        _port = port;
    }

    /// <summary>建立工作物件；失敗回傳 null</summary>
    public static JudgeJob? TryCreate(long memoryLimitBytes)
    {
        var job = CreateJobObject(IntPtr.Zero, null);
        var port = CreateIoCompletionPort(new IntPtr(-1), IntPtr.Zero, UIntPtr.Zero, 1);
        var limits = new ExtendedLimits { JobMemoryLimit = (nuint)memoryLimitBytes };
        limits.Basic.LimitFlags = LimitKillOnJobClose | LimitJobMemory;
        if (job.IsInvalid || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits, (uint)Marshal.SizeOf<ExtendedLimits>()))
        {
            job.Dispose();
            port.Dispose();
            return null;
        }

        if (!port.IsInvalid)
        {
            // 失敗時只是收不到超過上限的通知，上限本身仍有效
            var association = new CompletionPortAssociation { Port = port.DangerousGetHandle() };
            SetInformationJobObject(job, AssociateCompletionPortInformation, ref association, (uint)Marshal.SizeOf<CompletionPortAssociation>());
        }

        return new JudgeJob(job, port);
    }

    /// <summary>加入程序，之後它產生的子程序也會自動納入 (程序已結束時會失敗，可忽略)</summary>
    public void Add(Process process)
    {
        try
        {
            AssignProcessToJobObject(_job, process.SafeHandle);
        }
        catch (InvalidOperationException)
        {
            // 程序已結束
        }
    }

    /// <summary>立即終止其中所有程序</summary>
    public void KillAll() => TerminateJobObject(_job, 1);

    /// <summary>是否曾有程序因超過上限而配置記憶體失敗</summary>
    public bool MemoryLimitExceeded()
    {
        if (_port.IsInvalid)
        {
            return false;
        }

        while (GetQueuedCompletionStatus(_port, out var message, out _, out _, 0))
        {
            if (message == MessageJobMemoryLimit)
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        _job.Dispose();
        _port.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CompletionPortAssociation
    {
        public IntPtr Key;
        public IntPtr Port;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int infoClass, ref ExtendedLimits info, uint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int infoClass, ref CompletionPortAssociation info, uint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeFileHandle CreateIoCompletionPort(IntPtr file, IntPtr existingPort, UIntPtr key, uint threads);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetQueuedCompletionStatus(SafeFileHandle port, out uint bytes, out UIntPtr key, out IntPtr overlapped, uint milliseconds);
}
