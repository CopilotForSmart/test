using TaiwanStockApi.Models;

namespace TaiwanStockApi.Services;

/// <summary>
/// 股票服務介面
/// </summary>
public interface IStockService
{
    /// <summary>
    /// 依股票代號或名稱查詢股價
    /// </summary>
    /// <param name="query">股票代號或名稱</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>股票資訊清單</returns>
    Task<List<StockInfo>> GetStockAsync(string query, CancellationToken cancellationToken = default);
}
