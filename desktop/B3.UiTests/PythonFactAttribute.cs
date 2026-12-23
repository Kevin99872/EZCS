using System.Diagnostics;

namespace B3.UiTests;

/// <summary>需要實際執行 Python 的測試；電腦沒有 Python 時略過 (不算失敗)</summary>
public sealed class PythonFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> HasPython = new(() =>
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("python", "-c \"print(1)\"")
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
            });
            return process != null && process.StandardOutput.ReadToEnd().Trim() == "1" && process.WaitForExit(10000);
        }
        catch
        {
            return false;
        }
    });

    public PythonFactAttribute()
    {
        if (!HasPython.Value)
        {
            Skip = "找不到 Python";
        }
    }
}
