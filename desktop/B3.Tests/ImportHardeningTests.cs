using System.IO.Compression;
using System.Text;
using B3.Data;
using B3.Models;
using B3.Services;
using Microsoft.EntityFrameworkCore;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace B3.Tests;

/// <summary>匯入檔案的編碼、空白保留、活頁簿儲存格與惡意 / 損毀檔案</summary>
public sealed class ImportFileHardeningTests : IDisposable
{
    private const string Header = "ProblemCode,ExamType,Title,Description,Difficulty,Status,SolutionLanguage,SolutionCode,OrderIndex,IsExample,TestInput,ExpectedOutput";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "B3Tests", "harden", Guid.NewGuid().ToString("N"));
    private readonly ProblemImportService _svc = new();

    public ImportFileHardeningTests()
    {
        Directory.CreateDirectory(_dir);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public void Dispose()
    {
        _svc.Dispose();
        try { Directory.Delete(_dir, true); } catch { }
    }

    private string Write(string name, byte[] content)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    private async Task<ProblemImportSpreadsheetRow> SingleRow(string path)
    {
        var preview = await _svc.PreviewSpreadsheetAsync(path);
        var row = Assert.Single(preview.Rows);
        Assert.True(row.IsValid, row.ValidationMessage);
        return row;
    }

    // ---------- CSV ----------

    [Theory]
    [InlineData("big5")]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    [InlineData("utf-16BE")]
    [InlineData("utf-32")]
    public async Task Chinese_text_survives_common_excel_encodings(string encodingName)
    {
        var encoding = Encoding.GetEncoding(encodingName);
        var csv = Header + "\r\nE1,TQC,成績計算,請輸入許功蓋的成績,1,Draft,Python,,1,True,許功蓋,及格\r\n";
        var row = await SingleRow(Write("e.csv", encoding.GetPreamble().Concat(encoding.GetBytes(csv)).ToArray()));
        Assert.Equal("成績計算", row.Title);
        Assert.Equal("請輸入許功蓋的成績", row.Description);
        Assert.Equal("許功蓋", row.TestInput);
        Assert.Equal("及格", row.ExpectedOutput);
    }

    [Fact]
    public async Task Undecodable_or_binary_csv_is_refused_with_a_readable_message()
    {
        var noBom = new UnicodeEncoding(false, false).GetBytes(Header + "\nE1,TQC,t,d,1,Draft,Python,,1,True,i,o\n");
        foreach (var content in new[] { noBom, new byte[] { 0x41, 0xFF, 0xFF, 0x0A, 0x80, 0x0A } })
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.PreviewSpreadsheetAsync(Write("bad.csv", content)));
            Assert.Contains("UTF-8", ex.Message);
        }
    }

    [Fact]
    public async Task Leading_blank_line_and_spaces_of_test_input_are_preserved()
    {
        // CPE042 的第一行是空字串 (答案 Yes)；去掉空白行會讓正確解法少輸出一行而判錯
        var csv = Header + "\nW1,TQC,t,d,1,Draft,Python,,1,True,\"\r\n  a  b \r\nEND\r\n\",\"\n  *\n ***\n\"\n";
        var path = Write("w.csv", Encoding.UTF8.GetBytes(csv));
        Assert.Empty(_svc.ValidateSpreadsheetRows(new[] { await SingleRow(path) }).Issues);
        var rows = (await _svc.PreviewSpreadsheetAsync(path)).Rows;
        _svc.NormalizeRow(rows[0], 0);
        var test = Assert.Single(Assert.Single(_svc.BuildProblemForms(rows)).TestCases);
        Assert.Equal("\n  a  b \nEND", test.Input);
        Assert.Equal("  *\n ***", test.ExpectedOutput);
    }

    [Theory]
    [InlineData("No", false)]
    [InlineData("N", false)]
    [InlineData("FALSE", false)]
    [InlineData("0", false)]
    [InlineData("否", false)]
    [InlineData("YES", true)]
    [InlineData("", true)]
    public async Task IsExample_is_case_insensitive(string value, bool expected)
    {
        var csv = Header + $"\nB1,TQC,t,d,1,Draft,Python,,1,{value},i,o\n";
        Assert.Equal(expected, (await SingleRow(Write("b.csv", Encoding.UTF8.GetBytes(csv)))).IsExample);
    }

    [Fact]
    public void Random_records_round_trip_through_the_csv_reader()
    {
        var random = new Random(20261223);
        const string alphabet = "ab,\"\r\n 中\t'=";
        for (var n = 0; n < 2000; n++)
        {
            var records = Enumerable.Range(0, random.Next(1, 5))
                .Select(_ => Enumerable.Range(0, random.Next(1, 5))
                    .Select(_ => new string(Enumerable.Range(0, random.Next(0, 9)).Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray()))
                    .ToArray())
                .ToList();
            var text = string.Join(random.Next(2) == 0 ? "\n" : "\r\n",
                records.Select(r => string.Join(",", r.Select(f => "\"" + f.Replace("\"", "\"\"") + "\""))));
            Assert.Equal(records, ProblemImportServiceAccess.ReadCsv(text));
        }
    }

    [Fact]
    public async Task Random_bytes_as_csv_never_crash_with_an_unexpected_exception()
    {
        var random = new Random(7);
        var valid = Encoding.UTF8.GetBytes(Header + "\nF1,TQC,標題,\"說明\n第二行\",1,Draft,Python,\"print(\"\"x\"\")\",1,True,1 2,3\n");
        for (var n = 0; n < 300; n++)
        {
            var content = n % 2 == 0 ? Mutate(valid, random) : Enumerable.Range(0, random.Next(0, 400)).Select(_ => (byte)random.Next(256)).ToArray();
            var path = Write("fuzz.csv", content);
            try { await _svc.PreviewSpreadsheetAsync(path); }
            catch (InvalidOperationException) { }
        }
    }

    // ---------- XLS / XLSX ----------

    private static byte[] Workbook(bool xlsx, Action<IRow> fill)
    {
        IWorkbook book = xlsx ? new XSSFWorkbook() : new HSSFWorkbook();
        var sheet = book.CreateSheet("題庫");
        var header = sheet.CreateRow(0);
        var names = Header.Split(',');
        for (var i = 0; i < names.Length; i++) { header.CreateCell(i).SetCellValue(names[i]); }
        var row = sheet.CreateRow(1);
        var values = new[] { "X1", "TQC", "標題", "說明", "1", "Draft", "Python", "", "1", "True", "in", "out" };
        for (var i = 0; i < values.Length; i++) { row.CreateCell(i).SetCellValue(values[i]); }
        fill(row);
        using var stream = new MemoryStream();
        book.Write(stream, true);
        book.Close();
        return stream.ToArray();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Formula_and_numeric_cells_use_the_displayed_value(bool xlsx)
    {
        async Task<string> Expected(Action<IRow> fill) =>
            (await _svc.PreviewSpreadsheetAsync(Write(xlsx ? "f.xlsx" : "f.xls", Workbook(xlsx, fill)))).Rows.Single().ExpectedOutput;

        void Formula(IRow row, string formula, bool evaluate = true)
        {
            row.CreateCell(11).SetCellFormula(formula);
            if (evaluate) { row.Sheet.Workbook.GetCreationHelper().CreateFormulaEvaluator().EvaluateFormulaCell(row.GetCell(11)); }
        }

        Assert.Equal("5", await Expected(r => Formula(r, "2+3")));
        Assert.Equal("ab", await Expected(r => Formula(r, "\"a\"&\"b\"")));
        Assert.Equal("True", await Expected(r => Formula(r, "1=1")));
        Assert.Equal("", await Expected(r => Formula(r, "1/0")));                       // 錯誤值視為空白，由驗證擋下
        Assert.Equal("1000000000000000", await Expected(r => r.CreateCell(11).SetCellValue(1e15)));
        Assert.Equal("-120000000000000000000", await Expected(r => r.CreateCell(11).SetCellValue(-1.2e20)));
        Assert.Equal("0.00001", await Expected(r => r.CreateCell(11).SetCellValue(0.00001)));
        Assert.Equal("3.14", await Expected(r => r.CreateCell(11).SetCellValue(3.14)));
        Assert.Equal("1000000000000000", await Expected(r => Formula(r, "10^15")));
        if (xlsx)
        {
            // 由程式產生、從未計算過的公式沒有快取值，不可當成 0 匯入
            Assert.Equal("", await Expected(r => Formula(r, "2+3", evaluate: false)));
        }
    }

    [Theory]
    [InlineData(".xlsx")]
    [InlineData(".xls")]
    public async Task Corrupt_workbooks_fail_with_a_readable_message(string extension)
    {
        var valid = Workbook(extension == ".xlsx", _ => { });
        var samples = new[]
        {
            Array.Empty<byte>(),
            Encoding.UTF8.GetBytes(Header),
            valid[..(valid.Length / 2)],
            valid[..600],
            Workbook(extension != ".xlsx", _ => { }),                                   // 副檔名與實際格式不符
        };
        foreach (var sample in samples)
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.PreviewSpreadsheetAsync(Write("c" + extension, sample)));
            Assert.Contains("活頁簿", ex.Message);
        }
    }

    [Theory]
    [InlineData(".xlsx")]
    [InlineData(".xls")]
    public async Task Mutated_workbooks_never_crash_with_an_unexpected_exception(string extension)
    {
        var random = new Random(11);
        var valid = Workbook(extension == ".xlsx", _ => { });
        for (var n = 0; n < 60; n++)
        {
            var path = Write("m" + extension, Mutate(valid, random));
            try { await _svc.PreviewSpreadsheetAsync(path); }
            catch (InvalidOperationException) { }
        }
    }

    [Fact]
    public async Task Xls_whose_stream_is_shorter_than_declared_is_refused_instead_of_hanging()
    {
        // 小於 4096 位元組的串流放在 mini FAT (標頭 0x3C 是它的起始磁區)；目錄項目 0x74 是起始區塊、0x78 是大小。
        // 把區塊鏈截短成 11 塊後，NPOI 讀完剩餘區塊仍等不到宣告的長度，會無限迴圈
        var content = Workbook(false, _ => { });
        var entry = content.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Workbook\0"));
        Assert.InRange(BitConverter.ToInt32(content, entry + 0x78), 1000, 4095);
        var miniFat = (BitConverter.ToInt32(content, 0x3C) + 1) * 512;
        var firstBlock = BitConverter.ToInt32(content, entry + 0x74);
        BitConverter.GetBytes(-2).CopyTo(content, miniFat + (firstBlock + 10) * 4);
        var path = Write("short.xls", content);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.PreviewSpreadsheetAsync(path).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Contains("活頁簿", ex.Message);
    }

    [Fact]
    public async Task Zip_bomb_xlsx_is_refused_before_it_is_expanded()
    {
        var path = Write("bomb.xlsx", Workbook(true, _ => { }));
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
        {
            using var stream = zip.CreateEntry("xl/media/pad.bin", CompressionLevel.Fastest).Open();
            var block = new byte[1 << 20];
            for (var i = 0; i < 101; i++) { stream.Write(block); }
        }
        Assert.True(new FileInfo(path).Length < 5 * 1024 * 1024);
        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => _svc.PreviewSpreadsheetAsync(path));
        Assert.Contains("解壓縮", ex.Message);
    }

    [Fact]
    public async Task Stray_cell_far_to_the_right_does_not_affect_the_row()
    {
        var row = await SingleRow(Write("wide.xlsx", Workbook(true, r => r.CreateCell(16383).SetCellValue("x"))));
        Assert.Equal("in", row.TestInput);
    }

    private static byte[] Mutate(byte[] source, Random random)
    {
        var copy = source.ToList();
        for (var i = random.Next(1, 8); i > 0; i--)
        {
            var at = random.Next(copy.Count);
            switch (random.Next(3))
            {
                case 0: copy[at] = (byte)random.Next(256); break;
                case 1: copy.RemoveRange(at, Math.Min(random.Next(1, 40), copy.Count - at)); break;
                default: copy.Insert(at, (byte)random.Next(256)); break;
            }
            if (copy.Count == 0) { break; }
        }
        return copy.ToArray();
    }
}

internal static class ProblemImportServiceAccess
{
    public static List<string[]> ReadCsv(string text) =>
        ((IEnumerable<string[]>)typeof(ProblemImportService)
            .GetMethod("ReadCsvRecords", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, new object[] { text })!).ToList();
}

/// <summary>寫入資料庫的一致性：取消、寫入失敗、重複儲存、題目代碼大小寫</summary>
[Collection("Database")]
public class ImportConsistencyTests
{
    private static ProblemImportFormModel Form(string code, string version, string examType = "TQC") => new()
    {
        ProblemCode = code, ExamType = examType, Title = version, Description = "d", Difficulty = 1,
        Status = "Draft", SolutionLanguage = "Python", SolutionCode = version,
        TestCases = Enumerable.Range(1, 3).Select(i => new ProblemImportTestCaseModel
            { OrderIndex = i, Input = $"{i}", ExpectedOutput = version, IsExample = i == 1 }).ToList()
    };

    private static List<ProblemImportFormModel> Forms(string prefix, string version, int count) =>
        Enumerable.Range(0, count).Select(i => Form($"{prefix}{i:D4}", version)).ToList();

    private static async Task<List<Problem>> Load(string prefix)
    {
        await using var db = new ExamDbContext();
        return await db.Problems.AsNoTracking().Include(p => p.TestCases).Where(p => p.ProblemCode.StartsWith(prefix)).ToListAsync();
    }

    /// <summary>同步回報進度 (Progress&lt;T&gt; 會延後到執行緒集區，取消時間點不固定)</summary>
    private sealed class SyncProgress(Action<ImportProgressInfo> action) : IProgress<ImportProgressInfo>
    {
        public void Report(ImportProgressInfo value) => action(value);
    }

    [Fact]
    public async Task Cancel_between_batches_keeps_only_whole_committed_batches()
    {
        using var svc = new ProblemImportService();
        using var cts = new CancellationTokenSource();
        var result = await svc.ImportProblemFormsAsync(Forms("CNA", "v1", 170),
            new SyncProgress(info => { if (info.Completed >= 100) { cts.Cancel(); } }), cts.Token);
        Assert.True(result.Cancelled);
        Assert.Equal(100, result.ImportedProblems);
        var stored = await Load("CNA");
        Assert.Equal(100, stored.Count);
        Assert.All(stored, p => Assert.Equal(3, p.TestCases.Count));
    }

    [Fact]
    public async Task Cancel_at_any_moment_while_overwriting_never_mixes_old_and_new_data()
    {
        using var svc = new ProblemImportService();
        await svc.ImportProblemFormsAsync(Forms("CNB", "v0", 150));
        var cancelled = 0;
        for (var round = 1; round <= 12; round++)
        {
            using var cts = new CancellationTokenSource();
            var delay = round * 2;
            var result = await svc.ImportProblemFormsAsync(Forms("CNB", $"v{round}", 150),
                new SyncProgress(info => { if (info.Completed == 0) { cts.CancelAfter(delay); } }), cts.Token);
            cancelled += result.Cancelled ? 1 : 0;

            var stored = await Load("CNB");
            Assert.Equal(150, stored.Count);
            Assert.Equal(result.ImportedProblems, stored.Count(p => p.Title == $"v{round}"));
            Assert.All(stored, p =>
            {
                Assert.Equal(3, p.TestCases.Count);
                Assert.All(p.TestCases, t => Assert.Equal(p.Title, t.ExpectedOutput));
            });
        }
        Assert.True(cancelled > 0, "沒有任何一輪真的在途中取消");
    }

    [Fact]
    public async Task Import_cancelled_before_it_starts_does_not_add_an_empty_category()
    {
        using var svc = new ProblemImportService();
        var result = await svc.ImportProblemFormsAsync(new[] { Form("CNC1", "v1", "取消的考試") }, cancellationToken: new CancellationToken(true));
        Assert.True(result.Cancelled);
        await using var catalog = new ExamCatalogDbContext();
        Assert.False(await catalog.ExamCategories.AnyAsync(c => c.ExamType == "取消的考試"));
    }

    [Theory]
    [InlineData("ｅｚ０１")]   // 全形小寫：SQLite 的 upper() 只處理 ASCII
    [InlineData("é01")]
    public async Task Non_ascii_problem_code_can_be_imported_twice(string code)
    {
        using var svc = new ProblemImportService();
        await svc.ImportProblemFormsAsync(new[] { Form(code, "v1") });
        var again = await svc.ImportProblemFormsAsync(new[] { Form(code, "v2") });
        Assert.Equal(1, again.UpdatedProblems);
        Assert.Equal("v2", Assert.Single(await Load(code)).Title);
        Assert.Equal(1, (await svc.ImportProblemFormsAsync(new[] { Form(code, "v3") }, overwriteExisting: false)).SkippedExistingProblems);
    }

    [Fact]
    public async Task Single_problem_can_be_saved_again_after_a_batch_import_replaced_it()
    {
        using var svc = new ProblemImportService();
        await svc.ImportSingleProblemAsync(Form("SGA1", "v1"));
        await svc.ImportProblemFormsAsync(new[] { Form("SGA1", "v2") });
        await svc.ImportSingleProblemAsync(Form("SGA1", "v3"));
        var stored = Assert.Single(await Load("SGA1"));
        Assert.Equal("v3", stored.Title);
        Assert.Equal(3, stored.TestCases.Count);
        Assert.All(stored.TestCases, t => Assert.Equal("v3", t.ExpectedOutput));
    }

    [Fact]
    public async Task Single_problem_with_different_letter_case_updates_the_existing_one()
    {
        using var svc = new ProblemImportService();
        await svc.ImportSingleProblemAsync(Form("SGB1", "v1"));
        await svc.ImportSingleProblemAsync(Form("sgb1", "v2"));
        await using var db = new ExamDbContext();
        Assert.Equal("v2", (await db.Problems.SingleAsync(p => p.ProblemCode.ToUpper() == "SGB1")).Title);
    }

    [Fact]
    public async Task Failed_single_save_rolls_back_and_the_service_stays_usable()
    {
        using var svc = new ProblemImportService();
        await svc.ImportSingleProblemAsync(Form("SGC1", "v1"));
        await using var db = new ExamDbContext();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER fail_sgc BEFORE INSERT ON TestCases WHEN NEW.ExpectedOutput = 'boom' BEGIN SELECT RAISE(ABORT, 'boom'); END");
        try
        {
            await Assert.ThrowsAnyAsync<Exception>(() => svc.ImportSingleProblemAsync(Form("SGC1", "boom")));
        }
        finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_sgc"); }

        var stored = Assert.Single(await Load("SGC1"));
        Assert.Equal("v1", stored.Title);
        Assert.Equal(3, stored.TestCases.Count);
        await svc.ImportSingleProblemAsync(Form("SGC1", "v2"));
        Assert.Equal("v2", Assert.Single(await Load("SGC1")).Title);
    }
}
