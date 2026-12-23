using System.Diagnostics;
using B3.Models;
using B3.Services;

namespace B3.Tests;

/// <summary>
/// CodeJudgeService 各語言執行器測試：不使用 mock，直接呼叫本機真實的直譯器 / 編譯器；
/// 找不到執行檔的語言以 RuntimeFact 略過。設定以注入方式提供，不會讀寫使用者的 settings.json。
/// </summary>
public sealed class CodeJudgeExecutorTests
{
    private static CodeJudgeService Judge(Action<AppSettings>? tweak = null)
    {
        var s = new AppSettings();
        tweak?.Invoke(s);
        return new CodeJudgeService(() => s);
    }

    // ---- stdin 加總 ----
    [RuntimeFact("python")]
    public async Task Python_StdinSum()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "a,b=map(int,input().split())\nprint(a+b)", "3 4\n");
        Assert.Equal("7", r);
    }

    [RuntimeFact("node")]
    public async Task JavaScript_StdinSum()
    {
        using var j = Judge();
        var code = "const t=require('fs').readFileSync(0,'utf8').trim().split(/\\s+/).map(Number);console.log(t[0]+t[1]);";
        Assert.Equal("7", await j.ExecuteAsync("JavaScript", code, "3 4\n"));
    }

    [RuntimeFact("java")]
    public async Task Java_StdinSum_And_Chinese()
    {
        using var j = Judge();
        var code = "import java.util.*;public class Main{public static void main(String[] a){Scanner s=new Scanner(System.in);int x=s.nextInt(),y=s.nextInt();System.out.println(x+y);System.out.println(s.next());}}";
        Assert.Equal("7\n你好世界", (await j.ExecuteAsync("Java", code, "3 4\n你好世界\n")).Replace("\r\n", "\n"));
    }

    [RuntimeFact("go")]
    public async Task Go_StdinSum()
    {
        using var j = Judge();
        var code = "package main\nimport \"fmt\"\nfunc main(){var a,b int;fmt.Scan(&a,&b);fmt.Println(a+b)}";
        Assert.Equal("7", await j.ExecuteAsync("Go", code, "3 4\n"));
    }

    [RuntimeFact("ruby")]
    public async Task Ruby_StdinSum()
    {
        using var j = Judge();
        Assert.Equal("7", await j.ExecuteAsync("Ruby", "a,b=gets.split.map(&:to_i)\nputs a+b", "3 4\n"));
    }

    [RuntimeFact("php")]
    public async Task Php_StdinSum()
    {
        using var j = Judge();
        Assert.Equal("7", await j.ExecuteAsync("PHP", "<?php\nfscanf(STDIN,\"%d %d\",$a,$b);echo $a+$b,\"\\n\";", "3 4\n"));
    }

    [RuntimeFact("gcc")]
    public async Task C_StdinSum_WithMath()
    {
        using var j = Judge();
        var code = "#include <stdio.h>\n#include <math.h>\nint main(){int a,b;scanf(\"%d %d\",&a,&b);printf(\"%d %.0f\\n\",a+b,sqrt(16.0));return 0;}";
        Assert.Equal("7 4", await j.ExecuteAsync("C", code, "3 4\n"));
    }

    [RuntimeFact("g++")]
    public async Task Cpp_StdinSum()
    {
        using var j = Judge();
        var code = "#include <iostream>\nint main(){int a,b;std::cin>>a>>b;std::cout<<a+b<<std::endl;}";
        Assert.Equal("7", await j.ExecuteAsync("C++", code, "3 4\n"));
    }

    [RuntimeFact("rustc")]
    public async Task Rust_StdinSum()
    {
        using var j = Judge();
        var code = "use std::io::*;fn main(){let mut s=String::new();stdin().read_to_string(&mut s).unwrap();let v:Vec<i32>=s.split_whitespace().map(|x|x.parse().unwrap()).collect();println!(\"{}\",v[0]+v[1]);}";
        Assert.Equal("7", await j.ExecuteAsync("Rust", code, "3 4\n"));
    }

    // ---- 中文輸出 / 輸入 ----
    [RuntimeFact("python")]
    public async Task Python_Chinese_RoundTrip()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "print('你好，世界');print(input())", "測試輸入\n");
        Assert.Equal("你好，世界\n測試輸入", r.Replace("\r\n", "\n"));
    }

    [RuntimeFact("node")]
    public async Task JavaScript_Chinese_RoundTrip()
    {
        using var j = Judge();
        var code = "console.log('你好，世界');console.log(require('fs').readFileSync(0,'utf8').trim());";
        Assert.Equal("你好，世界\n測試輸入", (await j.ExecuteAsync("JavaScript", code, "測試輸入\n")).Replace("\r\n", "\n"));
    }

    [RuntimeFact("go")]
    public async Task Go_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("Go", "package main\nimport \"fmt\"\nfunc main(){fmt.Println(\"你好，世界\")}", ""));

    [RuntimeFact("ruby")]
    public async Task Ruby_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("Ruby", "puts '你好，世界'", ""));

    [RuntimeFact("php")]
    public async Task Php_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("PHP", "<?php echo '你好，世界';", ""));

    [RuntimeFact("gcc")]
    public async Task C_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("C", "#include <stdio.h>\nint main(){puts(\"你好，世界\");return 0;}", ""));

    [RuntimeFact("g++")]
    public async Task Cpp_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("C++", "#include <iostream>\nint main(){std::cout<<\"你好，世界\"<<std::endl;}", ""));

    [RuntimeFact("rustc")]
    public async Task Rust_Chinese() =>
        Assert.Equal("你好，世界", await Judge().ExecuteAsync("Rust", "fn main(){println!(\"你好，世界\");}", ""));

    // ---- 不讀 stdin 的程式、編譯 / 執行錯誤 ----
    [RuntimeFact("python")]
    public async Task Python_NoStdinProgram_WithLargeInput_DoesNotHang()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "print('ok')", new string('x', 5_000_000));
        Assert.Equal("ok", r);
    }

    [RuntimeFact("python")]
    public async Task Python_RuntimeError_ReturnsStderr()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "print('a')\nraise ValueError('壞掉了')", "");
        Assert.Contains("ValueError", r);
        Assert.Contains("壞掉了", r);
    }

    [RuntimeFact("node")]
    public async Task JavaScript_SyntaxError_IsReported()
    {
        var r = await Judge().ExecuteAsync("JavaScript", "function (", "");
        Assert.Contains("SyntaxError", r);
    }

    [RuntimeFact("java")]
    public async Task Java_CompileError_IsReported()
    {
        var r = await Judge().ExecuteAsync("Java", "public class Main{ void x( }", "");
        Assert.False(string.IsNullOrWhiteSpace(r));
        Assert.Contains("error", r, StringComparison.OrdinalIgnoreCase);
    }

    [RuntimeFact("python")]
    public async Task Python_ExtraFiles_AreImportable_AndTraversalIsIgnored()
    {
        using var j = Judge();
        var extra = new Dictionary<string, string>
        {
            ["helper.py"] = "def f(): return '中文模組'",
            ["../escape.txt"] = "x",
            ["main.py"] = "raise SystemExit(1)"
        };
        var r = await j.ExecuteAsync("Python", "import helper\nprint(helper.f())", "", extra);
        Assert.Equal("中文模組", r);
    }

    // ---- 逾時與殘留程序 ----
    private static async Task AssertTimeoutKillsProcessAsync(string language, string code)
    {
        var pidFile = Path.Combine(Path.GetTempPath(), "B3Tests", "pid_" + Guid.NewGuid().ToString("N") + ".txt");
        Directory.CreateDirectory(Path.GetDirectoryName(pidFile)!);
        try
        {
            using var j = Judge();
            var sw = Stopwatch.StartNew();
            var r = await j.ExecuteAsync(language, code.Replace("PIDFILE", pidFile.Replace("\\", "/")), "");
            sw.Stop();
            Assert.Equal("執行逾時", r);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20), $"逾時處理過久: {sw.Elapsed}");

            Assert.True(File.Exists(pidFile), "測試程式應已寫出 PID");
            var pid = int.Parse(File.ReadAllText(pidFile).Trim());
            for (var i = 0; i < 30; i++)
            {
                if (!IsAlive(pid)) break;
                await Task.Delay(100);
            }
            Assert.False(IsAlive(pid), $"逾時後程序 {pid} 仍存活");
        }
        finally
        {
            try { File.Delete(pidFile); } catch { }
        }
    }

    private static bool IsAlive(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return !p.HasExited; }
        catch (ArgumentException) { return false; }
    }

    [RuntimeFact("python")]
    public Task Python_InfiniteLoop_TimesOut_NoLeftoverProcess() =>
        AssertTimeoutKillsProcessAsync("Python", "import os\nopen('PIDFILE','w').write(str(os.getpid()))\nwhile True: pass");

    [RuntimeFact("node")]
    public Task JavaScript_InfiniteLoop_TimesOut_NoLeftoverProcess() =>
        AssertTimeoutKillsProcessAsync("JavaScript", "require('fs').writeFileSync('PIDFILE',String(process.pid));while(true){}");

    [RuntimeFact("php")]
    public Task Php_InfiniteLoop_TimesOut_NoLeftoverProcess() =>
        AssertTimeoutKillsProcessAsync("PHP", "<?php file_put_contents('PIDFILE',getmypid());while(true){}");

    [RuntimeFact("ruby")]
    public Task Ruby_InfiniteLoop_TimesOut_NoLeftoverProcess() =>
        AssertTimeoutKillsProcessAsync("Ruby", "File.write('PIDFILE',Process.pid.to_s)\nloop{}");

    // ---- 輸出截斷 ----
    [RuntimeFact("python")]
    public async Task Python_HugeOutput_IsTruncated()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "import sys\nsys.stdout.write('a'*3000000)", "");
        Assert.Contains("輸出過長，已截斷", r);
        Assert.InRange(r.Length, 900_000, 1_100_000);
    }

    [RuntimeFact("python")]
    public async Task Python_OutputExactlyAtLimit_IsNotTruncated()
    {
        using var j = Judge();
        var r = await j.ExecuteAsync("Python", "import sys\nsys.stdout.write('a'*1000000)", "");
        Assert.DoesNotContain("已截斷", r);
        Assert.Equal(1_000_000, r.Length);
    }

    // ---- 缺少執行環境 ----
    [Theory]
    [InlineData("Python")]
    [InlineData("C#")]
    [InlineData("C++")]
    [InlineData("Java")]
    [InlineData("C")]
    [InlineData("JavaScript")]
    [InlineData("Go")]
    [InlineData("Rust")]
    [InlineData("Ruby")]
    [InlineData("PHP")]
    public async Task MissingRuntime_ReturnsFriendlyMessage(string language)
    {
        const string bad = "this-runtime-does-not-exist-b3";
        using var j = Judge(s =>
        {
            s.PythonPath = s.DotNetPath = s.CppCompilerPath = s.JavaPath = s.CCompilerPath = bad;
            s.NodePath = s.GoPath = s.RustcPath = s.RubyPath = s.PhpPath = bad;
        });
        var r = await j.ExecuteAsync(language, "x", "");
        Assert.Contains("無法啟動", r);
        Assert.Contains(language, r);
    }

    [Fact]
    public async Task UnsupportedLanguage_ReturnsMessage()
    {
        using var j = Judge();
        Assert.Equal("不支援的語言", await j.ExecuteAsync("Brainfuck", "", ""));
    }
}
