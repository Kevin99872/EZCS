using System.Text;
using B3.Data;
using B3.Services;
using Microsoft.EntityFrameworkCore;

namespace B3.Tests;

/// <summary>14 個題庫 CSV 都經由真正的匯入服務寫入暫存資料庫，內容、筆數與重複匯入結果都要正確</summary>
[Collection("Database")]
public class BankImportTests
{
    /// <summary>題庫名稱、題數、測資數</summary>
    public static TheoryData<string, int, int> Banks => new()
    {
        { "APCS-concept", 57, 57 },
        { "APCS-implementation", 52, 114 },
        { "CPE", 500, 982 },
        { "EZCS-Original-Algorithms", 50, 248 },
        { "EZCS-Original-DataStructures", 50, 251 },
        { "EZCS-Original-Python", 50, 248 },
        { "EZCS-Original-StringsMath", 50, 255 },
        { "ICPC", 105, 824 },
        { "Skills-Contest", 114, 409 },
        { "SWD-B", 20, 50 },
        { "SWD-C", 55, 141 },
        { "TQC", 90, 123 },
        { "TQC-CSharp", 60, 120 },
        { "TQC-Java", 54, 120 },
    };

    private static string Csv(string bank) => Path.Combine(TestEnvironment.RepoRoot(), $"{bank}-problem-list", $"{bank}-problems.csv");

    /// <summary>與匯入服務無關的簡易 CSV 讀取器，作為比對基準</summary>
    private static List<string[]> ReadCsv(string path)
    {
        var text = File.ReadAllText(path, new UTF8Encoding(false, true)).TrimStart('\uFEFF').Replace("\r\n", "\n");
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted && c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
            else if (c == '"') { quoted = !quoted; }
            else if (!quoted && c is ',' or '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                if (c == '\n') { rows.Add(row.ToArray()); row.Clear(); }
            }
            else { field.Append(c); }
        }
        return rows;
    }

    private static async Task<List<string>> SnapshotAsync(IReadOnlyCollection<string> codes)
    {
        await using var db = new ExamDbContext();
        var problems = await db.Problems.AsNoTracking().Include(p => p.TestCases).Where(p => codes.Contains(p.ProblemCode)).ToListAsync();
        return problems.OrderBy(p => p.ProblemCode, StringComparer.Ordinal)
            .SelectMany(p => p.TestCases.OrderBy(t => t.OrderIndex).Select(t => string.Join('\u001f',
                p.ProblemId, p.ProblemCode, p.ExamType, p.Title, p.Description, p.Difficulty, p.Status, p.SolutionLanguage, p.SolutionCode,
                t.OrderIndex, t.IsExample, t.Input, t.ExpectedOutput)))
            .ToList();
    }

    [Theory]
    [MemberData(nameof(Banks))]
    public async Task Bank_imports_completely_and_reimport_is_idempotent(string bank, int problems, int cases)
    {
        var raw = ReadCsv(Csv(bank));
        var column = raw[0].Select((name, index) => (name, index)).ToDictionary(x => x.name, x => x.index);
        var source = raw.Skip(1).ToList();
        Assert.Equal(cases, source.Count);
        var codes = source.Select(r => r[column["ProblemCode"]]).Distinct().ToList();
        Assert.Equal(problems, codes.Count);

        using var svc = new ProblemImportService();
        var result = await svc.ImportSpreadsheetAsync(Csv(bank));
        Assert.Empty(result.Issues);
        Assert.Equal((problems, cases), (result.CreatedProblems, result.ImportedTestCases));

        await using (var db = new ExamDbContext())
        {
            var stored = (await db.TestCases.AsNoTracking().Include(t => t.Problem).Where(t => codes.Contains(t.Problem!.ProblemCode)).ToListAsync())
                .ToDictionary(t => (t.Problem!.ProblemCode, t.OrderIndex));
            Assert.Equal(cases, stored.Count);
            foreach (var r in source)
            {
                string Value(string name) => r[column[name]];
                var test = stored[(Value("ProblemCode"), int.Parse(Value("OrderIndex")))];
                // 測試資料只去除結尾換行；期望輸出只去除結尾空白 (判題比較時本來就忽略)
                Assert.Equal(Value("TestInput").TrimEnd('\n'), test.Input);
                Assert.Equal(Value("ExpectedOutput").TrimEnd(), test.ExpectedOutput);
                Assert.Equal(bool.Parse(Value("IsExample")), test.IsExample);
                Assert.Equal(Value("Title").Trim(), test.Problem!.Title);
                Assert.Equal(Value("Description").Trim(), test.Problem.Description.Replace("\r\n", "\n"));
                Assert.Equal(Value("SolutionCode").Trim(), test.Problem.SolutionCode.Replace("\r\n", "\n").Trim());
                Assert.Equal(Value("SolutionLanguage"), test.Problem.SolutionLanguage);
                Assert.Equal(int.Parse(Value("Difficulty")), test.Problem.Difficulty);
            }
        }

        var before = await SnapshotAsync(codes);
        var overwritten = await svc.ImportSpreadsheetAsync(Csv(bank));
        Assert.Equal((0, problems, cases), (overwritten.CreatedProblems, overwritten.UpdatedProblems, overwritten.ImportedTestCases));
        Assert.Equal(before, await SnapshotAsync(codes));

        var forms = svc.BuildProblemForms((await svc.PreviewSpreadsheetAsync(Csv(bank))).Rows);
        var skipped = await svc.ImportProblemFormsAsync(forms, overwriteExisting: false);
        Assert.Equal((0, problems, 0), (skipped.ImportedProblems, skipped.SkippedExistingProblems, skipped.ImportedTestCases));
        Assert.Equal(before, await SnapshotAsync(codes));
    }

    /// <summary>TQC 題庫曾把原始檔結尾的三引號寫進每題最後一組期望輸出，正確答案也會被判錯</summary>
    [Fact]
    public void Test_data_contains_no_leftover_markup_from_the_source_files()
    {
        var leftovers = Banks.Select(row => (string)((object[])row)[0])
            .SelectMany(bank => ReadCsv(Csv(bank)).Skip(1))
            .Where(r => new[] { r[10], r[11] }.Any(cell => cell.Contains("'''") || cell.Contains("== 範例") || cell.Contains("範例輸出")))
            .Select(r => $"{r[0]}#{r[8]}");
        Assert.Empty(leftovers);
    }

    [Fact]
    public void Problem_codes_do_not_collide_between_banks_and_every_bank_is_listed()
    {
        var listed = Banks.Select(row => (string)((object[])row)[0]).ToList();
        var onDisk = Directory.GetDirectories(TestEnvironment.RepoRoot(), "*-problem-list")
            .Select(dir => Path.GetFileName(dir).Replace("-problem-list", string.Empty));
        Assert.Equal(onDisk.OrderBy(x => x, StringComparer.Ordinal), listed.OrderBy(x => x, StringComparer.Ordinal));

        var collisions = listed
            .SelectMany(bank => ReadCsv(Csv(bank)).Skip(1).Select(r => r[0].Trim().ToUpperInvariant()).Distinct().Select(code => (code, bank)))
            .GroupBy(x => x.code)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(x => x.bank))}");
        Assert.Empty(collisions);
    }
}
