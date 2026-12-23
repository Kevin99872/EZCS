using B3.Data;
using B3.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B3.Tests;

/// <summary>資料庫建立、舊結構升級、Repository 與並行存取測試 (使用 B3_DATA_DIR 指定的暫存資料庫)</summary>
[Collection("Database")]
public sealed class DataRepositoryTests
{
    private static string NewCode() => "T" + Guid.NewGuid().ToString("N")[..12];

    private static Problem NewProblem(string? code = null, string examType = "DATA") => new()
    {
        ProblemCode = code ?? NewCode(), Title = "標題", Description = "說明", ExamType = examType, Difficulty = 1, Status = "Active"
    };

    private static async Task<Problem> AddProblemAsync()
    {
        await using var db = new ExamDbContext();
        return await new ProblemRepository(db).AddAsync(NewProblem());
    }

    /// <summary>暫時換掉整個資料庫檔案，結束後還原，不影響同一輪的其他測試</summary>
    private sealed class SwappedDatabase : IDisposable
    {
        private static readonly string[] Files = new[] { ExamDbContext.GetDatabasePath(), ExamCatalogDbContext.GetDatabasePath() }
            .SelectMany(p => new[] { p, p + "-wal", p + "-shm" }).ToArray();

        public SwappedDatabase()
        {
            SqliteConnection.ClearAllPools();
            foreach (var f in Files.Where(File.Exists)) { File.Move(f, f + ".saved"); }
        }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            foreach (var f in Files)
            {
                File.Delete(f);
                if (File.Exists(f + ".saved")) { File.Move(f + ".saved", f); }
            }
        }
    }

    private static void ExecuteRaw(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={ExamDbContext.GetDatabasePath()}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // ==================== 建立與升級 ====================

    [Fact]
    public async Task Initialize_EmptyFolder_CreatesUsableDatabases_AndIsRepeatable()
    {
        using var _ = new SwappedDatabase();
        for (var i = 0; i < 2; i++)
        {
            ExamDbContext.Initialize();
            ExamCatalogDbContext.Initialize();
        }

        await using var db = new ExamDbContext();
        Assert.Empty(await new ProblemRepository(db).GetAllAsync());
        await using var catalog = new ExamCatalogDbContext();
        Assert.Empty(await new ExamCategoryRepository(catalog).GetAllOrderedAsync());
    }

    [Fact]
    public async Task Initialize_OldSchemaWithoutSolutionColumns_UpgradesWithoutLosingData()
    {
        using var _ = new SwappedDatabase();
        // 第一版 (65c9284) 的結構：Problems 沒有 SolutionLanguage / SolutionCode
        ExecuteRaw("""
            CREATE TABLE "Problems" ("ProblemId" INTEGER NOT NULL CONSTRAINT "PK_Problems" PRIMARY KEY AUTOINCREMENT, "ProblemCode" TEXT NOT NULL, "Title" TEXT NOT NULL, "Description" TEXT NOT NULL, "ExamType" TEXT NOT NULL, "Difficulty" INTEGER NOT NULL, "Status" TEXT NOT NULL, "CreatedAt" TEXT NOT NULL, "UpdatedAt" TEXT NOT NULL);
            CREATE TABLE "ProblemReviews" ("ReviewId" INTEGER NOT NULL CONSTRAINT "PK_ProblemReviews" PRIMARY KEY AUTOINCREMENT, "ProblemId" INTEGER NOT NULL, "ReviewerName" TEXT NOT NULL, "Status" TEXT NOT NULL, "Comments" TEXT NOT NULL, "ReviewedAt" TEXT NULL, CONSTRAINT "FK_ProblemReviews_Problems_ProblemId" FOREIGN KEY ("ProblemId") REFERENCES "Problems" ("ProblemId") ON DELETE CASCADE);
            CREATE TABLE "TestCases" ("TestCaseId" INTEGER NOT NULL CONSTRAINT "PK_TestCases" PRIMARY KEY AUTOINCREMENT, "ProblemId" INTEGER NOT NULL, "Input" TEXT NOT NULL, "ExpectedOutput" TEXT NOT NULL, "IsExample" INTEGER NOT NULL, "OrderIndex" INTEGER NOT NULL, CONSTRAINT "FK_TestCases_Problems_ProblemId" FOREIGN KEY ("ProblemId") REFERENCES "Problems" ("ProblemId") ON DELETE CASCADE);
            CREATE TABLE "UserSubmissions" ("SubmissionId" INTEGER NOT NULL CONSTRAINT "PK_UserSubmissions" PRIMARY KEY AUTOINCREMENT, "ProblemId" INTEGER NOT NULL, "UserCode" TEXT NOT NULL, "SubmittedAt" TEXT NOT NULL, "IsCorrect" INTEGER NOT NULL, "OutputResult" TEXT NOT NULL, CONSTRAINT "FK_UserSubmissions_Problems_ProblemId" FOREIGN KEY ("ProblemId") REFERENCES "Problems" ("ProblemId") ON DELETE CASCADE);
            CREATE UNIQUE INDEX "IX_Problems_ProblemCode" ON "Problems" ("ProblemCode");
            INSERT INTO Problems VALUES (7, 'PYD101', '舊題目', '舊說明', 'TQC', 2, 'Active', '2026-01-02 03:04:05', '2026-01-02 03:04:05');
            INSERT INTO TestCases VALUES (3, 7, '1 2', '3', 1, 1);
            INSERT INTO UserSubmissions VALUES (9, 7, 'print(3)', '2026-02-03 04:05:06.789', 1, 'ok');
            """);

        ExamDbContext.Initialize();
        ExamDbContext.Initialize();

        await using var db = new ExamDbContext();
        var problem = await new ProblemRepository(db).GetByIdAsync(7);
        Assert.NotNull(problem);
        Assert.Equal(("舊題目", "Python", ""), (problem.Title, problem.SolutionLanguage, problem.SolutionCode));
        Assert.Equal("3", Assert.Single(problem.TestCases).ExpectedOutput);
        Assert.Equal("print(3)", Assert.Single(problem.Submissions).UserCode);
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5), problem.CreatedAt);

        // 升級後仍可寫入
        problem.SolutionCode = "x = 1";
        await new ProblemRepository(db).UpdateAsync(problem);
        Assert.Equal(8, (await new ProblemRepository(db).AddAsync(NewProblem())).ProblemId);
    }

    // ==================== CRUD ====================

    [Fact]
    public async Task Problem_CrudAndUnusualText()
    {
        var code = "'; DROP TABLE Problems;--" + NewCode();
        var text = "引號'\"\n\t 中文 😀 " + new string('長', 100_000);
        int id;
        await using (var db = new ExamDbContext())
        {
            var problem = NewProblem(code);
            problem.Description = text;
            problem.TestCases.Add(new TestCase { Input = "", ExpectedOutput = text, OrderIndex = 2 });
            problem.TestCases.Add(new TestCase { Input = "a", ExpectedOutput = "b", OrderIndex = -1, IsExample = true });
            id = (await new ProblemRepository(db).AddAsync(problem)).ProblemId;
        }

        await using (var db = new ExamDbContext())
        {
            var repo = new ProblemRepository(db);
            var loaded = await repo.GetByCodeAsync(code);
            Assert.Equal(text, loaded!.Description);
            Assert.Equal(new[] { -1, 2 }, (await repo.GetTestCasesAsync(id)).Select(t => t.OrderIndex));
            Assert.Contains(id, await new TestCaseRepository(db).GetProblemIdsWithTestCasesAsync());
            loaded.Title = "改過";
            await repo.UpdateAsync(loaded);
        }

        await using var check = new ExamDbContext();
        Assert.Equal("改過", (await new ProblemRepository(check).GetByIdAsync(id))!.Title);
        Assert.Null(await new ProblemRepository(check).GetByIdAsync(-1));
        Assert.Null(await new ProblemRepository(check).GetByCodeAsync("沒有這題"));
        await new ProblemRepository(check).DeleteAsync(int.MaxValue);
    }

    [Fact]
    public async Task DeleteProblem_CascadesToAllChildren_EvenWhenNotLoaded()
    {
        var id = (await AddProblemAsync()).ProblemId;
        var other = (await AddProblemAsync()).ProblemId;
        await using (var db = new ExamDbContext())
        {
            foreach (var problemId in new[] { id, other })
            {
                await new TestCaseRepository(db).AddAsync(new TestCase { ProblemId = problemId });
                await new UserSubmissionRepository(db).SubmitAsync(new UserSubmission { ProblemId = problemId });
                await new ProblemReviewRepository(db).AddAsync(new ProblemReview { ProblemId = problemId, ReviewerName = "r" });
            }
        }

        await using (var db = new ExamDbContext()) { await new ProblemRepository(db).DeleteAsync(id); }

        await using var check = new ExamDbContext();
        Assert.False(await check.TestCases.AnyAsync(t => t.ProblemId == id));
        Assert.False(await check.UserSubmissions.AnyAsync(s => s.ProblemId == id));
        Assert.False(await check.ProblemReviews.AnyAsync(r => r.ProblemId == id));
        Assert.True(await check.TestCases.AnyAsync(t => t.ProblemId == other));
    }

    [Fact]
    public async Task Submissions_StatisticsAndLatest()
    {
        var id = (await AddProblemAsync()).ProblemId;
        await using var db = new ExamDbContext();
        var repo = new UserSubmissionRepository(db);
        Assert.Equal(0, await repo.GetSuccessRateAsync(id));
        await repo.SubmitAsync(new UserSubmission { ProblemId = id, IsCorrect = true });
        await Task.Delay(20);
        var last = await repo.SubmitAsync(new UserSubmission { ProblemId = id, UserCode = "last" });
        Assert.Equal(50, await repo.GetSuccessRateAsync(id));
        Assert.Equal(last.SubmissionId, (await repo.GetLatestSubmissionAsync(id))!.SubmissionId);
        Assert.Equal(2, (await repo.GetByDateRangeAsync(DateTime.Now.AddMinutes(-5), DateTime.Now.AddMinutes(5))).Count(s => s.ProblemId == id));
    }

    [Fact]
    public async Task Reviews_PendingToApprovedOrRejected()
    {
        var id = (await AddProblemAsync()).ProblemId;
        await using var db = new ExamDbContext();
        var repo = new ProblemReviewRepository(db);
        var review = await repo.AddAsync(new ProblemReview { ProblemId = id, ReviewerName = "r", Status = "Approved" });
        Assert.Equal("Pending", review.Status);
        Assert.Contains(await repo.GetPendingReviewsAsync(), r => r.ReviewId == review.ReviewId);
        Assert.Equal("Approved", (await repo.ApproveAsync(review.ReviewId, "甲"))!.Status);
        Assert.Equal("Rejected", (await repo.RejectAsync(review.ReviewId, "乙", "不行"))!.Status);
        Assert.Null(await repo.ApproveAsync(int.MaxValue, "甲"));
    }

    // ==================== 存檔失敗後同一個 DbContext 仍可使用 ====================

    [Fact]
    public async Task FailedSubmit_DoesNotBlockLaterSubmissions()
    {
        // 考試頁整場共用一個 DbContext：作答途中題目被刪除時，只有那一題失敗，之後的題目仍要能存檔
        var id = (await AddProblemAsync()).ProblemId;
        await using var db = new ExamDbContext();
        var repo = new UserSubmissionRepository(db);
        await Assert.ThrowsAsync<DbUpdateException>(() => repo.SubmitAsync(new UserSubmission { ProblemId = int.MaxValue }));

        await repo.SubmitAsync(new UserSubmission { ProblemId = id });
        Assert.Equal(1, await repo.GetTotalSubmitCountAsync(id));
    }

    [Fact]
    public async Task FailedAddOrUpdate_DoesNotBlockLaterSaves()
    {
        var existing = await AddProblemAsync();
        var second = await AddProblemAsync();
        await using var db = new ExamDbContext();
        var repo = new ProblemRepository(db);
        await Assert.ThrowsAsync<DbUpdateException>(() => repo.AddAsync(NewProblem(existing.ProblemCode)));

        var tracked = (await repo.GetByIdAsync(second.ProblemId))!;
        tracked.ProblemCode = existing.ProblemCode;
        await Assert.ThrowsAsync<DbUpdateException>(() => repo.UpdateAsync(tracked));

        await Assert.ThrowsAsync<DbUpdateException>(() => new TestCaseRepository(db).AddAsync(new TestCase { ProblemId = int.MaxValue }));
        await Assert.ThrowsAsync<DbUpdateException>(() => new ProblemReviewRepository(db).AddAsync(new ProblemReview { ProblemId = int.MaxValue }));

        await repo.AddAsync(NewProblem());
        Assert.Equal(second.ProblemCode, (await repo.GetByIdAsync(second.ProblemId))!.ProblemCode);
    }

    // ==================== 並行與鎖定 ====================

    [Fact]
    public async Task ConcurrentContexts_AllWritesSucceed()
    {
        var id = (await AddProblemAsync()).ProblemId;
        await Task.WhenAll(Enumerable.Range(0, 16).Select(i => Task.Run(async () =>
        {
            await using var db = new ExamDbContext();
            for (var n = 0; n < 5; n++)
            {
                await new UserSubmissionRepository(db).SubmitAsync(new UserSubmission { ProblemId = id, UserCode = $"{i}-{n}" });
            }
        })));
        await using var check = new ExamDbContext();
        Assert.Equal(80, await new UserSubmissionRepository(check).GetTotalSubmitCountAsync(id));
    }

    [Fact]
    public async Task LockedDatabase_WriteWaits_AndReadsStillWork()
    {
        var id = (await AddProblemAsync()).ProblemId;
        using var locker = new SqliteConnection($"Data Source={ExamDbContext.GetDatabasePath()}");
        locker.Open();
        var transaction = locker.BeginTransaction();

        var write = Task.Run(async () =>
        {
            await using var db = new ExamDbContext();
            await new UserSubmissionRepository(db).SubmitAsync(new UserSubmission { ProblemId = id });
        });
        await using (var reader = new ExamDbContext())
        {
            Assert.NotNull(await new ProblemRepository(reader).GetByIdAsync(id));
        }

        await Task.Delay(300);
        Assert.False(write.IsCompleted);
        transaction.Rollback();
        await write.WaitAsync(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public async Task LockTimeout_FailsCleanly_AndRetryDoesNotDuplicate()
    {
        var id = (await AddProblemAsync()).ProblemId;
        await using var db = new ExamDbContext();
        db.Database.SetCommandTimeout(1);
        var repo = new UserSubmissionRepository(db);
        using (var locker = new SqliteConnection($"Data Source={ExamDbContext.GetDatabasePath()}"))
        {
            locker.Open();
            using var transaction = locker.BeginTransaction();
            await Assert.ThrowsAnyAsync<Exception>(() => repo.SubmitAsync(new UserSubmission { ProblemId = id }));
        }

        await repo.SubmitAsync(new UserSubmission { ProblemId = id });
        Assert.Equal(1, await repo.GetTotalSubmitCountAsync(id));
    }

    // ==================== 考試種類 ====================

    [Fact]
    public async Task Categories_DifferingOnlyInCase_AreSeparateAndConsistentWithProblemCounts()
    {
        // 現行行為：大小寫不同視為不同題庫，目錄與題數兩邊一致 (不會因大小寫而拋例外或漏算)
        var type = "Case" + NewCode();
        var lower = type.ToLowerInvariant();
        await using (var catalog = new ExamCatalogDbContext())
        {
            var repo = new ExamCategoryRepository(catalog);
            foreach (var t in new[] { type, lower, type, "", "  " }) { await repo.EnsureExistsAsync(t); }
            var mine = (await repo.GetAllOrderedAsync()).Where(c => c.ExamType.Equals(type, StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Equal(new[] { type, lower }, mine.Select(c => c.ExamType));
            Assert.True(mine[0].SortOrder < mine[1].SortOrder);
        }

        await using var db = new ExamDbContext();
        var problems = new ProblemRepository(db);
        await problems.AddAsync(NewProblem(examType: type));
        await problems.AddAsync(NewProblem(examType: type));
        await problems.AddAsync(NewProblem(examType: lower));
        var counts = await problems.GetActiveCountByExamTypeAsync();
        Assert.Equal((2, 1), (counts[type], counts[lower]));
        Assert.Single(await problems.GetByExamTypeAsync(lower));
    }

    /// <summary>在存檔前一刻讓另一個連線先建立同名種類，固定重現競爭情況</summary>
    private sealed class RacingCatalog(string examType) : ExamCatalogDbContext
    {
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (examType.Length > 0)
            {
                var type = examType;
                examType = string.Empty;
                await using var other = new ExamCatalogDbContext();
                await new ExamCategoryRepository(other).EnsureExistsAsync(type);
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }

    [Fact]
    public async Task EnsureExists_CreatedConcurrentlyByAnotherPage_IsNotAnError()
    {
        var type = "Race" + NewCode();
        await using var catalog = new RacingCatalog(type);
        var repo = new ExamCategoryRepository(catalog);
        await repo.EnsureExistsAsync(type);
        await repo.EnsureExistsAsync(type + "2");

        await using var check = new ExamCatalogDbContext();
        Assert.Equal(1, await check.ExamCategories.CountAsync(c => c.ExamType == type));
        Assert.Equal(1, await check.ExamCategories.CountAsync(c => c.ExamType == type + "2"));
    }

    // ==================== 服務容器 ====================

    [Fact]
    public async Task ServiceContainer_IsUsableAgainAfterDispose()
    {
        Assert.Same(ServiceContainer.GetDbContext(), ServiceContainer.GetDbContext());
        ServiceContainer.Dispose();
        await ServiceContainer.CreateProblemRepository().GetByCodeAsync("x");
        ServiceContainer.Dispose();
    }
}
