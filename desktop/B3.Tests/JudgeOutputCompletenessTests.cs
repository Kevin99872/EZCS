using System.Diagnostics;
using B3.Models;
using B3.Services;
using Microsoft.Win32.SafeHandles;

namespace B3.Tests;

/// <summary>會刻意塞滿執行緒集區，不可與其他測試同時執行</summary>
[CollectionDefinition("JudgeOutput", DisableParallelization = true)]
public sealed class JudgeOutputCollection { }

/// <summary>
/// 程式結束後輸出是否收完整：收不完整時不可當成正常輸出回傳
/// 連結: CodeJudgeService.RunProcessCoreAsync
/// </summary>
[Collection("JudgeOutput")]
public sealed class JudgeOutputCompletenessTests
{
    private static CodeJudgeService Judge() => new(() => new AppSettings());

    private static string NewTempFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "B3Tests");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "output_" + Guid.NewGuid().ToString("N") + ".txt");
    }

    [RuntimeFact("python")]
    public async Task BusyThreadPool_DoesNotTruncateOutput()
    {
        // 程序結束與計時器的通知會優先執行，一般工作則要排隊。讀取輸出若也在集區執行，集區縮減執行緒時
        // 下一次讀取會排到所有工作之後，超過寬限時間 (2 秒) 仍未開始，結果只剩第一行
        const int count = 16;
        var dir = Directory.CreateTempSubdirectory("B3Tests_").FullName;
        ThreadPool.GetMaxThreads(out var maxWorkers, out var maxIo);
        ThreadPool.GetMinThreads(out var minWorkers, out var minIo);
        var workers = Math.Max(minWorkers, Environment.ProcessorCount);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var feeder = new Thread(() =>
        {
            // 等程式全部啟動，再縮減執行緒並塞滿集區 (一般工作約需排隊 3 秒以上)，最後才放行程式輸出
            while (Directory.GetFiles(dir, "*.started").Length < count && !stop.IsCancellationRequested) Thread.Sleep(10);
            Thread.Sleep(200);
            ThreadPool.SetMinThreads(minWorkers, minIo);
            ThreadPool.SetMaxThreads(workers, maxIo);
            var go = false;
            while (!stop.IsCancellationRequested)
            {
                while (ThreadPool.PendingWorkItemCount < workers * 200 && !stop.IsCancellationRequested)
                {
                    ThreadPool.UnsafeQueueUserWorkItem(_ => { if (!stop.IsCancellationRequested) Thread.Sleep(15); }, null);
                }
                if (!go)
                {
                    File.WriteAllText(Path.Combine(dir, "go"), "");
                    go = true;
                }
                Thread.Sleep(5);
            }
        })
        { IsBackground = true };

        try
        {
            var code = "import os,time\n" +
                       $"d=r'{dir}'\nopen(os.path.join(d,str(os.getpid())+'.started'),'w').close()\n" +
                       "while not os.path.exists(os.path.join(d,'go')): time.sleep(0.02)\n" +
                       "print('你好，世界', flush=True)\ntime.sleep(0.2)\nprint(input())";
            using var j = Judge();
            await using var program = await j.PrepareAsync("Python", code);
            Assert.True(ThreadPool.SetMinThreads(Math.Max(minWorkers, count * 4), minIo));
            feeder.Start();
            string[] results;
            try
            {
                results = await Task.WhenAll(Enumerable.Range(0, count).Select(i => program.RunAsync($"測試輸入{i}\n")));
            }
            finally
            {
                stop.Cancel();
                feeder.Join();
            }

            Assert.Equal(Enumerable.Range(0, count).Select(i => $"你好，世界\n測試輸入{i}"), results.Select(r => r.Replace("\r\n", "\n")));
        }
        finally
        {
            ThreadPool.SetMaxThreads(maxWorkers, maxIo);
            ThreadPool.SetMinThreads(minWorkers, minIo);
            Directory.Delete(dir, true);
        }
    }

    [RuntimeFact("python")]
    public async Task BackgroundChildHoldingOutput_DoesNotBlock_AndMainOutputIsKept()
    {
        if (!OperatingSystem.IsWindows()) return; // Job Object 僅 Windows
        var pidFile = NewTempFile();
        try
        {
            // 子程序繼承標準輸出並持續握著，主程式結束後管線不會關閉
            var code = "import subprocess,sys\n" +
                       "p=subprocess.Popen([sys.executable,'-c','import time;time.sleep(120)'])\n" +
                       $"open(r'{pidFile}','w').write(str(p.pid))\nprint('done')";
            var sw = Stopwatch.StartNew();
            Assert.Equal("done", await Judge().ExecuteAsync("Python", code, ""));
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"等待過久: {sw.Elapsed}");

            var pid = int.Parse(File.ReadAllText(pidFile));
            Assert.True(await DiesAsync(pid), $"程序 {pid} 仍存活");
        }
        finally
        {
            try { File.Delete(pidFile); } catch { }
        }
    }

    [RuntimeFact("python")]
    public async Task OutputThatNeverEnds_IsReported_NotReturnedAsResult()
    {
        if (!OperatingSystem.IsWindows()) return;
        var handleFile = NewTempFile();
        try
        {
            // 把標準輸出的寫入端複製到本測試程序：終止整個程序樹也關不掉它，因此永遠等不到輸出結束
            var code = "import ctypes,os,msvcrt\nfrom ctypes import wintypes as w\n" +
                       "k=ctypes.WinDLL('kernel32',use_last_error=True)\n" +
                       "k.OpenProcess.restype=w.HANDLE\nk.GetCurrentProcess.restype=w.HANDLE\n" +
                       "k.DuplicateHandle.argtypes=[w.HANDLE,w.HANDLE,w.HANDLE,ctypes.POINTER(w.HANDLE),w.DWORD,w.BOOL,w.DWORD]\n" +
                       $"t=k.OpenProcess(0x40,False,{Environment.ProcessId})\nh=w.HANDLE()\n" +
                       "assert k.DuplicateHandle(k.GetCurrentProcess(),msvcrt.get_osfhandle(1),t,ctypes.byref(h),0,False,2)\n" +
                       $"open(r'{handleFile}','w').write(str(h.value))\nprint('partial')";
            var sw = Stopwatch.StartNew();
            var r = await Judge().ExecuteAsync("Python", code, "");
            Assert.True(File.Exists(handleFile), r);
            Assert.Contains("無法確認輸出是否完整", r);
            Assert.DoesNotContain("partial", r);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(15), $"等待過久: {sw.Elapsed}");
        }
        finally
        {
            if (File.Exists(handleFile))
            {
                new SafeFileHandle((nint)long.Parse(File.ReadAllText(handleFile)), ownsHandle: true).Dispose();
                File.Delete(handleFile);
            }
        }
    }

    private static async Task<bool> DiesAsync(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            for (var i = 0; i < 30 && !p.HasExited; i++) await Task.Delay(100);
            if (p.HasExited) return true;
            p.Kill(true); // 失敗時也不要把測試產生的程序留在開發者電腦上
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}
