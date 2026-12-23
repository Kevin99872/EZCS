using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace B3.Data;

/// <summary>Repository 共用的存檔方式</summary>
internal static class DbContextExtensions
{
    /// <summary>
    /// 存檔；失敗時把未寫入的變更移出追蹤再丟出原例外
    /// 頁面會長時間共用同一個 DbContext，失敗的資料若留在追蹤中，之後每次存檔都會連同它一起重試而全部失敗 (或重複寫入)
    /// </summary>
    public static async Task SaveOrDiscardAsync(this DbContext context)
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch
        {
            foreach (var entry in context.ChangeTracker.Entries().Where(e => e.State != EntityState.Unchanged).ToList())
            {
                entry.State = EntityState.Detached;
            }

            throw;
        }
    }
}
