using System.Diagnostics;
using B3.Models;
using B3.Services;

namespace B3.Tests;

/// <summary>
/// 判題服務的逾時 / 記憶體上限 / 殘留程序 / 編碼回歸測試：直接呼叫本機真實的執行環境。
/// 同一類別內序列執行，避免多個 dotnet build 互搶 CPU 讓時間斷言失準。
/// </summary>
public sealed class JudgeSandboxTests
{
    private static CodeJudgeService Judge(Action<AppSettings>? tweak = null)
    {
        var s = new AppSettings();
        tweak?.Invoke(s);
        return new CodeJudgeService(() => s);
    }

    private static string Lf(string s) => s.Replace("\r\n", "\n");

    private static string NewTempFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "B3Tests");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "judge_" + Guid.NewGuid().ToString("N") + ".txt");
    }

    private static bool IsAlive(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return !p.HasExited; }
        catch (ArgumentException) { return false; }
    }

    private static async Task AssertDiesAsync(int pid)
    {
        for (var i = 0; i < 30 && IsAlive(pid); i++) await Task.Delay(100);
        var alive = IsAlive(pid);
        if (alive)
        {
            // 失敗時也不要把測試產生的程序留在開發者電腦上
            try { using var p = Process.GetProcessById(pid); p.Kill(true); } catch { }
        }
        Assert.False(alive, $"程序 {pid} 仍存活");
    }

    // ---- 編譯與執行分開計時 ----
    private static async Task AssertRunTimeoutAsync(string language, string code)
    {
        var pidFile = NewTempFile();
        try
        {
            using var j = Judge();
            var sw = Stopwatch.StartNew();
            var r = await j.ExecuteAsync(language, code.Replace("PIDFILE", pidFile.Replace("\\", "/")), "");
            sw.Stop();
            Assert.Equal("執行逾時", r);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(25), $"逾時回報過久: {sw.Elapsed}");
            Assert.True(File.Exists(pidFile), "測試程式應已寫出 PID");
            await AssertDiesAsync(int.Parse(File.ReadAllText(pidFile).Trim()));
        }
        finally
        {
            try { File.Delete(pidFile); } catch { }
        }
    }

    [RuntimeFact("java")]
    public Task Java_InfiniteLoop_TimesOut_NoLeftoverProcess() => AssertRunTimeoutAsync("Java",
        "import java.nio.file.*;public class Main{public static void main(String[] a)throws Exception{Files.writeString(Path.of(\"PIDFILE\"),\"\"+ProcessHandle.current().pid());while(true){}}}");

    [RuntimeFact("dotnet")]
    public Task CSharp_InfiniteLoop_TimesOut_NoLeftoverProcess() => AssertRunTimeoutAsync("C#",
        "File.WriteAllText(\"PIDFILE\", Environment.ProcessId.ToString());\nwhile (true) { }");

    // ---- C# ----
    [RuntimeFact("dotnet")]
    public async Task CSharp_Warnings_DoNotPolluteOutput()
    {
        // 未檢查 null 的 ReadLine 是最常見的寫法，會產生 CS8600 / CS8602 警告
        var r = await Judge().ExecuteAsync("C#", "string s = Console.ReadLine();\nint unused;\nConsole.WriteLine(s.Length);", "abcd\n");
        Assert.Equal("4", r);
    }

    [RuntimeFact("dotnet")]
    public async Task CSharp_Chinese_RoundTrip_AndExtraFiles()
    {
        var extra = new Dictionary<string, string>
        {
            ["Helper.cs"] = "static class Helper { public static string F() => \"附加檔\"; }",
            ["data.txt"] = "資料檔"
        };
        var r = await Judge().ExecuteAsync("C#",
            "Console.WriteLine(\"你好，世界\");Console.WriteLine(Console.ReadLine());Console.WriteLine(Helper.F());Console.WriteLine(File.ReadAllText(\"data.txt\"));Console.Error.WriteLine(\"x\");",
            "測試輸入\n", extra);
        Assert.Equal("你好，世界\n測試輸入\n附加檔\n資料檔", Lf(r));
    }

    [RuntimeFact("dotnet")]
    public async Task CSharp_CompileAndRuntimeErrors_AreReported()
    {
        using var j = Judge();
        Assert.Contains("CS0103", await j.ExecuteAsync("C#", "Console.WriteLine(notDefined);", ""));
        Assert.Contains("壞掉了", await j.ExecuteAsync("C#", "throw new Exception(\"壞掉了\");", ""));
    }

    // ---- 同一份程式跑多筆測資：只編譯一次，前一筆寫出的檔案不會留給下一筆 ----
    private static async Task AssertRunsInCleanFoldersAsync(string language, string code)
    {
        await using var program = await Judge().PrepareAsync(language, code, new Dictionary<string, string> { ["data.txt"] = "D" });
        foreach (var input in new[] { "a", "b", "c" })
        {
            Assert.Equal($"{input} False D", await program.RunAsync(input + "\n"));
        }
    }

    [RuntimeFact("python")]
    public Task Python_PreparedProgram_RunsEachInputInACleanFolder() => AssertRunsInCleanFoldersAsync("Python",
        "import os\nprint(input(), os.path.exists('t.txt'), open('data.txt').read())\nopen('t.txt','w').close()");

    [RuntimeFact("dotnet")]
    public Task CSharp_PreparedProgram_RunsEachInputInACleanFolder() => AssertRunsInCleanFoldersAsync("C#",
        "Console.WriteLine($\"{Console.ReadLine()} {File.Exists(\"t.txt\")} {File.ReadAllText(\"data.txt\")}\");File.WriteAllText(\"t.txt\", \"\");");

    [RuntimeFact("java")]
    public Task Java_PreparedProgram_RunsEachInputInACleanFolder() => AssertRunsInCleanFoldersAsync("Java",
        "import java.nio.file.*;public class Main{public static void main(String[] a)throws Exception{var in=new java.util.Scanner(System.in).nextLine();var t=Path.of(\"t.txt\");System.out.println(in+\" \"+(Files.exists(t)?\"True\":\"False\")+\" \"+Files.readString(Path.of(\"data.txt\")));Files.writeString(t,\"\");}}");

    [RuntimeFact("dotnet")]
    public async Task PreparedProgram_ReportsTheCompileErrorForEveryInput()
    {
        await using var program = await Judge().PrepareAsync("C#", "Console.WriteLine(notDefined);");
        Assert.Contains("CS0103", await program.RunAsync("1"));
        Assert.Contains("CS0103", await program.RunAsync("2"));
    }

    // ---- Java：主類別不一定叫 Main，也不一定在檔案最前面 ----
    [RuntimeTheory("java")]
    [InlineData("public class Solution { public static void main(String[] a) { System.out.println(\"ok\"); } }")]
    [InlineData("package foo.bar;\npublic class Main { public static void main(String[] a) { System.out.println(\"ok\"); } }")]
    [InlineData("class Main { public static void main(String[] a) { System.out.println(new Node().v); } }\nclass Node { String v = \"ok\"; }")]
    [InlineData("class Node { String v = \"ok\"; }\npublic class Main { public static void main(String[] a) { System.out.println(new Node().v); } }")]
    [InlineData("// public class Fake {\n/* class Fake2 { */\npublic final class Main { static String s = \"} class X {\"; static char c = '{', q = '\"'; static String t = \"\"\"\n  } class Y { \\\"\"\"\n  \"\"\"; public static void main(final String... a) { System.out.println(\"ok\"); } }")]
    [InlineData("interface Shape { int area(); }\nenum Color { RED }\nrecord P(int x) { }\npublic class Main { static int area() { return 1; } public static void main(String[] a) { System.out.println(\"ok\"); } }")]
    public async Task Java_MainClass_IsFound(string code) =>
        Assert.Equal("ok", await Judge().ExecuteAsync("Java", code, ""));

    [RuntimeFact("java")]
    public async Task Java_ExtraFiles_AndErrors()
    {
        using var j = Judge();
        var extra = new Dictionary<string, string> { ["data.txt"] = "資料檔" };
        Assert.Equal("資料檔", await j.ExecuteAsync("Java",
            "import java.nio.file.*;public class Main{public static void main(String[] a)throws Exception{System.out.println(Files.readString(Path.of(\"data.txt\")));}}", "", extra));
        Assert.Contains("壞掉了", await j.ExecuteAsync("Java",
            "public class Main{public static void main(String[] a){throw new RuntimeException(\"壞掉了\");}}", ""));
        var compileError = await j.ExecuteAsync("Java", "public class Main{public static void main(String[] a){int 變數 = \"文字\";}}", "");
        Assert.Contains("變數", compileError);
        Assert.Contains("Main.java:1", compileError);
    }

    // ---- Go：本機通常沒有安裝，以假的 go.cmd 確認「先 build 再執行」的參數與流程 ----
    [Fact]
    public async Task Go_IsBuiltThenRun()
    {
        if (!OperatingSystem.IsWindows()) return;
        var fake = Path.ChangeExtension(NewTempFile(), ".cmd");
        // 收到 build -o <exe> <main.go> 時，以系統的 hostname.exe 當作編譯結果
        File.WriteAllText(fake, "@if not \"%1 %2 %~nx4\"==\"build -o main.go\" exit /b 1\r\n@copy /y \"%SystemRoot%\\System32\\hostname.exe\" \"%~3\" >nul\r\n");
        try
        {
            Assert.Equal(System.Net.Dns.GetHostName(), await Judge(s => s.GoPath = fake).ExecuteAsync("Go", "package main", ""), ignoreCase: true);
        }
        finally
        {
            try { File.Delete(fake); } catch { }
        }
    }

    // ---- 標準輸入 ----
    [RuntimeFact("python")]
    public async Task BlankLineInput_IsDeliveredToProgram()
    {
        // 測資是空行時也要送出，否則 input() 會變成 EOFError
        var r = await Judge().ExecuteAsync("Python", "print(repr(input()))", "\n");
        Assert.Equal("''", r);
        Assert.Equal("'   '", await Judge().ExecuteAsync("Python", "print(repr(input()))", "   \n"));
    }

    // ---- 異常結束 ----
    [RuntimeFact("python")]
    public async Task SilentCrash_ReportsExitCode()
    {
        var r = await Judge().ExecuteAsync("Python", "import os\nos._exit(3)", "");
        Assert.Contains("異常結束", r);
        Assert.Contains("3", r);
    }

    // ---- 介面執行緒 ----
    private sealed class CountingContext : SynchronizationContext
    {
        public int Posts;
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref Posts);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                SetSynchronizationContext(this); // 與介面執行緒相同：回呼內仍是同一個 context
                try { d(state); }
                finally { SetSynchronizationContext(null); }
            });
        }
    }

    [RuntimeFact("python")]
    public async Task HugeOutput_DoesNotFloodCallerSynchronizationContext()
    {
        // 介面執行緒呼叫時，讀取輸出的每一小段都不可排回介面執行緒，否則大量輸出會讓畫面凍結
        var context = new CountingContext();
        var previous = SynchronizationContext.Current;
        Task<string> run;
        SynchronizationContext.SetSynchronizationContext(context);
        try { run = Judge().ExecuteAsync("Python", "import sys\nfor _ in range(3000): sys.stdout.write('a'*4096)", ""); }
        finally { SynchronizationContext.SetSynchronizationContext(previous); }
        Assert.Contains("已截斷", await run);
        Assert.True(context.Posts <= 2, $"排回呼叫端執行緒 {context.Posts} 次");
    }

    // ---- 殘留程序 ----
    [RuntimeFact("python")]
    public async Task BackgroundChild_IsKilledAfterMainExits()
    {
        if (!OperatingSystem.IsWindows()) return; // Job Object 僅 Windows
        var pidFile = NewTempFile();
        try
        {
            var code = "import subprocess,sys\n" +
                       "p=subprocess.Popen([sys.executable,'-c','import time;time.sleep(120)'],stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)\n" +
                       $"open(r'{pidFile}','w').write(str(p.pid))\nprint('done')";
            Assert.Equal("done", await Judge().ExecuteAsync("Python", code, ""));
            await AssertDiesAsync(int.Parse(File.ReadAllText(pidFile)));
        }
        finally
        {
            try { File.Delete(pidFile); } catch { }
        }
    }

    [RuntimeFact("python")]
    public async Task WorkDir_IsRemoved_AfterSuccessAndTimeout()
    {
        var file = NewTempFile();
        try
        {
            foreach (var tail in new[] { "", "\nwhile True: pass" })
            {
                await Judge().ExecuteAsync("Python", $"import os\nopen(r'{file}','w',encoding='utf-8').write(os.getcwd()){tail}", "");
                var dir = File.ReadAllText(file);
                Assert.Contains("B3Exec", dir);
                Assert.False(Directory.Exists(dir), "不應留下工作目錄 " + dir);
            }
        }
        finally
        {
            try { File.Delete(file); } catch { }
        }
    }

    // ---- 記憶體上限 (測試程式自己最多只配置約 4 GB，限制失效時也不會拖垮機器) ----
    private static async Task AssertMemoryLimitedAsync(string language, string code)
    {
        if (!OperatingSystem.IsWindows()) return;
        var r = await Judge().ExecuteAsync(language, code, "");
        Assert.DoesNotContain("not limited", r);
        Assert.StartsWith("記憶體超過上限", r);
    }

    [RuntimeFact("python")]
    public Task Python_RunawayMemory_IsLimited() =>
        AssertMemoryLimitedAsync("Python", "b=[]\nfor _ in range(64): b.append(bytes(64*1024*1024))\nprint('not limited')");

    [RuntimeFact("python")]
    public Task Python_SingleHugeAllocation_IsLimited() =>
        AssertMemoryLimitedAsync("Python", "b=bytes(4*1024**3)\nprint('not limited')");

    [RuntimeFact("node")]
    public Task Node_RunawayMemory_IsLimited() =>
        AssertMemoryLimitedAsync("JavaScript", "const b=[];for(let i=0;i<64;i++)b.push(Buffer.alloc(64*1024*1024,1));console.log('not limited');");

    [RuntimeFact("java")]
    public Task Java_RunawayMemory_IsLimited() =>
        AssertMemoryLimitedAsync("Java", "import java.util.*;public class Main{public static void main(String[] a){List<byte[]> b=new ArrayList<>();for(int i=0;i<64;i++)b.add(new byte[64*1024*1024]);System.out.println(\"not limited\");}}");

    [RuntimeFact("dotnet")]
    public Task CSharp_RunawayMemory_IsLimited() =>
        AssertMemoryLimitedAsync("C#", "var b=new List<byte[]>();for(int i=0;i<64;i++){var x=new byte[64*1024*1024];Array.Fill(x,(byte)1);b.Add(x);}Console.WriteLine(\"not limited\");");

    [RuntimeFact("python")]
    public async Task ReasonableMemory_IsAllowed() =>
        Assert.Equal("536870912", await Judge().ExecuteAsync("Python", "b=bytes(512*1024*1024)\nprint(len(b))", ""));

    // ---- 同時多個判題 ----
    [RuntimeFact("python")]
    public async Task ConcurrentRuns_DoNotMixResults()
    {
        using var j = Judge();
        var runs = Enumerable.Range(0, 16).Select(i => j.ExecuteAsync("Python", $"print(int(input())*{i})", "7\n")).ToArray();
        var results = await Task.WhenAll(runs);
        Assert.Equal(Enumerable.Range(0, 16).Select(i => (i * 7).ToString()), results);
    }
}
