using B3.Services;
using B3.ViewModels;

namespace B3.Tests;

public class CompareOutputTests
{
    private readonly CodeJudgeService _judge = new();

    [Theory]
    [InlineData("hello", "hello")]
    [InlineData("hello  \n", "hello")]
    [InlineData("hello\n\n\n", "hello\n")]
    [InlineData("a\r\nb\r\n", "a\nb")]
    [InlineData("a\rb", "a\nb")]
    [InlineData("1   2\t3", "1 2 3")]
    [InlineData("  lead and trail  ", "lead and trail")]
    [InlineData("a  \nb  \n", "a\nb")]
    [InlineData("", "")]
    [InlineData("\n\n  \n", "")]
    public void Equivalent_outputs_match(string actual, string expected) =>
        Assert.True(_judge.CompareOutput(actual, expected));

    [Theory]
    [InlineData("hello", "Hello")]            // 大小寫敏感
    [InlineData("a\nb", "a\n\nb")]            // 中間空行不可忽略
    [InlineData("a b", "ab")]                 // 空白不可全部移除
    [InlineData("1", "2")]
    [InlineData("a", "")]
    [InlineData("\n a", "a")]                 // 開頭空行有意義
    public void Different_outputs_do_not_match(string actual, string expected) =>
        Assert.False(_judge.CompareOutput(actual, expected));

    [Fact]
    public void Null_like_empty_input_is_handled()
    {
        Assert.True(_judge.CompareOutput(string.Empty, string.Empty));
        Assert.False(_judge.CompareOutput(string.Empty, "x"));
    }
}

public class EditorLanguagesTests
{
    public static IEnumerable<object[]> AllLanguages => EditorLanguages.All.Select(l => new object[] { l });

    [Fact]
    public void All_has_ten_unique_languages() =>
        Assert.Equal(EditorLanguages.All.Length, EditorLanguages.All.Distinct().Count());

    [Theory, MemberData(nameof(AllLanguages))]
    public void Every_language_has_filename_template_and_roundtrips(string language)
    {
        var file = EditorLanguages.SourceFileName(language);
        Assert.False(string.IsNullOrWhiteSpace(file));
        Assert.False(string.IsNullOrWhiteSpace(EditorLanguages.Template(language)));
        Assert.Equal(language, EditorLanguages.FromFileName(file));
        Assert.Equal(language, EditorLanguages.Normalize(language));
    }

    [Fact]
    public void Source_file_names_are_distinct() =>
        Assert.Equal(EditorLanguages.All.Length, EditorLanguages.All.Select(EditorLanguages.SourceFileName).Distinct().Count());

    [Theory]
    [InlineData("py", "Python")] [InlineData("PYTHON3", "Python")] [InlineData(" cs ", "C#")]
    [InlineData("csharp", "C#")] [InlineData("cpp", "C++")] [InlineData("js", "JavaScript")]
    [InlineData("node.js", "JavaScript")] [InlineData("golang", "Go")] [InlineData("rs", "Rust")]
    [InlineData("rb", "Ruby")] [InlineData("php", "PHP")] [InlineData("c", "C")] [InlineData("java", "Java")]
    public void Normalize_resolves_aliases(string alias, string expected) =>
        Assert.Equal(expected, EditorLanguages.Normalize(alias));

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("   ")] [InlineData("cobol")]
    public void Normalize_returns_null_for_unknown(string? value) =>
        Assert.Null(EditorLanguages.Normalize(value));

    [Theory]
    [InlineData("a.py", "Python")] [InlineData("A.CPP", "C++")] [InlineData("x.cc", "C++")] [InlineData("x.h", "C")]
    [InlineData("x.mjs", "JavaScript")] [InlineData("Program.cs", "C#")]
    public void FromFileName_maps_extensions(string file, string expected) =>
        Assert.Equal(expected, EditorLanguages.FromFileName(file));

    [Theory]
    [InlineData("readme.txt")] [InlineData("noext")] [InlineData("")] [InlineData(null)]
    public void FromFileName_returns_null_for_non_code(string? file) =>
        Assert.Null(EditorLanguages.FromFileName(file));

    [Theory, MemberData(nameof(AllLanguages))]
    public async Task ExecuteAsync_supports_every_listed_language(string language)
    {
        using var judge = new CodeJudgeService();
        // 以空程式碼執行：結果可能是編譯錯誤或找不到執行環境，但絕不能是「不支援的語言」
        var result = await judge.ExecuteAsync(language, string.Empty, string.Empty);
        Assert.NotEqual("不支援的語言", result);
    }

    [Fact]
    public async Task ExecuteAsync_rejects_unknown_language()
    {
        using var judge = new CodeJudgeService();
        Assert.Equal("不支援的語言", await judge.ExecuteAsync("Cobol", "x", ""));
    }
}

public class CodeSyntaxTokenizerTests
{
    private static readonly Dictionary<string, string> Samples = new()
    {
        ["Python"] = "# c\ndef f(x):\n    return \"s\" + str(1)\n",
        ["C#"] = "// c\nclass A { static void Main() { var s = \"x\"; int n = 1; } }",
        ["C++"] = "#include <iostream>\nint main() { return 0; } // c",
        ["Java"] = "public class Main { public static void main(String[] a) { int n = 1; } }",
        ["C"] = "#include <stdio.h>\nint main(void) { printf(\"hi\"); return 0; }",
        ["JavaScript"] = "const x = 1; function f() { return 'a'; } // c",
        ["Go"] = "package main\nfunc main() { x := 1 }",
        ["Rust"] = "fn main() { let x: i32 = 1; println!(\"hi\"); }",
        ["Ruby"] = "def f\n  puts 'a'\nend # c",
        ["PHP"] = "<?php\n$x = 1; echo \"a\"; // c",
    };

    [Fact]
    public void Samples_cover_every_language() =>
        Assert.Equal(EditorLanguages.All.OrderBy(x => x), Samples.Keys.OrderBy(x => x));

    [Theory]
    [MemberData(nameof(Langs))]
    public void Tokenize_produces_valid_tokens(string language)
    {
        var text = Samples[language];
        var tokens = CodeSyntaxTokenizer.Tokenize(text, language);
        Assert.NotEmpty(tokens);
        foreach (var t in tokens)
        {
            Assert.True(t.Start >= 0 && t.Length > 0 && t.End <= text.Length, $"token {t} 超出範圍");
        }
    }

    public static IEnumerable<object[]> Langs => EditorLanguages.All.Select(l => new object[] { l });

    [Theory]
    [InlineData("Python")] [InlineData("C++")] [InlineData("Ruby")]
    public void Tokenize_handles_empty_and_unterminated_input(string language)
    {
        Assert.Empty(CodeSyntaxTokenizer.Tokenize(string.Empty, language));
        var ex = Record.Exception(() => CodeSyntaxTokenizer.Tokenize("\"unterminated /* ''' \n", language));
        Assert.Null(ex);
    }

    [Fact]
    public void Tokenize_unknown_or_null_language_does_not_throw()
    {
        Assert.Null(Record.Exception(() => CodeSyntaxTokenizer.Tokenize("abc 123", null)));
        Assert.Null(Record.Exception(() => CodeSyntaxTokenizer.Tokenize("abc 123", "Cobol")));
    }
}
