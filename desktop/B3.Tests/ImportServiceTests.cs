using System.Diagnostics;
using System.Text;
using B3.Data;
using B3.Models;
using B3.Services;
using B3.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace B3.Tests;

/// <summary>找得到執行檔才執行，否則以明確理由略過</summary>
public sealed class RuntimeFactAttribute : FactAttribute
{
    public RuntimeFactAttribute(string executable)
    {
        if (!RuntimeProbe.Exists(executable))
        {
            Skip = $"本機找不到 {executable}，略過需要該執行環境的測試";
        }
    }
}

/// <summary>Theory 版本：找不到執行檔時略過</summary>
public sealed class RuntimeTheoryAttribute : TheoryAttribute
{
    public RuntimeTheoryAttribute(string executable)
    {
        if (!RuntimeProbe.Exists(executable))
        {
            Skip = $"本機找不到 {executable}，略過需要該執行環境的測試";
        }
    }
}

internal static class RuntimeProbe
{
    public static bool Exists(string exe)
    {
        try
        {
            // Go 沒有 --version，會以錯誤結束，要用 go version
            using var p = Process.Start(new ProcessStartInfo(exe, exe == "go" ? "version" : "--version")
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
            })!;
            p.WaitForExit(10000);
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    public static async Task<string> RunScriptAsync(string exe, string scriptFile, string code, string input)
    {
        var dir = Path.Combine(Path.GetTempPath(), "B3Tests", "run", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, scriptFile);
            await File.WriteAllTextAsync(path, code, new UTF8Encoding(false));
            var psi = new ProcessStartInfo(exe, $"\"{path}\"")
            {
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            psi.Environment["PYTHONIOENCODING"] = "utf-8";
            using var p = Process.Start(psi)!;
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            await p.StandardInput.WriteAsync(input);
            p.StandardInput.Close();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            try { await p.WaitForExitAsync(cts.Token); }
            catch (OperationCanceledException) { try { p.Kill(true); } catch { } return "<<TIMEOUT>>"; }
            var stdout = await outTask;
            var stderr = await errTask;
            return p.ExitCode == 0 ? stdout : stdout + "\n<<STDERR>>" + stderr;
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}

public class ConvertGitHubUrlTests
{
    [Theory]
    [InlineData("https://github.com/u/r/blob/main/a/b.csv", "https://raw.githubusercontent.com/u/r/main/a/b.csv")]
    [InlineData("http://GitHub.com/u/r/blob/dev/x.csv", "https://raw.githubusercontent.com/u/r/dev/x.csv")]
    [InlineData("https://raw.githubusercontent.com/u/r/main/x.csv", "https://raw.githubusercontent.com/u/r/main/x.csv")]
    [InlineData("https://github.com/u/r/tree/main", "https://github.com/u/r/tree/main")]
    [InlineData("https://example.com/blob/x.csv", "https://example.com/blob/x.csv")]
    public void Converts_only_github_blob_urls(string input, string expected) =>
        Assert.Equal(expected, ProblemImportService.ConvertGitHubUrl(input));
}

public class DownloadValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("ftp://example.com/a.csv")]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/csv;base64,QQ==")]
    public async Task Rejects_non_http_schemes(string url)
    {
        using var svc = new ProblemImportService();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(url));
        Assert.Contains("http", ex.Message);
    }

    [Theory]
    [InlineData("https://example.com/a.txt")]
    [InlineData("https://example.com/a")]
    [InlineData("https://example.com/a.csv.exe")]
    [InlineData("https://github.com/u/r/blob/main/a.json")]
    public async Task Rejects_wrong_extensions_before_any_network_access(string url)
    {
        using var svc = new ProblemImportService();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(url));
        Assert.Contains(".csv", ex.Message);
    }

    [Theory]
    [InlineData("http://127.0.0.1/a.csv")]
    [InlineData("http://127.1.2.3:8080/a.csv")]
    [InlineData("http://localhost/a.csv")]
    [InlineData("http://[::1]/a.csv")]
    [InlineData("http://10.0.0.5/a.csv")]
    [InlineData("http://172.16.0.1/a.csv")]
    [InlineData("http://192.168.1.1/a.csv")]
    [InlineData("http://169.254.169.254/latest/a.csv")]
    [InlineData("http://0.0.0.0/a.csv")]
    [InlineData("http://[::ffff:127.0.0.1]/a.csv")]
    [InlineData("http://100.64.0.1/a.csv")]
    public async Task Rejects_private_and_loopback_addresses(string url)
    {
        using var svc = new ProblemImportService();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(url));
        Assert.Contains("本機", ex.Message);
    }
}

public class CsvParsingTests : IDisposable
{
    private const string Header = "ProblemCode,ExamType,Title,Description,Difficulty,Status,SolutionLanguage,SolutionCode,OrderIndex,IsExample,TestInput,ExpectedOutput";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "B3Tests", "csv", Guid.NewGuid().ToString("N"));

    public CsvParsingTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private string Write(string content, string name = "p.csv")
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, content, new UTF8Encoding(true));
        return path;
    }

    [Fact]
    public async Task Parses_quoted_multiline_fields_and_validates()
    {
        var csv = Header + "\n" +
                  "T001,TQC,加法,\"第一行\n第二行, 含逗號 \"\"引號\"\"\",1,Active,py,\"a,b=map(int,input().split())\nprint(a+b)\",1,True,1 2,3\n";
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        var row = Assert.Single(preview.Rows);
        Assert.Empty(preview.Issues);
        Assert.True(row.IsValid);
        Assert.Equal("T001", row.ProblemCode);
        Assert.Contains("含逗號 \"引號\"", row.Description);
        Assert.Equal("Python", Assert.Single(svc.BuildProblemForms(preview.Rows)).SolutionLanguage);   // py → Python
        Assert.Equal(2, row.RowNumber);
        Assert.True(row.IsExample);
        Assert.Equal("1 2", row.TestInput);
    }

    [Fact]
    public async Task Reports_validation_errors_per_row()
    {
        var csv = Header + "\n" +
                  ",TQC,t,d,1,Draft,Python,,1,True,in,out\n" +   // 缺 ProblemCode
                  "T2,TQC,,d,1,Draft,Python,,1,True,in,out\n" +    // 缺 Title
                  "T3,TQC,t,d,1,Draft,Python,,1,True,,out\n" +     // 缺 TestInput
                  "T4,TQC,t,d,1,Draft,Python,,1,True,in,\n" +      // 缺 ExpectedOutput
                  "T5,TQC,t,d,1,Draft,Python,,1,True,in,out\n";    // 正確
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        Assert.Equal(5, preview.RowCount);
        Assert.Equal(1, preview.ValidRowCount);
        Assert.Equal(4, preview.Issues.Count(i => i.Severity == ProblemImportSeverity.Error));
        Assert.Equal(new[] { 2, 3, 4, 5 }, preview.Issues.Select(i => i.RowNumber).OrderBy(x => x));
    }

    [Fact]
    public async Task Chinese_header_aliases_and_bom_are_accepted()
    {
        var csv = "題目代碼,考照種類,題目標題,題目敘述,難度,狀態,解法語言,解法程式碼,測試順序,是否範例,測試資料,驗證資料\n" +
                  "Z1,TQC,標題,說明,2,Draft,js,,1,False,1,2\n";
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        var row = Assert.Single(preview.Rows);
        Assert.True(row.IsValid, row.ValidationMessage);
        Assert.Equal("Z1", row.ProblemCode);
        Assert.Equal("JavaScript", Assert.Single(svc.BuildProblemForms(preview.Rows)).SolutionLanguage);
        Assert.Equal(2, row.Difficulty);
        Assert.False(row.IsExample);
    }

    [Fact]
    public async Task Unsupported_extension_is_rejected()
    {
        using var svc = new ProblemImportService();
        await Assert.ThrowsAsync<NotSupportedException>(() => svc.PreviewSpreadsheetAsync(Write("x", "p.txt")));
    }

    [Fact]
    public async Task BuildProblemForms_merges_rows_by_problem_code_case_insensitively_and_orders_test_cases()
    {
        var csv = Header + "\n" +
                  "M1,TQC,標題,說明,2,Draft,cpp,code1,2,False,in2,out2\n" +
                  "m1,TQC,標題,說明,2,Draft,cpp,code1,1,True,in1,out1\n" +
                  "M2,CPE,另一題,說明,3,Active,Rust,,1,True,x,y\n";
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        Assert.Empty(preview.Issues);
        var forms = svc.BuildProblemForms(preview.Rows);
        Assert.Equal(2, forms.Count);
        var m1 = forms.Single(f => f.ProblemCode.Equals("M1", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("C++", m1.SolutionLanguage);
        Assert.Equal(new[] { 1, 2 }, m1.TestCases.Select(t => t.OrderIndex));
        Assert.Equal(new[] { "in1", "in2" }, m1.TestCases.Select(t => t.Input));
        Assert.True(m1.TestCases[0].IsExample);
        var m2 = forms.Single(f => f.ProblemCode == "M2");
        Assert.Equal("CPE", m2.ExamType);
        Assert.Equal("Rust", m2.SolutionLanguage);
        Assert.Single(m2.TestCases);
    }

    [Fact]
    public async Task Template_csv_round_trips_through_the_parser()
    {
        using var svc = new ProblemImportService();
        var path = Write(svc.BuildTemplateCsv(), "template.csv");
        var preview = await svc.PreviewSpreadsheetAsync(path);
        Assert.NotEmpty(preview.Rows);
        Assert.DoesNotContain(preview.Issues, i => i.Severity == ProblemImportSeverity.Error);
    }

    [Theory]
    [InlineData("PY", "Python")] [InlineData("Node", "JavaScript")] [InlineData("C#", "C#")]
    [InlineData("golang", "Go")] [InlineData("", "Python")] [InlineData("Cobol", "Cobol")]
    public async Task Language_aliases_are_normalised_when_building_forms(string raw, string expected)
    {
        var csv = Header + $"\nL1,TQC,t,d,1,Draft,{raw},,1,True,i,o\n";
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        var form = Assert.Single(svc.BuildProblemForms(preview.Rows));
        Assert.Equal(expected, form.SolutionLanguage);
    }

    [Fact]
    public async Task Unknown_language_is_only_a_warning_not_an_error()
    {
        var csv = Header + "\nL2,TQC,t,d,1,Draft,Cobol,,1,True,i,o\n";
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Write(csv));
        Assert.DoesNotContain(preview.Issues, i => i.Severity == ProblemImportSeverity.Error);
    }
}

[Collection("Database")]
public class ImportDatabaseTests
{
    private static ProblemImportFormModel Form(string code, string title, params (string i, string o)[] cases) => new()
    {
        ProblemCode = code, ExamType = "TQC", Title = title, Description = "d", Difficulty = 1,
        Status = "Draft", SolutionLanguage = "Python", SolutionCode = "print(1)",
        TestCases = cases.Select((c, idx) => new ProblemImportTestCaseModel
            { OrderIndex = idx + 1, Input = c.i, ExpectedOutput = c.o, IsExample = idx == 0 }).ToList()
    };

    private static async Task<(string title, int cases)> Read(string code)
    {
        await using var db = new ExamDbContext();
        var p = await db.Problems.SingleAsync(x => x.ProblemCode == code);
        return (p.Title, await db.TestCases.CountAsync(t => t.ProblemId == p.ProblemId));
    }

    [Fact]
    public void Test_run_uses_a_temp_data_directory()
    {
        Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), AppPaths.DataDirectory, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Path.GetFullPath(TestEnvironment.DataDir), AppPaths.DataDirectory);
    }

    [Fact]
    public async Task Import_creates_then_overwrite_false_skips_and_keeps_test_cases()
    {
        using var svc = new ProblemImportService();
        var first = await svc.ImportProblemFormsAsync(new[] { Form("DB_A", "原標題", ("1", "a"), ("2", "b")) });
        Assert.Equal(1, first.CreatedProblems);
        Assert.Equal(2, first.ImportedTestCases);

        var skipped = await svc.ImportProblemFormsAsync(
            new[] { Form("db_a", "新標題", ("9", "z")), Form("DB_B", "全新", ("1", "1")) },
            overwriteExisting: false);
        Assert.Equal(1, skipped.SkippedExistingProblems);
        Assert.Equal(1, skipped.CreatedProblems);
        Assert.Equal(0, skipped.UpdatedProblems);

        var a = await Read("DB_A");
        Assert.Equal("原標題", a.title);
        Assert.Equal(2, a.cases);           // 略過的題目測資不可被刪除
        Assert.Equal(1, (await Read("DB_B")).cases);
    }

    [Fact]
    public async Task Overwrite_true_replaces_fields_and_test_cases()
    {
        using var svc = new ProblemImportService();
        await svc.ImportProblemFormsAsync(new[] { Form("DB_C", "舊", ("1", "a"), ("2", "b"), ("3", "c")) });
        var res = await svc.ImportProblemFormsAsync(new[] { Form("DB_C", "新", ("9", "z")) });
        Assert.Equal(1, res.UpdatedProblems);
        Assert.Equal(0, res.CreatedProblems);
        var c = await Read("DB_C");
        Assert.Equal("新", c.title);
        Assert.Equal(1, c.cases);
    }

    [Fact]
    public async Task Duplicate_codes_in_one_batch_keep_only_the_first()
    {
        using var svc = new ProblemImportService();
        var res = await svc.ImportProblemFormsAsync(new[]
        {
            Form("DB_D", "第一", ("1", "a")), Form("db_d", "第二", ("2", "b"), ("3", "c"))
        });
        Assert.Equal(1, res.ImportedProblems);
        var d = await Read("DB_D");
        Assert.Equal("第一", d.title);
        Assert.Equal(1, d.cases);
    }

    [Fact]
    public async Task Difficulty_is_clamped_and_cancelled_import_reports_cancelled()
    {
        using var svc = new ProblemImportService();
        var f = Form("DB_E", "t", ("1", "1"));
        f.Difficulty = 99;
        await svc.ImportProblemFormsAsync(new[] { f });
        await using (var db = new ExamDbContext())
        {
            Assert.Equal(3, (await db.Problems.SingleAsync(p => p.ProblemCode == "DB_E")).Difficulty);
        }

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var res = await svc.ImportProblemFormsAsync(new[] { Form("DB_F", "t", ("1", "1")) }, cancellationToken: cts.Token);
        Assert.True(res.Cancelled);
        await using var db2 = new ExamDbContext();
        Assert.False(await db2.Problems.AnyAsync(p => p.ProblemCode == "DB_F"));
    }

    [Fact]
    public async Task ImportSpreadsheetRows_aborts_when_validation_fails()
    {
        using var svc = new ProblemImportService();
        var bad = new ProblemImportSpreadsheetRow { ProblemCode = "DB_G", ExamType = "TQC", Difficulty = 1 };
        var res = await svc.ImportSpreadsheetRowsAsync(new[] { bad });
        Assert.NotEmpty(res.Issues);
        Assert.Equal(0, res.ImportedProblems);
        await using var db = new ExamDbContext();
        Assert.False(await db.Problems.AnyAsync(p => p.ProblemCode == "DB_G"));
    }
}

public class SkillsContestCsvTests
{
    private static string CsvPath => Path.Combine(TestEnvironment.RepoRoot(), "Skills-Contest-problem-list", "Skills-Contest-problems.csv");

    [Fact]
    public async Task Every_row_parses_with_zero_validation_errors()
    {
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(CsvPath);
        Assert.True(preview.RowCount > 100);
        Assert.Empty(preview.Issues);
        Assert.Equal(preview.RowCount, preview.ValidRowCount);

        var forms = svc.BuildProblemForms(preview.Rows);
        Assert.Equal(preview.Rows.Select(r => r.ProblemCode.ToUpperInvariant()).Distinct().Count(), forms.Count);
        Assert.All(forms, f => Assert.NotEmpty(f.TestCases));
        Assert.All(forms, f => Assert.Contains(f.SolutionLanguage, EditorLanguages.All));
    }

    private static async Task<List<string>> Verify(string language, string exe, string file)
    {
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(CsvPath);
        var forms = svc.BuildProblemForms(preview.Rows)
            .Where(f => f.SolutionLanguage == language).ToList();
        var judge = new CodeJudgeService();
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        using var gate = new SemaphoreSlim(6);
        var tasks = new List<Task>();
        foreach (var form in forms)
        {
            if (string.IsNullOrWhiteSpace(form.SolutionCode))
            {
                failures.Add($"{form.ProblemCode}: 沒有解法程式碼");
                continue;
            }
            foreach (var tc in form.TestCases)
            {
                var f = form; var t = tc;
                tasks.Add(Task.Run(async () =>
                {
                    await gate.WaitAsync();
                    try
                    {
                        var actual = await RuntimeProbe.RunScriptAsync(exe, file, f.SolutionCode, t.Input);
                        if (!judge.CompareOutput(actual, t.ExpectedOutput))
                        {
                            failures.Add($"{f.ProblemCode}#{t.OrderIndex}: 預期 [{t.ExpectedOutput}] 實際 [{actual.Trim()}]");
                        }
                    }
                    finally { gate.Release(); }
                }));
            }
        }
        await Task.WhenAll(tasks);
        return failures.OrderBy(x => x).ToList();
    }

    [Fact]
    public async Task Blank_lines_inside_quoted_fields_are_preserved()
    {
        var path = Path.Combine(Path.GetTempPath(), "B3Tests", Guid.NewGuid().ToString("N") + ".csv");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "ProblemCode,ExamType,Title,Description,Difficulty,Status,SolutionLanguage,SolutionCode,OrderIndex,IsExample,TestInput,ExpectedOutput\nB1,TQC,t,d,1,Draft,Python,,1,True,i,\"a\n\nb\"\n");
        try
        {
            using var svc = new ProblemImportService();
            var preview = await svc.PreviewSpreadsheetAsync(path);
            Assert.Equal("a\n\nb", preview.Rows[0].ExpectedOutput.Replace("\r\n", "\n"));
        }
        finally { File.Delete(path); }
    }

    [RuntimeFact("python")]
    public async Task Python_solutions_produce_expected_output()
    {
        var failures = await Verify("Python", "python", "main.py");
        Assert.True(failures.Count == 0, $"{failures.Count} 個解法輸出不符：\n" + string.Join("\n", failures.Take(30)));
    }

    [RuntimeFact("node")]
    public async Task JavaScript_solutions_produce_expected_output()
    {
        var failures = await Verify("JavaScript", "node", "main.js");
        Assert.True(failures.Count == 0, "解法輸出不符：\n" + string.Join("\n", failures.Take(30)));
    }
}

/// <summary>EZCS 原創題庫：每個 CSV 都要能通過匯入驗證，且 Python 解法能重現全部期望輸出</summary>
public class OriginalBankCsvTests
{
    public static IEnumerable<object[]> Banks() => new[]
    {
        new object[] { "EZCS-Original-Python-problem-list", "EZCS-Original-Python-problems.csv", "EZPY" },
        new object[] { "EZCS-Original-Algorithms-problem-list", "EZCS-Original-Algorithms-problems.csv", "EZAL" },
        new object[] { "EZCS-Original-DataStructures-problem-list", "EZCS-Original-DataStructures-problems.csv", "EZDS" },
        new object[] { "EZCS-Original-StringsMath-problem-list", "EZCS-Original-StringsMath-problems.csv", "EZSM" },
    };

    private static string Csv(string folder, string file) => Path.Combine(TestEnvironment.RepoRoot(), folder, file);

    [Theory]
    [MemberData(nameof(Banks))]
    public async Task Csv_parses_with_zero_validation_errors_and_has_50_problems(string folder, string file, string prefix)
    {
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Csv(folder, file));
        Assert.Empty(preview.Issues);
        Assert.Equal(preview.RowCount, preview.ValidRowCount);
        var forms = svc.BuildProblemForms(preview.Rows);
        Assert.Equal(50, forms.Count);
        Assert.All(forms, f => Assert.StartsWith(prefix, f.ProblemCode));
        Assert.All(forms, f => Assert.InRange(f.TestCases.Count, 4, 6));
        Assert.All(forms, f => Assert.Equal("Python", f.SolutionLanguage));
    }

    [RuntimeTheory("python")]
    [MemberData(nameof(Banks))]
    public async Task Python_solutions_reproduce_expected_output(string folder, string file, string prefix)
    {
        using var svc = new ProblemImportService();
        var preview = await svc.PreviewSpreadsheetAsync(Csv(folder, file));
        var forms = svc.BuildProblemForms(preview.Rows);
        var judge = new CodeJudgeService();
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        using var gate = new SemaphoreSlim(4);
        var tasks = forms.SelectMany(f => f.TestCases.Select(t => Task.Run(async () =>
        {
            await gate.WaitAsync();
            try
            {
                var actual = await RuntimeProbe.RunScriptAsync("python", "main.py", f.SolutionCode, t.Input);
                if (!judge.CompareOutput(actual, t.ExpectedOutput))
                {
                    failures.Add($"{f.ProblemCode}#{t.OrderIndex}");
                }
            }
            finally { gate.Release(); }
        })));
        await Task.WhenAll(tasks);
        Assert.True(failures.IsEmpty, "解法輸出不符：" + string.Join(", ", failures.OrderBy(x => x).Take(30)));
    }
}
