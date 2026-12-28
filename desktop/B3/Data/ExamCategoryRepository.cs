using Microsoft.EntityFrameworkCore;
using B3.Localization;
using B3.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B3.Data;

/// <summary>
/// 考試種類 Repository - 存取 catalog.db 的考試種類目錄
/// </summary>
public class ExamCategoryRepository
{
    private readonly ExamCatalogDbContext _context;

    public ExamCategoryRepository(ExamCatalogDbContext context)
    {
        _context = context;
    }

    /// <summary>依排序取得所有考試種類</summary>
    public async Task<List<ExamCategory>> GetAllOrderedAsync()
    {
        return await _context.ExamCategories
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
    }

    /// <summary>依考試種類代碼取得單筆 (找不到回傳 null)</summary>
    public async Task<ExamCategory?> GetByExamTypeAsync(string examType)
    {
        return await _context.ExamCategories
            .FirstOrDefaultAsync(c => c.ExamType == examType);
    }

    /// <summary>自動建立卡片時寫入的說明 (固定以中文存放，顯示時再依介面語言轉換)</summary>
    private static string AutoDescription(string examType) => $"由匯入的題庫「{examType}」自動建立。";

    /// <summary>卡片要顯示的說明：自動產生的說明依介面語言顯示，其餘原樣返回</summary>
    public static string DisplayDescription(ExamCategory category) =>
        category.Description == AutoDescription(category.ExamType)
            ? string.Format(LocalizationService.T("BankAutoDescFmt"), category.ExamType)
            : category.Description;

    /// <summary>
    /// 若指定的考試種類尚無目錄卡片資料，動態建立一筆最基本的卡片
    /// (供匯入題庫時自動呼叫，讓新題庫能自動出現在首頁，而不需要寫死預設清單)
    /// </summary>
    public async Task EnsureExistsAsync(string examType)
    {
        if (string.IsNullOrWhiteSpace(examType))
        {
            return;
        }

        var existing = await GetByExamTypeAsync(examType);
        if (existing != null)
        {
            return;
        }

        var hasAny = await _context.ExamCategories.AnyAsync();
        var nextSortOrder = hasAny
            ? await _context.ExamCategories.MaxAsync(c => c.SortOrder) + 1
            : 0;

        _context.ExamCategories.Add(new ExamCategory
        {
            ExamType = examType,
            Title = examType,
            Description = AutoDescription(examType),
            Tag = string.Empty,
            IsHot = false,
            DurationMinutes = 60,
            SortOrder = nextSortOrder
        });

        try
        {
            await _context.SaveOrDiscardAsync();
        }
        catch (DbUpdateException) when (_context.ExamCategories.Any(c => c.ExamType == examType))
        {
            // 查詢後、寫入前已被另一個頁面 (首頁 / 匯入) 建立，結果相同，不算失敗
        }
    }
}
