using System.Diagnostics;
using System.Reflection;
using System.Text;
using B3.Services;

namespace B3.Tests;

/// <summary>ReadCsvRecords (internal) 的邊界案例；以反射呼叫，避免改動應用程式的組件可見性。</summary>
public class CsvReaderEdgeCaseTests
{
    private static List<string[]> Read(string text)
    {
        var m = typeof(ProblemImportService).GetMethod("ReadCsvRecords", BindingFlags.NonPublic | BindingFlags.Static)!;
        try
        {
            return ((IEnumerable<string[]>)m.Invoke(null, new object[] { text })!).ToList();
        }
        catch (TargetInvocationException e) when (e.InnerException != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }

    [Theory]
    [InlineData("a,b\r\nc,d\r\n")]
    [InlineData("a,b\nc,d\n")]
    [InlineData("a,b\rc,d\r")]
    [InlineData("a,b\r\nc,d")]
    [InlineData("a,b\n\n\nc,d\n\n")]
    public void Line_endings_all_produce_two_records(string text)
    {
        var r = Read(text);
        Assert.Equal(2, r.Count);
        Assert.Equal(new[] { "a", "b" }, r[0]);
        Assert.Equal(new[] { "c", "d" }, r[1]);
    }

    [Fact]
    public void Crlf_is_one_break_not_two_blank_records()
    {
        Assert.Equal(3, Read("a\r\nb\r\nc\r\n").Count);
    }

    [Fact]
    public void Quote_in_middle_of_unquoted_field_is_literal()
    {
        var r = Assert.Single(Read("ab\"cd,e\"f\n"));
        Assert.Equal(new[] { "ab\"cd", "e\"f" }, r);
    }

    [Fact]
    public void Quoted_field_followed_by_junk_is_kept_without_crashing()
    {
        var r = Assert.Single(Read("\"ab\"cd,x\n"));
        Assert.Equal(2, r.Length);
        Assert.Equal("abcd", r[0]);
        Assert.Equal("x", r[1]);
    }

    [Fact]
    public void Escaped_quotes_and_embedded_separators_inside_quotes()
    {
        var r = Assert.Single(Read("\"a\"\"b\",\"c,d\",\"e\r\nf\"\n"));
        Assert.Equal(new[] { "a\"b", "c,d", "e\r\nf" }, r);
    }

    [Fact]
    public void Blank_lines_inside_quoted_field_are_preserved()
    {
        var r = Assert.Single(Read("\"a\n\n\nb\",z\n"));
        Assert.Equal("a\n\n\nb", r[0]);
    }

    [Fact]
    public void Empty_quoted_field_is_a_real_record_not_blank()
    {
        var r = Assert.Single(Read("\"\"\n"));
        Assert.Equal(new[] { "" }, r);
    }

    [Fact]
    public void Trailing_comma_yields_trailing_empty_field()
    {
        Assert.Equal(new[] { "a", "b", "" }, Assert.Single(Read("a,b,\n")));
        Assert.Equal(new[] { "a", "b", "" }, Assert.Single(Read("a,b,")));
        Assert.Equal(new[] { "", "" }, Assert.Single(Read(",\n")));
    }

    [Fact]
    public void Whitespace_only_line_is_a_record_but_empty_line_is_skipped()
    {
        var r = Read("a\n   \n\nb\n");
        Assert.Equal(3, r.Count);
        Assert.Equal("   ", r[1][0]);
    }

    [Fact]
    public void Empty_text_and_newline_only_text_yield_nothing()
    {
        Assert.Empty(Read(""));
        Assert.Empty(Read("\n"));
        Assert.Empty(Read("\r\n\r\n"));
    }

    [Fact]
    public void Header_only_yields_one_record()
    {
        Assert.Single(Read("A,B,C"));
        Assert.Single(Read("A,B,C\r\n"));
    }

    [Fact]
    public void Unterminated_quote_throws_with_line_number()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Read("a,b\nc,\"oops\nmore\n"));
        Assert.Contains("2", ex.Message);
        Assert.Contains("引號", ex.Message);
    }

    [Fact]
    public void Unterminated_quote_on_first_line_reports_line_one()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Read("\"abc"));
        Assert.Contains("1", ex.Message);
    }

    [Fact]
    public void Very_long_field_is_read_intact()
    {
        var big = new string('x', 5_000_000);
        var r = Assert.Single(Read($"\"{big}\",y\n"));
        Assert.Equal(5_000_000, r[0].Length);
        Assert.Equal("y", r[1]);
    }

    [Fact]
    public void Large_input_is_linear_time()
    {
        // ~30 MB：數十萬列，含引號與換行
        var sb = new StringBuilder(31_000_000);
        var row = "P001,TQC,標題,\"說明第一行\n第二行, \"\"q\"\"\",1,Active,Python,\"print(1)\",1,True,1 2,3\r\n";
        while (sb.Length < 30_000_000) sb.Append(row);
        var text = sb.ToString();
        var sw = Stopwatch.StartNew();
        var count = 0;
        var m = typeof(ProblemImportService).GetMethod("ReadCsvRecords", BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var rec in (IEnumerable<string[]>)m.Invoke(null, new object[] { text })!)
        {
            Assert.Equal(12, rec.Length);
            count++;
        }
        sw.Stop();
        Assert.True(count > 100_000);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20), $"耗時 {sw.Elapsed}");
    }

    [Fact]
    public async Task Bom_header_only_and_empty_files_through_preview()
    {
        var dir = Path.Combine(Path.GetTempPath(), "B3Tests", "csvedge", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            const string header = "ProblemCode,ExamType,Title,Description,Difficulty,Status,SolutionLanguage,SolutionCode,OrderIndex,IsExample,TestInput,ExpectedOutput";
            using var svc = new ProblemImportService();

            var empty = Path.Combine(dir, "empty.csv");
            File.WriteAllText(empty, "");
            Assert.Empty((await svc.PreviewSpreadsheetAsync(empty)).Rows);

            var headerOnly = Path.Combine(dir, "h.csv");
            File.WriteAllText(headerOnly, header, new UTF8Encoding(true));
            Assert.Empty((await svc.PreviewSpreadsheetAsync(headerOnly)).Rows);

            var bom = Path.Combine(dir, "bom.csv");
            File.WriteAllText(bom, "\uFEFF" + header + "\r\nB1,TQC,t,d,1,Draft,Python,,1,True,i,o\r\n", new UTF8Encoding(true));
            var p = await svc.PreviewSpreadsheetAsync(bom);
            var row = Assert.Single(p.Rows);
            Assert.Equal("B1", row.ProblemCode);
            Assert.True(row.IsValid, row.ValidationMessage);

            // 雙重 BOM (檔案內容本身含 U+FEFF) 仍可辨識標題
            var dbl = Path.Combine(dir, "dbl.csv");
            File.WriteAllText(dbl, "\uFEFF" + header + "\nB2,TQC,t,d,1,Draft,Python,,1,True,i,o\n", new UTF8Encoding(true));
            Assert.Equal("B2", Assert.Single((await svc.PreviewSpreadsheetAsync(dbl)).Rows).ProblemCode);
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public async Task Unterminated_quote_surfaces_from_preview()
    {
        var dir = Path.Combine(Path.GetTempPath(), "B3Tests", "csvedge", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var f = Path.Combine(dir, "bad.csv");
            File.WriteAllText(f, "A,B\n\"x,y\n");
            using var svc = new ProblemImportService();
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.PreviewSpreadsheetAsync(f));
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}
