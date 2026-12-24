using B3.Data;
using B3.Localization;
using B3.Models;
using B3.ViewModels;
using Microsoft.EntityFrameworkCore;
using NPOI.HSSF.UserModel;
using NPOI.POIFS.FileSystem;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic.FileIO;
using System.Net;
using System.Net.Http;

namespace B3.Services;

/// <summary>
/// 題目導入Service - 支援TXT種子匯入、單題表單匯入、CSV/XLS/XLSX批次匯入
/// </summary>
public class ProblemImportService : IDisposable
{
    private static readonly string[] SpreadsheetHeaders =
    {
        "ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
        "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"
    };

    private static readonly Dictionary<string, string[]> HeaderAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ProblemCode"] = ["ProblemCode", "題目代碼", "題號", "題目編號"],
        ["ExamType"] = ["ExamType", "考照種類", "類型"],
        ["Title"] = ["Title", "題目標題", "題目名稱", "標題"],
        ["Description"] = ["Description", "題目敘述", "題目說明", "說明"],
        ["Difficulty"] = ["Difficulty", "難度"],
        ["Status"] = ["Status", "狀態"],
        ["SolutionLanguage"] = ["SolutionLanguage", "解法語言", "語言"],
        ["SolutionCode"] = ["SolutionCode", "解法程式碼", "程式碼"],
        ["OrderIndex"] = ["OrderIndex", "測試順序", "排序"],
        ["IsExample"] = ["IsExample", "是否範例", "範例"],
        ["TestInput"] = ["TestInput", "測試資料", "輸入"],
        ["ExpectedOutput"] = ["ExpectedOutput", "驗證資料", "預期輸出", "輸出"]
    };

    /// <summary>每個交易寫入的題數 - 太大會讓單次 SaveChanges 過久，太小則交易次數過多</summary>
    public const int ImportBatchSize = 50;

    private readonly ProblemRepository _problemRepo;
    private readonly TestCaseRepository _testCaseRepo;
    private readonly ExamDbContext _dbContext = new();
    private readonly ExamCatalogDbContext _catalogDbContext = new();
    private readonly ExamCategoryRepository _categoryRepo;
    private readonly HttpClient _downloadClient;
    private readonly TimeSpan _downloadIdleTimeout;
    private bool _isDisposed;

    public ProblemImportService() : this(null)
    {
    }

    /// <summary>可注入代理伺服器與下載閒置逾時 (測試用)；null 表示使用系統預設</summary>
    public ProblemImportService(IWebProxy? downloadProxy, TimeSpan? downloadIdleTimeout = null)
    {
        _downloadClient = downloadProxy == null ? DownloadClient : CreateDownloadClient(downloadProxy);
        _downloadIdleTimeout = downloadIdleTimeout ?? TimeSpan.FromSeconds(60);
        _problemRepo = new ProblemRepository(_dbContext);
        _testCaseRepo = new TestCaseRepository(_dbContext);
        _categoryRepo = new ExamCategoryRepository(_catalogDbContext);
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _dbContext.Dispose();
        _catalogDbContext.Dispose();
        if (!ReferenceEquals(_downloadClient, DownloadClient))
        {
            _downloadClient.Dispose();
        }
    }

    /// <summary>
    /// 從文件夾批量導入所有TQC題目
    /// </summary>
    public async Task<int> ImportFromFolderAsync(string folderPath)
    {
        var importCount = 0;

        try
        {
            var files = Directory.GetFiles(folderPath, "*.txt");

            foreach (var file in files)
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                var problem = await ImportProblemFromFileAsync(file, fileName);
                if (problem != null)
                {
                    importCount++;
                }
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("導入失敗", ex);
        }

        return importCount;
    }

    /// <summary>
    /// 若資料庫尚無題目則進行批量導入
    /// </summary>
    public async Task<int> ImportIfEmptyAsync(string folderPath)
    {
        if (!Directory.Exists(folderPath))
        {
            return 0;
        }

        var hasData = await _dbContext.Problems.AnyAsync();
        if (hasData)
        {
            return 0;
        }

        return await ImportFromFolderAsync(folderPath);
    }

    /// <summary>
    /// 單題表單匯入或更新
    /// </summary>
    public async Task<ProblemImportResult> ImportSingleProblemAsync(ProblemImportFormModel form)
    {
        form.ProblemCode = form.ProblemCode?.Trim() ?? string.Empty;
        var validationIssues = ValidateSingleProblem(form);
        if (validationIssues.Any(issue => issue.Severity == ProblemImportSeverity.Error))
        {
            return new ProblemImportResult
            {
                Issues = validationIssues,
                Summary = T("ImportFormInvalid")
            };
        }

        var saved = await UpsertProblemAsync(form);
        return new ProblemImportResult
        {
            ImportedProblems = 1,
            ImportedTestCases = saved.Item2,
            Issues = validationIssues,
            Summary = string.Format(T("ImportSavedFmt"), saved.Item1.ProblemCode)
        };
    }

    /// <summary>
    /// 預覽 CSV/XLS/XLSX 內容，僅做驗證不寫入資料庫
    /// </summary>
    public async Task<ProblemImportPreviewResult> PreviewSpreadsheetAsync(string filePath)
    {
        var rows = await ParseSpreadsheetAsync(filePath);
        return new ProblemImportPreviewResult
        {
            Rows = rows,
            Issues = BuildIssues(rows)
        };
    }

    /// <summary>
    /// 一次預覽多個檔案：合併所有列，並重新編號 (列號依序排列，錯誤訊息才不會重複)
    /// </summary>
    public async Task<ProblemImportPreviewResult> PreviewSpreadsheetsAsync(IEnumerable<string> filePaths)
    {
        var rows = new List<ProblemImportSpreadsheetRow>();
        foreach (var path in filePaths)
        {
            rows.AddRange(await ParseSpreadsheetAsync(path));
        }

        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].RowNumber = index + 2;
        }

        return new ProblemImportPreviewResult
        {
            Rows = rows,
            Issues = BuildIssues(rows)
        };
    }

    /// <summary>取得目前介面語言的字串 (結果訊息、驗證訊息與錯誤原因都會直接顯示在匯入頁)</summary>
    private static string T(string key) => LocalizationService.T(key);

    private static readonly HttpClient DownloadClient = CreateDownloadClient(null);

    private static HttpClient CreateDownloadClient(IWebProxy? proxy)
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false };
        if (proxy != null)
        {
            handler.Proxy = proxy;
        }

        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
    }

    /// <summary>最大下載檔案大小 (位元組)，本機檔案同樣套用</summary>
    private const long MaxDownloadBytes = 30L * 1024 * 1024;

    private const int MaxRedirects = 5;
    private const int MaxSpreadsheetRows = 100000;

    /// <summary>XLSX 解壓縮後的總大小上限 (位元組)；NPOI 載入儲存格約需 XML 大小 24 倍的記憶體，再大就可能耗盡記憶體</summary>
    private const long MaxUncompressedBytes = 100L * 1024 * 1024;

    /// <summary>
    /// 把網址 (例如 GitHub 上的題庫 CSV) 下載到暫存資料夾，回傳本機路徑。
    /// 只接受 http / https，副檔名須為 csv / xls / xlsx；GitHub 的 blob 網址會自動轉成 raw 網址。
    /// 重新導向逐跳驗證 (僅 http/https、不得指向本機或內網位址)，失敗時會清除暫存檔。
    /// </summary>
    public async Task<string> DownloadToTempAsync(string url, CancellationToken cancellationToken = default)
    {
        url = ConvertGitHubUrl((url ?? string.Empty).Trim());
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !IsHttpUri(uri))
        {
            throw new InvalidOperationException(T("ImportUrlInvalid"));
        }

        var extension = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
        if (extension is not (".csv" or ".xls" or ".xlsx"))
        {
            throw new InvalidOperationException(T("ImportUrlExtension"));
        }

        CleanupOldTempDirectories();

        HttpResponseMessage? response = null;
        try
        {
            var current = uri;
            for (var hop = 0; ; hop++)
            {
                await EnsurePublicHostAsync(current, cancellationToken);
                using var request = new HttpRequestMessage(HttpMethod.Get, current);
                request.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
                response?.Dispose();
                response = await _downloadClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                var status = (int)response.StatusCode;
                if (status is >= 300 and < 400 && response.Headers.Location != null)
                {
                    if (hop >= MaxRedirects)
                    {
                        throw new InvalidOperationException(T("ImportUrlRedirects"));
                    }

                    var next = response.Headers.Location.IsAbsoluteUri
                        ? response.Headers.Location
                        : new Uri(current, response.Headers.Location);
                    if (!IsHttpUri(next))
                    {
                        throw new InvalidOperationException(T("ImportUrlProtocol"));
                    }

                    current = next;
                    continue;
                }

                break;
            }

            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentType?.MediaType is "text/html" or "application/xhtml+xml")
            {
                // 例如需要登入的頁面、或貼成檢視頁而非原始檔的網址
                throw new InvalidOperationException(T("ImportUrlIsPage"));
            }

            if (response.Content.Headers.ContentLength is > MaxDownloadBytes)
            {
                throw new InvalidOperationException(string.Format(T("ImportDownloadTooBigFmt"), MaxDownloadBytes / 1024 / 1024));
            }

            var dir = Path.Combine(Path.GetTempPath(), "B3Import", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "import" + extension);
            try
            {
                await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var target = File.Create(path);
                // HttpClient.Timeout 只管到收到標頭為止；內容每次讀取另外限時，避免伺服器停住時永遠等待
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var buffer = new byte[81920];
                long total = 0;
                while (true)
                {
                    idle.CancelAfter(_downloadIdleTimeout);
                    var read = await source.ReadAsync(buffer, idle.Token);
                    if (read == 0)
                    {
                        break;
                    }

                    total += read;
                    if (total > MaxDownloadBytes)
                    {
                        throw new InvalidOperationException(string.Format(T("ImportDownloadTooBigFmt"), MaxDownloadBytes / 1024 / 1024));
                    }

                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }
            catch
            {
                try { Directory.Delete(dir, true); } catch { }
                throw;
            }

            return path;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(T("ImportDownloadTimeout"), ex);
        }
        finally
        {
            response?.Dispose();
        }
    }

    private static bool IsHttpUri(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp;

    /// <summary>拒絕解析到本機、內網、連結本機位址的主機 (避免 SSRF)</summary>
    private static async Task EnsurePublicHostAsync(Uri uri, CancellationToken cancellationToken)
    {
        System.Net.IPAddress[] addresses;
        if (System.Net.IPAddress.TryParse(uri.DnsSafeHost, out var literal))
        {
            addresses = new[] { literal };
        }
        else
        {
            try
            {
                addresses = await System.Net.Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
            }
            catch (System.Net.Sockets.SocketException)
            {
                throw new InvalidOperationException(T("ImportUrlHost"));
            }
        }

        if (addresses.Length == 0 || addresses.Any(IsPrivateAddress))
        {
            throw new InvalidOperationException(T("ImportUrlPrivate"));
        }
    }

    private static bool IsPrivateAddress(System.Net.IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (System.Net.IPAddress.IsLoopback(address) || address.Equals(System.Net.IPAddress.Any) || address.Equals(System.Net.IPAddress.IPv6Any))
        {
            return true;
        }

        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            var b6 = address.GetAddressBytes();
            return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast || (b6[0] & 0xFE) == 0xFC;
        }

        var b = address.GetAddressBytes();
        return b[0] == 10
            || b[0] == 127
            || b[0] == 0
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168)
            || (b[0] == 169 && b[1] == 254)
            || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
            || b[0] >= 224;
    }

    /// <summary>清掉一天前遺留的下載暫存資料夾 (忽略所有錯誤)</summary>
    private static void CleanupOldTempDirectories()
    {
        try
        {
            var root = Path.Combine(Path.GetTempPath(), "B3Import");
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (var dir in Directory.GetDirectories(root))
            {
                if (Directory.GetCreationTimeUtc(dir) < DateTime.UtcNow.AddDays(-1))
                {
                    try { Directory.Delete(dir, true); } catch { }
                }
            }
        }
        catch
        {
        }
    }

    /// <summary>github.com/.../blob/... 轉成 raw.githubusercontent.com，其餘網址不變</summary>
    public static string ConvertGitHubUrl(string url)
    {
        var match = Regex.Match(url, @"^https?://github\.com/([^/]+)/([^/]+)/blob/(.+)$", RegexOptions.IgnoreCase);
        return match.Success
            ? $"https://raw.githubusercontent.com/{match.Groups[1].Value}/{match.Groups[2].Value}/{match.Groups[3].Value}"
            : url;
    }

    /// <summary>語言別名轉標準名稱 (py → Python、cpp → C++ ...)；空白視為 Python，未知語言保持原樣</summary>
    private static string NormalizeLanguage(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Python";
        }

        return EditorLanguages.Normalize(value) ?? value.Trim();
    }

    /// <summary>
    /// 匯入 CSV/XLS/XLSX 題目表單
    /// </summary>
    public async Task<ProblemImportResult> ImportSpreadsheetAsync(string filePath, IProgress<ImportProgressInfo>? progress = null, CancellationToken cancellationToken = default)
    {
        var rows = await ParseSpreadsheetAsync(filePath);
        return await ImportSpreadsheetRowsAsync(rows, progress, cancellationToken);
    }

    /// <summary>
    /// 匯入已存在記憶體中的表單列（可用於手動新增列）
    /// </summary>
    public async Task<ProblemImportResult> ImportSpreadsheetRowsAsync(IEnumerable<ProblemImportSpreadsheetRow> sourceRows, IProgress<ImportProgressInfo>? progress = null, CancellationToken cancellationToken = default)
    {
        var rows = sourceRows.ToList();
        NormalizeAndValidateRows(rows);

        var issues = BuildIssues(rows);
        if (issues.Count > 0)
        {
            return new ProblemImportResult
            {
                Issues = issues,
                SkippedRows = rows.Count(row => !row.IsValid),
                Summary = T("ImportRowsInvalid")
            };
        }

        return await ImportProblemFormsAsync(BuildProblemForms(rows), progress, cancellationToken);
    }

    /// <summary>
    /// 將已驗證的列依 ProblemCode 合併成題目表單 (只讀取列資料，可於背景執行緒呼叫)
    /// </summary>
    public List<ProblemImportFormModel> BuildProblemForms(IEnumerable<ProblemImportSpreadsheetRow> rows)
    {
        return rows
            .GroupBy(row => NormalizeProblemCode(row.ProblemCode))
            .Select(group =>
            {
                var groupList = group.ToList();
                var first = groupList[0];
                return new ProblemImportFormModel
                {
                    ProblemCode = first.ProblemCode.Trim(),
                    ExamType = NormalizeRequired(first.ExamType, "TQC"),
                    Title = first.Title.Trim(),
                    Description = first.Description.Trim(),
                    Difficulty = first.Difficulty,
                    Status = NormalizeRequired(first.Status, "Draft"),
                    SolutionLanguage = NormalizeLanguage(first.SolutionLanguage),
                    SolutionCode = first.SolutionCode ?? string.Empty,
                    TestCases = groupList
                        .OrderBy(row => row.OrderIndex)
                        .Select(row => new ProblemImportTestCaseModel
                        {
                            OrderIndex = row.OrderIndex,
                            Input = NormalizeTestInput(row.TestInput),
                            ExpectedOutput = NormalizeExpectedOutput(row.ExpectedOutput),
                            IsExample = row.IsExample
                        })
                        .ToList()
                };
            })
            .ToList();
    }

    /// <summary>
    /// 小批次寫入題目：每批一次查詢既有題目、一次刪除舊測資、一個交易一次 SaveChanges，
    /// 並於每批後清空 ChangeTracker，避免追蹤實體累積造成越匯越慢。整個流程在背景執行緒進行。
    /// 取消時保留已提交的批次。
    /// </summary>
    public Task<ProblemImportResult> ImportProblemFormsAsync(IReadOnlyList<ProblemImportFormModel> forms, IProgress<ImportProgressInfo>? progress = null, CancellationToken cancellationToken = default, bool overwriteExisting = true)
    {
        return Task.Run(async () =>
        {
            // 同一批次內重複的題目代碼 (不分大小寫) 只保留第一筆，避免同題測資重複寫入
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            forms = forms
                .Where(form => !string.IsNullOrWhiteSpace(form.ProblemCode))
                .Select(form => { form.ProblemCode = form.ProblemCode.Trim(); return form; })
                .Where(form => seenCodes.Add(form.ProblemCode))
                .ToList();

            var result = new ProblemImportResult();
            const string stage = "寫入資料庫";
            progress?.Report(new ImportProgressInfo(stage, 0, forms.Count));

            // 一開始就已取消時不建立考試種類，避免首頁出現沒有題目的空卡片
            if (!cancellationToken.IsCancellationRequested)
            {
                using var catalogContext = new ExamCatalogDbContext();
                var categoryRepo = new ExamCategoryRepository(catalogContext);
                foreach (var examType in forms.Select(form => form.ExamType).Where(type => !string.IsNullOrWhiteSpace(type)).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    await categoryRepo.EnsureExistsAsync(examType);
                }
            }

            await using var db = new ExamDbContext();
            try
            {
                foreach (var sourceBatch in forms.Chunk(ImportBatchSize))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var batch = sourceBatch;

                    var codes = CodeVariants(batch.Select(form => form.ProblemCode));
                    var found = await db.Problems
                        .Where(problem => codes.Contains(problem.ProblemCode.ToUpper()) || codes.Contains(problem.ProblemCode))
                        .ToListAsync(cancellationToken);
                    var existing = new Dictionary<string, Problem>(StringComparer.OrdinalIgnoreCase);
                    foreach (var problem in found)
                    {
                        existing.TryAdd(problem.ProblemCode, problem);
                    }

                    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

                    var skippedInBatch = 0;
                    var createdInBatch = 0;
                    if (!overwriteExisting)
                    {
                        // 不覆蓋：已存在的題目整題略過 (包含測試資料)
                        skippedInBatch = batch.Count(form => existing.ContainsKey(form.ProblemCode));
                        batch = batch.Where(form => !existing.ContainsKey(form.ProblemCode)).ToArray();
                    }

                    // 只刪除本批實際要覆寫的題目測資 (未覆蓋而略過的題目不可動到)
                    var existingIds = batch
                        .Where(form => existing.ContainsKey(form.ProblemCode))
                        .Select(form => existing[form.ProblemCode].ProblemId)
                        .Distinct()
                        .ToList();
                    if (existingIds.Count > 0)
                    {
                        await db.TestCases
                            .Where(testCase => existingIds.Contains(testCase.ProblemId))
                            .ExecuteDeleteAsync(cancellationToken);
                    }

                    var now = DateTime.Now;
                    var batchTestCases = 0;
                    foreach (var form in batch)
                    {
                        if (!existing.TryGetValue(form.ProblemCode, out var problem))
                        {
                            problem = new Problem { ProblemCode = form.ProblemCode, CreatedAt = now };
                            db.Problems.Add(problem);
                            existing[form.ProblemCode] = problem;
                            createdInBatch++;
                        }

                        problem.ExamType = string.IsNullOrWhiteSpace(form.ExamType) ? "TQC" : form.ExamType;
                        problem.Title = form.Title ?? string.Empty;
                        problem.Description = form.Description ?? string.Empty;
                        problem.Difficulty = Math.Clamp(form.Difficulty, 1, 3);
                        problem.Status = string.IsNullOrWhiteSpace(form.Status) ? problem.Status : form.Status;
                        problem.SolutionLanguage = string.IsNullOrWhiteSpace(form.SolutionLanguage) ? problem.SolutionLanguage : form.SolutionLanguage;
                        problem.SolutionCode = form.SolutionCode ?? string.Empty;
                        problem.UpdatedAt = now;

                        var formTestCases = form.TestCases ?? new List<ProblemImportTestCaseModel>();
                        foreach (var testCase in formTestCases)
                        {
                            db.TestCases.Add(new TestCase
                            {
                                Problem = problem,
                                Input = testCase.Input,
                                ExpectedOutput = testCase.ExpectedOutput,
                                IsExample = testCase.IsExample,
                                OrderIndex = testCase.OrderIndex
                            });
                        }

                        batchTestCases += formTestCases.Count;
                    }

                    await db.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    db.ChangeTracker.Clear();

                    result.ImportedProblems += batch.Length;
                    result.CreatedProblems += createdInBatch;
                    result.UpdatedProblems += batch.Length - createdInBatch;
                    result.SkippedExistingProblems += skippedInBatch;
                    result.ImportedTestCases += batchTestCases;
                    progress?.Report(new ImportProgressInfo(stage, result.ImportedProblems + result.SkippedExistingProblems, forms.Count));
                }

                result.Summary = string.Format(T("ImportDoneFmt"), result.ImportedProblems, result.CreatedProblems, result.UpdatedProblems, result.ImportedTestCases);
                if (result.SkippedExistingProblems > 0)
                {
                    result.Summary += string.Format(T("ImportSkippedFmt"), result.SkippedExistingProblems);
                }
            }
            catch (OperationCanceledException)
            {
                // 進行中的批次交易未提交會自動回滾，已提交的批次保留
                result.Cancelled = true;
                result.Summary = string.Format(T("ImportStoppedFmt"), result.ImportedProblems, forms.Count);
            }

            return result;
        }, CancellationToken.None);
    }

    /// <summary>正規化單列欄位 (去除空白、補預設值) 並重新驗證</summary>
    public void NormalizeRow(ProblemImportSpreadsheetRow row, int index)
    {
        row.RowNumber = row.RowNumber <= 0 ? index + 2 : row.RowNumber;
        row.ProblemCode = row.ProblemCode?.Trim() ?? string.Empty;
        row.ExamType = NormalizeRequired(row.ExamType, "TQC");
        row.Title = row.Title?.Trim() ?? string.Empty;
        row.Description = row.Description?.Trim() ?? string.Empty;
        row.Status = NormalizeRequired(row.Status, "Draft");
        row.SolutionLanguage = NormalizeLanguage(row.SolutionLanguage);
        row.SolutionCode ??= string.Empty;
        row.TestInput = NormalizeTestInput(row.TestInput);
        row.ExpectedOutput = NormalizeExpectedOutput(row.ExpectedOutput);
        row.Difficulty = Math.Clamp(row.Difficulty, 1, 3);
        ApplyRowValidation(row);
    }

    /// <summary>只驗證單列、不改動欄位內容 - 供使用者編輯時即時驗證</summary>
    public void ValidateRow(ProblemImportSpreadsheetRow row) => ApplyRowValidation(row);

    /// <summary>彙整未通過驗證的列成驗證訊息</summary>
    public List<ProblemImportValidationIssue> BuildIssues(IEnumerable<ProblemImportSpreadsheetRow> rows)
    {
        return rows
            .Where(row => !row.IsValid)
            .Select(row => new ProblemImportValidationIssue(row.RowNumber, "Sheet", row.ValidationMessage, ProblemImportSeverity.Error))
            .ToList();
    }

    /// <summary>
    /// 驗證已存在記憶體中的表單列
    /// </summary>
    public ProblemImportPreviewResult ValidateSpreadsheetRows(IEnumerable<ProblemImportSpreadsheetRow> sourceRows)
    {
        var rows = sourceRows.ToList();
        NormalizeAndValidateRows(rows);

        var issues = BuildIssues(rows);

        return new ProblemImportPreviewResult
        {
            Rows = rows,
            Issues = issues
        };
    }

    /// <summary>
    /// 產生 CSV 模板內容
    /// </summary>
    public string BuildTemplateCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", SpreadsheetHeaders));
        builder.AppendLine(string.Join(",", new[]
        {
            "PYD101", "TQC", T("ImportSampleTitle"), T("ImportSampleDescription"), "1", "Draft", "Python", "print(\"hello world\")", "1", "True", "1 2", "3"
        }.Select(EscapeCsv)));
        builder.AppendLine(string.Join(",", new[]
        {
            "PYD101", "TQC", T("ImportSampleTitle"), T("ImportSampleDescription"), "1", "Draft", "Python", "print(\"hello world\")", "2", "False", "5 6", "11"
        }.Select(EscapeCsv)));
        return builder.ToString();
    }

    /// <summary>
    /// 解析TQC格式題目文件
    /// </summary>
    private async Task<Problem?> ImportProblemFromFileAsync(string filePath, string problemCode)
    {
        try
        {
            var existing = await _problemRepo.GetByCodeAsync(problemCode);
            var content = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
            var problem = ParseProblem(content, problemCode);
            if (problem == null)
            {
                return existing;
            }

            var testCases = ParseTestCases(content, existing?.ProblemId ?? 0);
            await _categoryRepo.EnsureExistsAsync(problem.ExamType);

            if (existing == null)
            {
                var savedProblem = await _problemRepo.AddAsync(problem);
                if (testCases.Count > 0)
                {
                    foreach (var testCase in testCases)
                    {
                        testCase.ProblemId = savedProblem.ProblemId;
                    }
                    await _testCaseRepo.AddMultipleAsync(testCases);
                }

                return savedProblem;
            }

            existing.Title = problem.Title;
            existing.Description = problem.Description;
            existing.ExamType = problem.ExamType;
            existing.Difficulty = problem.Difficulty;
            existing.Status = problem.Status;
            existing.SolutionLanguage = problem.SolutionLanguage;
            existing.SolutionCode = problem.SolutionCode;
            await _problemRepo.UpdateAsync(existing);

            if (testCases.Count > 0)
            {
                await _testCaseRepo.DeleteByProblemIdAsync(existing.ProblemId);
                foreach (var testCase in testCases)
                {
                    testCase.ProblemId = existing.ProblemId;
                }
                await _testCaseRepo.AddMultipleAsync(testCases);
            }

            return existing;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"導入 {problemCode} 失敗: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 解析TQC格式題目文件
    /// </summary>
    private Problem? ParseProblem(string content, string problemCode)
    {
        try
        {
            content = content.Replace("'''", string.Empty).Trim();

            var titleMatch = Regex.Match(content, @"TQC\+\s+程式語言Python\s+(\d+)\s+(.+?)$", RegexOptions.Multiline);
            if (!titleMatch.Success)
            {
                return null;
            }

            var difficulty = ExtractDifficulty(problemCode);
            return new Problem
            {
                ProblemCode = problemCode,
                Title = titleMatch.Groups[2].Value.Trim(),
                Description = ExtractDescription(content),
                ExamType = "TQC",
                Difficulty = difficulty,
                Status = "Active",
                SolutionLanguage = "Python",
                SolutionCode = string.Empty,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 根據題號提取難度等級
    /// </summary>
    private int ExtractDifficulty(string problemCode)
    {
        if (problemCode.Length > 3 && int.TryParse(problemCode.Substring(3), out var num))
        {
            if (num >= 400) return 3;
            if (num >= 200) return 2;
            return 1;
        }

        return 2;
    }

    /// <summary>
    /// 提取題目描述部分
    /// </summary>
    private string ExtractDescription(string content)
    {
        var match = Regex.Match(content, @"1\.\s*題目說明:(.*?)2\.\s*設計說明:", RegexOptions.Singleline);
        if (match.Success)
        {
            return match.Groups[1].Value.Trim();
        }

        return content.Substring(0, Math.Min(500, content.Length));
    }

    /// <summary>
    /// 從TQC文件解析測試案例
    /// </summary>
    private List<TestCase> ParseTestCases(string content, int problemId)
    {
        var testCases = new List<TestCase>();

        try
        {
            var exampleMatch = Regex.Match(content, @"範例輸入(.*?)範例輸出(.*?)($|''')", RegexOptions.Singleline);
            if (!exampleMatch.Success)
            {
                return testCases;
            }

            var inputText = exampleMatch.Groups[1].Value.Trim();
            var outputText = exampleMatch.Groups[2].Value.Trim();

            var inputs = inputText.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.None);
            var outputs = outputText.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.None);

            for (var i = 0; i < Math.Min(inputs.Length, outputs.Length); i++)
            {
                testCases.Add(new TestCase
                {
                    ProblemId = problemId,
                    Input = inputs[i].Trim(),
                    ExpectedOutput = outputs[i].Trim(),
                    IsExample = true,
                    OrderIndex = i
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"解析測試案例失敗: {ex.Message}");
        }

        return testCases;
    }

    /// <summary>
    /// 批量標記題目為Active狀態
    /// </summary>
    public async Task<int> ActivateProblemsAsync(string[] problemCodes)
    {
        var count = 0;
        foreach (var code in problemCodes)
        {
            var problem = await _problemRepo.GetByCodeAsync(code);
            if (problem != null && problem.Status != "Active")
            {
                problem.Status = "Active";
                await _problemRepo.UpdateAsync(problem);
                count++;
            }
        }

        return count;
    }

    /// <summary>檔案解析 (含 NPOI 讀取活頁簿) 在背景執行緒進行，避免凍結介面</summary>
    private Task<List<ProblemImportSpreadsheetRow>> ParseSpreadsheetAsync(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".csv" => Task.Run(() => ParseCsvRows(filePath)),
            ".xls" or ".xlsx" => Task.Run(() => ParseWorkbookRows(filePath)),
            _ => Task.FromException<List<ProblemImportSpreadsheetRow>>(new NotSupportedException(T("ImportBadFormat")))
        };
    }

    private static void EnsureFileSizeAllowed(string filePath)
    {
        if (new FileInfo(filePath).Length > MaxDownloadBytes)
        {
            throw new InvalidOperationException(string.Format(T("ImportFileTooBigFmt"), MaxDownloadBytes / 1024 / 1024));
        }
    }

    /// <summary>
    /// CSV 位元組轉文字：依 BOM 判斷 UTF-8 / UTF-16 / UTF-32，沒有 BOM 時以 UTF-8 解讀，
    /// 不是合法 UTF-8 則改用 Big5 (繁體中文 Excel 另存 CSV 的預設編碼)；都不符時丟出例外，不匯入亂碼
    /// </summary>
    private static string DecodeCsv(byte[] bytes)
    {
        var message = T("ImportBadEncoding");
        string text;
        try
        {
            using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
            text = reader.ReadToEnd();
        }
        catch (DecoderFallbackException)
        {
            try
            {
                text = CodePagesEncodingProvider.Instance
                    .GetEncoding(950, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!
                    .GetString(bytes);
                // Big5 解不開的位元組不會丟例外，而是變成 C1 控制字元或 U+F8F8
                if (text.AsSpan().IndexOfAnyInRange('\u0080', '\u009F') >= 0 || text.Contains('\uF8F8'))
                {
                    throw new InvalidOperationException(message);
                }
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidOperationException(message, ex);
            }
        }

        // 沒有 BOM 的 UTF-16 或二進位檔會含有 NUL
        if (text.Contains('\0'))
        {
            throw new InvalidOperationException(message);
        }

        return text;
    }

    private List<ProblemImportSpreadsheetRow> ParseCsvRows(string filePath)
    {
        EnsureFileSizeAllowed(filePath);
        var text = DecodeCsv(File.ReadAllBytes(filePath));

        var records = ReadCsvRecords(text).GetEnumerator();
        if (!records.MoveNext())
        {
            return new List<ProblemImportSpreadsheetRow>();
        }

        var headers = records.Current;
        // 移除標題列開頭可能殘留的 BOM
        if (headers.Length > 0 && headers[0] != null)
        {
            headers[0] = headers[0].TrimStart('\uFEFF');
        }

        var headerMap = BuildHeaderMap(headers);
        var rows = new List<ProblemImportSpreadsheetRow>();
        var rowNumber = 2;
        while (records.MoveNext())
        {
            if (rows.Count >= MaxSpreadsheetRows)
            {
                throw new InvalidOperationException(string.Format(T("ImportTooManyRowsFmt"), MaxSpreadsheetRows));
            }

            rows.Add(BuildRow(records.Current, headerMap, rowNumber));
            rowNumber++;
        }

        return rows;
    }

    /// <summary>
    /// 依 RFC 4180 切出 CSV 記錄：引號欄位內的逗號、換行與空白行都原樣保留 (含連續換行)，
    /// "" 代表一個引號；引號外的空白行略過。引號沒有結尾時丟出含行號的例外。
    /// (不使用 TextFieldParser：它會吞掉引號欄位內的空白行，讓期望輸出少一行而判錯)
    /// </summary>
    internal static IEnumerable<string[]> ReadCsvRecords(string text)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var fieldWasQuoted = false;
        var line = 1;
        var quoteStartLine = 0;
        var i = 0;

        bool RecordIsBlank() => fields.Count == 0 && field.Length == 0 && !fieldWasQuoted;

        while (i < text.Length)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }

                    inQuotes = false;
                    i++;
                    continue;
                }

                if (c == '\n')
                {
                    line++;
                }

                field.Append(c);
                i++;
                continue;
            }

            switch (c)
            {
                case '"' when field.Length == 0 && !fieldWasQuoted:
                    inQuotes = true;
                    fieldWasQuoted = true;
                    quoteStartLine = line;
                    i++;
                    break;
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    fieldWasQuoted = false;
                    i++;
                    break;
                case '\r':
                case '\n':
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    i++;
                    line++;
                    if (!RecordIsBlank())
                    {
                        fields.Add(field.ToString());
                        yield return fields.ToArray();
                    }

                    fields = new List<string>();
                    field.Clear();
                    fieldWasQuoted = false;
                    break;
                default:
                    field.Append(c);
                    i++;
                    break;
            }
        }

        if (inQuotes)
        {
            throw new InvalidOperationException(string.Format(T("ImportCsvQuoteFmt"), quoteStartLine));
        }

        if (!RecordIsBlank())
        {
            fields.Add(field.ToString());
            yield return fields.ToArray();
        }
    }

    private List<ProblemImportSpreadsheetRow> ParseWorkbookRows(string filePath)
    {
        EnsureFileSizeAllowed(filePath);
        using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        IWorkbook? workbook = null;
        try
        {
            if (Path.GetExtension(filePath).Equals(".xls", StringComparison.OrdinalIgnoreCase))
            {
                var fileSystem = new POIFSFileSystem(stream);
                EnsureStreamsComplete(fileSystem);
                workbook = new HSSFWorkbook(fileSystem);
            }
            else
            {
                EnsureUncompressedSizeAllowed(stream);
                workbook = new XSSFWorkbook(stream);
            }

            return ReadWorkbookRows(workbook);
        }
        catch (Exception ex) when (ex is not SpreadsheetLimitException)
        {
            // NPOI 對損毀檔案會丟出各種內部例外 (索引超出範圍、ZipException...)，統一成看得懂的訊息
            throw new InvalidOperationException(T("ImportBadWorkbook"), ex);
        }
        finally
        {
            (workbook as IDisposable)?.Dispose();
        }
    }

    private sealed class SpreadsheetLimitException(string message) : InvalidOperationException(message);

    /// <summary>XLS 損毀時，串流宣告的大小可能超過實際的區塊鏈，NPOI 讀到結尾會無限迴圈 (畫面永遠停在解析中)，因此先核對</summary>
    private static void EnsureStreamsComplete(POIFSFileSystem fileSystem)
    {
        var entries = fileSystem.Root.Entries;
        while (entries.MoveNext())
        {
            if (entries.Current is not DocumentNode node)
            {
                continue;
            }

            long available = 0;
            var blocks = new NPOIFSDocument(node).GetBlockIterator();
            while (available < node.Size && blocks.MoveNext())
            {
                available += blocks.Current.Remaining();
            }

            if (available < node.Size)
            {
                throw new InvalidDataException("XLS 串流長度與宣告不符");
            }
        }
    }

    /// <summary>XLSX 是 ZIP：先實際解壓計數 (不信任檔頭宣告的大小)，超過上限就不交給 NPOI 展開，避免壓縮炸彈耗盡記憶體</summary>
    private static void EnsureUncompressedSizeAllowed(Stream stream)
    {
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
        {
            var buffer = new byte[81920];
            long total = 0;
            foreach (var entry in archive.Entries)
            {
                using var content = entry.Open();
                int read;
                while ((read = content.Read(buffer)) > 0)
                {
                    total += read;
                    if (total > MaxUncompressedBytes)
                    {
                        throw new SpreadsheetLimitException(string.Format(T("ImportUnzippedTooBigFmt"), MaxUncompressedBytes / 1024 / 1024));
                    }
                }
            }
        }

        stream.Position = 0;
    }

    private List<ProblemImportSpreadsheetRow> ReadWorkbookRows(IWorkbook workbook)
    {
        if (workbook.NumberOfSheets == 0)
        {
            return new List<ProblemImportSpreadsheetRow>();
        }

        var sheet = workbook.GetSheetAt(0);
        if (sheet == null)
        {
            return new List<ProblemImportSpreadsheetRow>();
        }

        var headerRow = sheet.GetRow(sheet.FirstRowNum);
        if (headerRow == null)
        {
            return new List<ProblemImportSpreadsheetRow>();
        }

        var headers = new List<string>();
        for (var cellIndex = 0; cellIndex < headerRow.LastCellNum; cellIndex++)
        {
            headers.Add(GetCellValue(headerRow.GetCell(cellIndex)));
        }

        var headerMap = BuildHeaderMap(headers.ToArray());
        // 只讀到最後一個有標題的欄位，右側遠處的零星儲存格不會讓每列都掃過上萬欄
        var columnCount = headerMap.Count == 0 ? 0 : headerMap.Values.Max() + 1;
        var rows = new List<ProblemImportSpreadsheetRow>();

        for (var rowIndex = sheet.FirstRowNum + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
        {
            var row = sheet.GetRow(rowIndex);
            if (row == null)
            {
                continue;
            }

            if (rows.Count >= MaxSpreadsheetRows)
            {
                throw new SpreadsheetLimitException(string.Format(T("ImportTooManyRowsFmt"), MaxSpreadsheetRows));
            }

            // 從第 0 欄起讀取，欄位位置才會與標題列對齊 (FirstCellNum 會略過前面的空欄)
            var fields = new List<string>();
            for (var cellIndex = 0; cellIndex < Math.Min(row.LastCellNum, columnCount); cellIndex++)
            {
                fields.Add(GetCellValue(row.GetCell(cellIndex)));
            }

            if (fields.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            rows.Add(BuildRow(fields.ToArray(), headerMap, rowIndex + 1));
        }

        return rows;
    }

    private Dictionary<string, int> BuildHeaderMap(string[] headers)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < headers.Length; index++)
        {
            var header = NormalizeText(headers[index]);
            if (string.IsNullOrWhiteSpace(header))
            {
                continue;
            }

            var canonical = ResolveCanonicalHeader(header);
            if (!map.ContainsKey(canonical))
            {
                map[canonical] = index;
            }
        }

        return map;
    }

    private string ResolveCanonicalHeader(string header)
    {
        foreach (var pair in HeaderAliases)
        {
            if (pair.Value.Any(alias => string.Equals(NormalizeText(alias), header, StringComparison.OrdinalIgnoreCase)))
            {
                return pair.Key;
            }
        }

        return header;
    }

    private ProblemImportSpreadsheetRow BuildRow(string[] fields, IReadOnlyDictionary<string, int> headerMap, int rowNumber)
    {
        string GetRawValue(string header) =>
            headerMap.TryGetValue(header, out var index) && index < fields.Length ? fields[index] : string.Empty;

        string GetValue(string header) => GetRawValue(header).Trim();

        var row = new ProblemImportSpreadsheetRow
        {
            RowNumber = rowNumber,
            ProblemCode = GetValue("ProblemCode"),
            ExamType = NormalizeRequired(GetValue("ExamType"), "TQC"),
            Title = GetValue("Title"),
            Description = GetValue("Description"),
            Difficulty = ParseDifficulty(GetValue("Difficulty")),
            Status = NormalizeRequired(GetValue("Status"), "Draft"),
            SolutionLanguage = NormalizeRequired(GetValue("SolutionLanguage"), "Python"),
            SolutionCode = GetValue("SolutionCode"),
            OrderIndex = ParseInteger(GetValue("OrderIndex"), rowNumber - 1),
            IsExample = ParseBoolean(GetValue("IsExample"), true),
            TestInput = NormalizeTestInput(GetRawValue("TestInput")),
            ExpectedOutput = NormalizeExpectedOutput(GetRawValue("ExpectedOutput"))
        };

        ApplyRowValidation(row);
        return row;
    }

    private void NormalizeAndValidateRows(List<ProblemImportSpreadsheetRow> rows)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            NormalizeRow(rows[index], index);
        }
    }

    private void ApplyRowValidation(ProblemImportSpreadsheetRow row)
    {
        var issues = ValidateSpreadsheetRow(row);
        row.IsValid = !issues.Any(issue => issue.Severity == ProblemImportSeverity.Error);
        row.ValidationMessage = issues.Count == 0
            ? string.Empty
            : string.Join(T("ImportIssueSeparator"), issues.Select(issue => issue.Message));
    }

    private List<ProblemImportValidationIssue> ValidateSpreadsheetRow(ProblemImportSpreadsheetRow row)
    {
        var issues = new List<ProblemImportValidationIssue>();

        if (string.IsNullOrWhiteSpace(row.ProblemCode))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "ProblemCode", T("ImportNoCode"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(row.ExamType))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "ExamType", T("ImportNoExamType"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(row.Title))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "Title", T("ImportNoTitle"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(row.Description))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "Description", T("ImportNoDescription"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(row.TestInput))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "TestInput", T("ImportNoTestInput"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(row.ExpectedOutput))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "ExpectedOutput", T("ImportNoExpected"), ProblemImportSeverity.Error));
        }

        if (row.Difficulty < 1 || row.Difficulty > 3)
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "Difficulty", T("ImportBadRowDifficulty"), ProblemImportSeverity.Error));
        }

        if (!EditorLanguages.All.Contains(row.SolutionLanguage))
        {
            issues.Add(new ProblemImportValidationIssue(row.RowNumber, "SolutionLanguage",
                string.Format(T("ImportBadLanguageFmt"), row.SolutionLanguage, string.Join(T("ImportListSeparator"), EditorLanguages.All)), ProblemImportSeverity.Warning));
        }

        return issues;
    }

    private async Task<(Problem, int)> UpsertProblemAsync(ProblemImportFormModel form)
    {
        // 前一次儲存失敗或其他匯入可能留下過期的追蹤實體，先清空再讀取
        _dbContext.ChangeTracker.Clear();
        var codes = CodeVariants(new[] { form.ProblemCode });
        var existing = await _dbContext.Problems
            .Include(problem => problem.TestCases)
            .Where(problem => codes.Contains(problem.ProblemCode.ToUpper()) || codes.Contains(problem.ProblemCode))
            .OrderByDescending(problem => problem.ProblemCode == form.ProblemCode)
            .FirstOrDefaultAsync();
        var testCaseCount = form.TestCases?.Count ?? 0;
        await _categoryRepo.EnsureExistsAsync(form.ExamType);

        // 題目與測試資料同一個交易：中途失敗時自動回滾，不會留下沒有測資的題目
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        if (existing == null)
        {
            var problem = new Problem
            {
                ProblemCode = form.ProblemCode,
                ExamType = form.ExamType,
                Title = form.Title,
                Description = form.Description,
                Difficulty = form.Difficulty,
                Status = string.IsNullOrWhiteSpace(form.Status) ? "Draft" : form.Status,
                SolutionLanguage = string.IsNullOrWhiteSpace(form.SolutionLanguage) ? "Python" : form.SolutionLanguage,
                SolutionCode = form.SolutionCode ?? string.Empty,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            var saved = await _problemRepo.AddAsync(problem);
            await InsertTestCasesAsync(saved.ProblemId, form.TestCases);
            await transaction.CommitAsync();
            return (saved, testCaseCount);
        }

        existing.ExamType = form.ExamType;
        existing.Title = form.Title;
        existing.Description = form.Description;
        existing.Difficulty = form.Difficulty;
        existing.Status = string.IsNullOrWhiteSpace(form.Status) ? existing.Status : form.Status;
        existing.SolutionLanguage = string.IsNullOrWhiteSpace(form.SolutionLanguage) ? existing.SolutionLanguage : form.SolutionLanguage;
        existing.SolutionCode = form.SolutionCode ?? string.Empty;
        await _problemRepo.UpdateAsync(existing);

        await _testCaseRepo.DeleteByProblemIdAsync(existing.ProblemId);
        await InsertTestCasesAsync(existing.ProblemId, form.TestCases);
        await transaction.CommitAsync();
        return (existing, testCaseCount);
    }

    private async Task InsertTestCasesAsync(int problemId, IEnumerable<ProblemImportTestCaseModel>? testCases)
    {
        var entities = new List<TestCase>();
        if (testCases != null)
        {
            entities.AddRange(testCases.Select(testCase => new TestCase
            {
                ProblemId = problemId,
                Input = testCase.Input,
                ExpectedOutput = testCase.ExpectedOutput,
                IsExample = testCase.IsExample,
                OrderIndex = testCase.OrderIndex
            }));
        }

        if (entities.Count > 0)
        {
            await _testCaseRepo.AddMultipleAsync(entities);
        }
    }

    private List<ProblemImportValidationIssue> ValidateSingleProblem(ProblemImportFormModel form)
    {
        var issues = new List<ProblemImportValidationIssue>();

        if (string.IsNullOrWhiteSpace(form.ProblemCode))
        {
            issues.Add(new ProblemImportValidationIssue(1, "ProblemCode", T("ImportNoCode"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(form.ExamType))
        {
            issues.Add(new ProblemImportValidationIssue(1, "ExamType", T("ImportNoExamType"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(form.Title))
        {
            issues.Add(new ProblemImportValidationIssue(1, "Title", T("ImportNoTitle"), ProblemImportSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(form.Description))
        {
            issues.Add(new ProblemImportValidationIssue(1, "Description", T("ImportNoDescription"), ProblemImportSeverity.Error));
        }

        if (form.Difficulty < 1 || form.Difficulty > 3)
        {
            issues.Add(new ProblemImportValidationIssue(1, "Difficulty", T("ImportBadDifficulty"), ProblemImportSeverity.Error));
        }

        if (form.TestCases == null || form.TestCases.Count == 0)
        {
            issues.Add(new ProblemImportValidationIssue(1, "TestCases", T("ImportNoTestCases"), ProblemImportSeverity.Error));
        }
        else
        {
            foreach (var testCase in form.TestCases.Select((value, index) => (value, index)))
            {
                var rowNumber = testCase.index + 1;
                if (string.IsNullOrWhiteSpace(testCase.value.Input))
                {
                    issues.Add(new ProblemImportValidationIssue(rowNumber, "TestInput", T("ImportNoTestInput"), ProblemImportSeverity.Error));
                }

                if (string.IsNullOrWhiteSpace(testCase.value.ExpectedOutput))
                {
                    issues.Add(new ProblemImportValidationIssue(rowNumber, "ExpectedOutput", T("ImportNoExpected"), ProblemImportSeverity.Error));
                }
            }
        }

        return issues;
    }

    private int ParseDifficulty(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 1;
        }

        var normalized = NormalizeText(value);
        return normalized switch
        {
            "1" or "簡單" => 1,
            "2" or "中等" or "中級" => 2,
            "3" or "困難" => 3,
            _ when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => Math.Clamp(parsed, 1, 3),
            _ => 1
        };
    }

    private bool ParseBoolean(string value, bool defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        var normalized = NormalizeText(value).ToLowerInvariant();
        return normalized switch
        {
            "true" or "1" or "yes" or "y" or "是" or "對" => true,
            "false" or "0" or "no" or "n" or "否" or "不是" => false,
            _ when bool.TryParse(value, out var parsed) => parsed,
            _ => defaultValue
        };
    }

    private int ParseInteger(string value, int defaultValue)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : defaultValue;
    }

    /// <summary>
    /// 測試輸入：換行統一為 \n，只去除結尾換行。開頭的空白行與空白可能就是測資本身 (例如空字串)，不可去除
    /// </summary>
    private static string NormalizeTestInput(string? value) => UnifyNewLines(value).TrimEnd('\n');

    /// <summary>期望輸出：去除開頭空白行與結尾空白 (判題時實際輸出也會去除)，保留第一行縮排讓圖形範例顯示正確</summary>
    private static string NormalizeExpectedOutput(string? value) =>
        Regex.Replace(UnifyNewLines(value).TrimEnd(), @"\A(?:[^\S\n]*\n)+", string.Empty);

    private static string UnifyNewLines(string? value) =>
        (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');

    private string NormalizeRequired(string value, string defaultValue)
    {
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
    }

    private string NormalizeText(string value)
    {
        return value.Trim().Replace(" ", string.Empty).Replace("\t", string.Empty);
    }

    private string GetCellValue(ICell? cell)
    {
        if (cell == null)
        {
            return string.Empty;
        }

        return cell.CellType switch
        {
            CellType.Boolean => cell.BooleanCellValue ? "True" : "False",
            CellType.Numeric => DateUtil.IsCellDateFormatted(cell)
                ? $"{cell.DateCellValue:yyyy-MM-dd HH:mm:ss}"
                : FormatNumber(cell.NumericCellValue),
            CellType.Formula => GetFormulaValue(cell),
            CellType.String => cell.StringCellValue,
            CellType.Blank => string.Empty,
            _ => cell.ToString() ?? string.Empty
        };
    }

    private string GetFormulaValue(ICell cell)
    {
        // 程式產生、從未在 Excel 計算過的公式沒有快取值，NPOI 會回報 0；視為空白讓驗證擋下，不匯入錯誤答案
        if (cell is XSSFCell xssfCell && string.IsNullOrEmpty(xssfCell.GetRawValue()))
        {
            return string.Empty;
        }

        return cell.CachedFormulaResultType switch
        {
            CellType.Boolean => cell.BooleanCellValue ? "True" : "False",
            CellType.Numeric => FormatNumber(cell.NumericCellValue),
            CellType.String => cell.StringCellValue ?? string.Empty,
            _ => string.Empty
        };
    }

    /// <summary>數值轉文字：避免 1E+15、1E-05 這類科學記號 (答案會與程式輸出不符)，極大或極小值才保留</summary>
    private static string FormatNumber(double value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        if (!text.Contains('E') || Math.Abs(value) is >= 1e28 or < 1e-15)
        {
            return text;
        }

        return Math.Abs(value) >= 1
            ? value.ToString("F0", CultureInfo.InvariantCulture)
            : ((decimal)value).ToString(CultureInfo.InvariantCulture);
    }

    private string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    /// <summary>
    /// 查詢既有題目用的代碼寫法 (原樣、大寫、小寫)。SQLite 的 upper() 只轉換 ASCII，
    /// 只比對大寫會找不到含全形或重音字母的既有題目，重新匯入時就違反唯一索引
    /// </summary>
    private static List<string> CodeVariants(IEnumerable<string> codes) =>
        codes.SelectMany(code => new[] { code, code.ToUpperInvariant(), code.ToLowerInvariant() }).Distinct().ToList();

    private string NormalizeProblemCode(string problemCode)
    {
        return problemCode.Trim().ToUpperInvariant();
    }
}