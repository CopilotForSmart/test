namespace TaiwanStockApi.Models;

/// <summary>
/// 股票資訊
/// </summary>
public class StockInfo
{
    /// <summary>
    /// 股票代號
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// 股票名稱
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 最新成交價
    /// </summary>
    public decimal? CurrentPrice { get; set; }

    /// <summary>
    /// 開盤價
    /// </summary>
    public decimal? OpenPrice { get; set; }

    /// <summary>
    /// 最高價
    /// </summary>
    public decimal? HighPrice { get; set; }

    /// <summary>
    /// 最低價
    /// </summary>
    public decimal? LowPrice { get; set; }

    /// <summary>
    /// 昨日收盤價
    /// </summary>
    public decimal? PreviousClose { get; set; }

    /// <summary>
    /// 漲跌幅 (%)
    /// </summary>
    public decimal? ChangePercent { get; set; }

    /// <summary>
    /// 漲跌價差
    /// </summary>
    public decimal? Change { get; set; }

    /// <summary>
    /// 成交量 (張)
    /// </summary>
    public long? Volume { get; set; }

    /// <summary>
    /// 資料時間
    /// </summary>
    public string? DataTime { get; set; }
}
