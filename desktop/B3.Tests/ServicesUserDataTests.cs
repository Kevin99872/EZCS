using System.Net;
using B3.Data;
using B3.Models;
using B3.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B3.Tests;

/// <summary>資料管理 (匯出 / 備份 / 清除快取 / 重置進度) 與檢查更新</summary>
[Collection("Database")]
public sealed class ServicesUserDataTests : IDisposable
{
    private readonly string _dir = Directory.CreateDirectory(Path.Combine(TestEnvironment.DataDir, "userdata-" + Guid.NewGuid().ToString("N"))).FullName;
    private readonly int _problemId;

    public ServicesUserDataTests()
    {
        using var db = new ExamDbContext();
        var problem = new Problem
        {
            ProblemCode = "UD" + Guid.NewGuid().ToString("N")[..8], Title = "含,逗號\"引號\"", Description = "d", ExamType = "資料測試",
            Status = "Active", Difficulty = 1, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now
        };
        problem.Submissions.Add(new UserSubmission
        {
            UserCode = "print(1)\n\nprint(\"中文\")", IsCorrect = true, OutputResult = "1,2", SubmittedAt = new DateTime(2026, 1, 2, 3, 4, 5)
        });
        db.Problems.Add(problem);
        db.SaveChanges();
        _problemId = problem.ProblemId;
    }

    public void Dispose()
    {
        using var db = new ExamDbContext();
        db.UserSubmissions.Where(s => s.ProblemId == _problemId).ExecuteDelete();
        db.Problems.Where(p => p.ProblemId == _problemId).ExecuteDelete();
        try { Directory.Delete(_dir, true); } catch { /* 清理失敗不影響結果 */ }
    }

    [Fact]
    public async Task Export_writes_quoted_utf8_csv_and_replaces_an_existing_file()
    {
        var path = Path.Combine(_dir, "records.csv");
        File.WriteAllText(path, "old");
        var count = await UserDataService.ExportRecordsAsync(path);

        Assert.True(count >= 1);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(path).Take(3));
        var text = File.ReadAllText(path);
        Assert.StartsWith("SubmittedAt,ProblemCode,", text);
        Assert.Contains("\"2026-01-02 03:04:05\"", text);
        Assert.Contains("\"含,逗號\"\"引號\"\"\",\"1\",\"print(1)\n\nprint(\"\"中文\"\")\",\"1,2\"", text);
        Assert.Single(Directory.GetFiles(_dir));
    }

    [Fact]
    public async Task Backup_is_a_complete_database_that_can_be_opened()
    {
        var path = Path.Combine(_dir, "backup.db");
        await UserDataService.BackupDatabaseAsync(path);
        await UserDataService.BackupDatabaseAsync(path); // 第二次會取代既有檔案

        await using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        connection.Open();
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT (SELECT COUNT(*) FROM Problems WHERE ProblemId={_problemId}) + (SELECT COUNT(*) FROM UserSubmissions WHERE ProblemId={_problemId})";
        Assert.Equal(2L, command.ExecuteScalar());
        Assert.Single(Directory.GetFiles(_dir));
    }

    [Fact]
    public async Task Backup_onto_the_live_database_is_refused()
    {
        await Assert.ThrowsAsync<IOException>(() => UserDataService.BackupDatabaseAsync(UserDataService.DatabasePath));
        await using var db = new ExamDbContext();
        Assert.True(await db.Problems.AnyAsync(p => p.ProblemId == _problemId));
    }

    [Fact]
    public async Task Restore_brings_back_the_backup_and_keeps_a_copy_of_the_replaced_data()
    {
        var path = Path.Combine(_dir, "backup.db");
        await UserDataService.BackupDatabaseAsync(path);
        await using (var db = new ExamDbContext())
        {
            await db.UserSubmissions.Where(s => s.ProblemId == _problemId).ExecuteDeleteAsync();
            await db.Problems.Where(p => p.ProblemId == _problemId).ExecuteUpdateAsync(p => p.SetProperty(x => x.Title, "還原前"));
        }

        var safetyCopy = await UserDataService.RestoreDatabaseAsync(path);

        await using (var db = new ExamDbContext())
        {
            var restored = await db.Problems.Include(p => p.Submissions).SingleAsync(p => p.ProblemId == _problemId);
            Assert.Equal("含,逗號\"引號\"", restored.Title);
            Assert.Single(restored.Submissions);
            restored.Title = "還原後仍可寫入";
            await db.SaveChangesAsync();
        }

        await using (var connection = new SqliteConnection($"Data Source={safetyCopy};Mode=ReadOnly;Pooling=False"))
        {
            connection.Open();
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT Title FROM Problems WHERE ProblemId={_problemId}";
            Assert.Equal("還原前", command.ExecuteScalar());
        }
        File.Delete(safetyCopy);
    }

    [Fact]
    public async Task Restore_adds_columns_missing_from_an_old_backup()
    {
        var path = Path.Combine(_dir, "old.db");
        await UserDataService.BackupDatabaseAsync(path);
        await using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            connection.Open();
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE Problems DROP COLUMN SolutionCode; ALTER TABLE Problems DROP COLUMN SolutionLanguage;";
            command.ExecuteNonQuery();
        }

        File.Delete(await UserDataService.RestoreDatabaseAsync(path));
        await using var db = new ExamDbContext();
        Assert.Equal("Python", (await db.Problems.SingleAsync(p => p.ProblemId == _problemId)).SolutionLanguage);
    }

    [Theory]
    [InlineData("text")] [InlineData("other-db")] [InlineData("truncated")] [InlineData("missing")]
    public async Task Restore_rejects_files_that_are_not_a_valid_backup(string kind)
    {
        var path = Path.Combine(_dir, "bad.db");
        if (kind == "text")
        {
            File.WriteAllText(path, new string('x', 5000));
        }
        else if (kind == "other-db")
        {
            await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
            connection.Open();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE Problems (Id INTEGER);";
            command.ExecuteNonQuery();
        }
        else if (kind == "truncated")
        {
            await UserDataService.BackupDatabaseAsync(path);
            await using var file = File.OpenWrite(path);
            file.SetLength(file.Length / 2);
        }

        await Assert.ThrowsAsync<InvalidDataException>(() => UserDataService.RestoreDatabaseAsync(path));
        await using var db = new ExamDbContext();
        Assert.True(await db.UserSubmissions.AnyAsync(s => s.ProblemId == _problemId));
        Assert.Empty(Directory.GetFiles(TestEnvironment.DataDir, "exam-before-restore-*"));
    }

    [Fact]
    public async Task Restoring_the_live_database_onto_itself_is_refused() =>
        await Assert.ThrowsAsync<IOException>(() => UserDataService.RestoreDatabaseAsync(UserDataService.DatabasePath));

    [Fact]
    public async Task Failed_export_keeps_the_existing_file()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, "folder.csv")).FullName; // 目的地是資料夾，無法寫入
        await Assert.ThrowsAnyAsync<Exception>(() => UserDataService.ExportRecordsAsync(folder));
        Assert.True(Directory.Exists(folder));
        Assert.Empty(Directory.GetFiles(_dir));
    }

    [Fact]
    public async Task Reset_deletes_records_but_keeps_problems()
    {
        Assert.True(await UserDataService.ResetProgressAsync() >= 1);
        await using var db = new ExamDbContext();
        Assert.False(await db.UserSubmissions.AnyAsync());
        Assert.True(await db.Problems.AnyAsync(p => p.ProblemId == _problemId));
        Assert.NotNull(UserDataService.GetLastUpdated());
    }

    [Fact]
    public void ClearCache_removes_only_folders_that_are_no_longer_used()
    {
        var old = Directory.CreateDirectory(Path.Combine(_dir, "old")).FullName;
        File.WriteAllText(Path.Combine(old, "main.py"), "12345");
        Directory.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddHours(-2));
        var inUse = Directory.CreateDirectory(Path.Combine(_dir, "in-use")).FullName;

        var freed = UserDataService.ClearCache([_dir, Path.Combine(_dir, "missing")], DateTime.UtcNow.AddMinutes(-10));

        Assert.Equal(5, freed);
        Assert.False(Directory.Exists(old));
        Assert.True(Directory.Exists(inUse));
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }

    [Fact]
    public async Task Update_check_reads_the_release_tag_and_reports_failures()
    {
        Assert.Equal(new Version(2, 10, 0), await UpdateService.GetLatestVersionAsync(new FakeHandler(HttpStatusCode.OK, "{\"tag_name\":\"v2.10.0\"}")));
        await Assert.ThrowsAsync<HttpRequestException>(() => UpdateService.GetLatestVersionAsync(new FakeHandler(HttpStatusCode.Forbidden, "{}")));
        await Assert.ThrowsAnyAsync<Exception>(() => UpdateService.GetLatestVersionAsync(new FakeHandler(HttpStatusCode.OK, "{\"tag_name\":\"nightly\"}")));
    }
}
