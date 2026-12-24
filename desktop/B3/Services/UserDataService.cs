using B3.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>
/// 使用者資料的匯出、備份與清理
/// 連結: SettingsViewModel (設定 → 資料管理)
/// </summary>
public static class UserDataService
{
    /// <summary>這段時間內動過的暫存資料夾視為使用中 (可能是另一個執行個體正在判題)，不清除</summary>
    private static readonly TimeSpan InUseWindow = TimeSpan.FromMinutes(10);

    /// <summary>題庫資料庫檔案位置</summary>
    public static string DatabasePath => ExamDbContext.GetDatabasePath();

    /// <summary>匯出全部作答紀錄為 CSV (含 BOM，Excel 才能正確顯示中文)；回傳筆數</summary>
    public static async Task<int> ExportRecordsAsync(string path)
    {
        await using var db = new ExamDbContext();
        var records = await db.UserSubmissions.AsNoTracking()
            .OrderBy(s => s.SubmittedAt)
            .Select(s => new { s.SubmittedAt, s.Problem.ProblemCode, s.Problem.ExamType, s.Problem.Title, s.IsCorrect, s.UserCode, s.OutputResult })
            .ToListAsync();

        var csv = new StringBuilder("SubmittedAt,ProblemCode,ExamType,Title,IsCorrect,UserCode,OutputResult\r\n");
        foreach (var r in records)
        {
            csv.AppendJoin(',', new[]
            {
                r.SubmittedAt.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                r.ProblemCode, r.ExamType, r.Title, r.IsCorrect ? "1" : "0", r.UserCode, r.OutputResult
            }.Select(Quote)).Append("\r\n");
        }

        await ReplaceFileAsync(path, temp => File.WriteAllTextAsync(temp, csv.ToString(), new UTF8Encoding(true)));
        return records.Count;
    }

    /// <summary>把題庫與作答紀錄備份成單一 .db 檔；使用 SQLite 線上備份，程式執行中也能取得一致的內容</summary>
    public static Task BackupDatabaseAsync(string path)
    {
        if (IsLiveDatabase(path))
        {
            throw new IOException(Localization.LocalizationService.T("DaBackupSameFile"));
        }

        return ReplaceFileAsync(path, temp => Task.Run(() =>
        {
            // 不使用連線池，否則關閉後檔案仍被佔用而無法改名
            using var source = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
            using var target = new SqliteConnection($"Data Source={temp};Pooling=False");
            source.Open();
            target.Open();
            source.BackupDatabase(target);

            // 備份會連同 WAL 模式一起複製，開啟時會多出 -wal / -shm；改回單一檔案才方便搬移 (程式啟動後會自行設定)
            using var command = target.CreateCommand();
            command.CommandText = "PRAGMA journal_mode=DELETE;";
            command.ExecuteNonQuery();
        }));
    }

    /// <summary>
    /// 以備份檔取代目前的題庫與作答紀錄；回傳取代前自動保留的副本路徑
    /// 檔案不是 EZCS 的備份或已損壞時丟出 InvalidDataException，目前的資料不會變動
    /// </summary>
    public static Task<string> RestoreDatabaseAsync(string path)
    {
        if (IsLiveDatabase(path))
        {
            throw new IOException(Localization.LocalizationService.T("DaRestoreSameFile"));
        }

        return Task.Run(async () =>
        {
            using var source = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
            EnsureIsBackup(source);

            var safetyCopy = Path.Combine(AppPaths.DataDirectory, $"exam-before-restore-{DateTime.Now:yyyyMMdd-HHmmssfff}.db");
            await BackupDatabaseAsync(safetyCopy);

            using (var live = new SqliteConnection($"Data Source={DatabasePath};Pooling=False"))
            {
                live.Open();
                source.BackupDatabase(live); // 整批取代，中途失敗會自動復原
            }

            ExamDbContext.Initialize(); // 舊版備份可能缺少後來新增的欄位
            return safetyCopy;
        });
    }

    /// <summary>開啟並確認檔案完整，而且有 EZCS 需要的資料表與欄位</summary>
    private static void EnsureIsBackup(SqliteConnection source)
    {
        try
        {
            source.Open();
            using var command = source.CreateCommand();
            command.CommandText = "PRAGMA quick_check(1);";
            if (command.ExecuteScalar() as string != "ok")
            {
                throw new InvalidDataException(Localization.LocalizationService.T("DaRestoreInvalid"));
            }

            using var db = new ExamDbContext();
            foreach (var entity in db.Model.GetEntityTypes())
            {
                // 解法欄位是後來才加的，由 Initialize 補上
                var columns = entity.GetProperties().Select(p => p.GetColumnName()).Where(c => c is not ("SolutionLanguage" or "SolutionCode"));
                command.CommandText = $"SELECT {string.Join(',', columns.Select(c => $"t.\"{c}\""))} FROM \"{entity.GetTableName()}\" t LIMIT 0;";
                command.ExecuteNonQuery();
            }
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException(Localization.LocalizationService.T("DaRestoreInvalid"), ex);
        }
    }

    private static bool IsLiveDatabase(string path) =>
        string.Equals(Path.GetFullPath(path), Path.GetFullPath(DatabasePath), StringComparison.OrdinalIgnoreCase);

    /// <summary>清除判題留下的暫存資料夾；回傳釋放的位元組數</summary>
    public static Task<long> ClearCacheAsync() => Task.Run(() =>
        ClearCache(CodeJudgeService.WorkRoots.ToArray(), DateTime.UtcNow - InUseWindow));

    public static long ClearCache(string[] roots, DateTime unusedSinceUtc)
    {
        long freed = 0;
        foreach (var dir in roots.Where(Directory.Exists).SelectMany(root => new DirectoryInfo(root).GetDirectories()))
        {
            try
            {
                if (dir.LastWriteTimeUtc > unusedSinceUtc)
                {
                    continue;
                }

                var size = dir.EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                dir.Delete(true);
                freed += size;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 仍被佔用的資料夾留待下次清除
            }
        }

        return freed;
    }

    /// <summary>刪除全部作答紀錄 (題庫不受影響)；回傳刪除筆數</summary>
    public static async Task<int> ResetProgressAsync()
    {
        await using var db = new ExamDbContext();
        return await db.UserSubmissions.ExecuteDeleteAsync();
    }

    /// <summary>題庫最後更新時間；沒有題目時為 null</summary>
    public static DateTime? GetLastUpdated()
    {
        using var db = new ExamDbContext();
        return db.Problems.Max(p => (DateTime?)p.UpdatedAt);
    }

    /// <summary>先寫暫存檔再取代，寫到一半失敗時不會毀掉既有檔案</summary>
    private static async Task ReplaceFileAsync(string path, Func<string, Task> write)
    {
        var temp = path + ".tmp";
        try
        {
            File.Delete(temp);
            await write(temp);
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(temp); } catch { /* ignore */ }
            throw;
        }
    }

    private static string Quote(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
