using System.Text.Json;
using System.Text.Json.Serialization;
using TaiwanStockApi.Models;

namespace TaiwanStockApi.Services;

/// <summary>
/// 台灣證券交易所 (TWSE) 股票服務
/// </summary>
public class TwseStockService : IStockService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TwseStockService> _logger;

    // TWSE OpenAPI - 上市個股日收盤行情 (全部)
    private const string TwseAllStocksUrl = "https://openapi.twse.com.tw/v1/exchangeReport/STOCK_DAY_ALL";
    // TPEX OpenAPI - 上櫃個股行情 (全部)
    private const string TpexAllStocksUrl = "https://www.tpex.org.tw/openapi/v1/tpex_mainboard_quotes";
    // TWSE 即時行情
    private const string TwseRealtimeUrl = "https://mis.twse.com.tw/stock/api/getStockInfo.jsp?ex_ch={0}&json=1&delay=0";

    public TwseStockService(HttpClient httpClient, ILogger<TwseStockService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<List<StockInfo>> GetStockAsync(string query, CancellationToken cancellationToken = default)
    {
        query = query.Trim();

        // 判斷是否為純數字代號
        bool isCode = query.All(char.IsDigit);

        if (isCode)
        {
            // 直接查詢即時行情 (先試上市, 再試上櫃)
            var result = await GetRealtimeStockAsync(query, cancellationToken);
            if (result.Count > 0)
                return result;
        }

        // 查詢上市股票清單
        var twseStocks = await SearchTwseStocksAsync(query, cancellationToken);
        if (twseStocks.Count > 0)
            return twseStocks;

        // 查詢上櫃股票清單
        var tpexStocks = await SearchTpexStocksAsync(query, cancellationToken);
        return tpexStocks;
    }

    private async Task<List<StockInfo>> GetRealtimeStockAsync(string code, CancellationToken cancellationToken)
    {
        // 先試上市 (tse), 再試上櫃 (otc)
        var exchanges = new[] { "tse", "otc" };
        foreach (var ex in exchanges)
        {
            var exCh = $"{ex}_{code}.tw";
            var url = string.Format(TwseRealtimeUrl, exCh);
            try
            {
                var response = await _httpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode) continue;

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("msgArray", out var msgArray)) continue;
                if (msgArray.GetArrayLength() == 0) continue;

                var item = msgArray[0];
                var stockInfo = ParseRealtimeStock(item);
                if (stockInfo is not null)
                    return [stockInfo];
            }
            catch (Exception realtimeEx)
            {
                _logger.LogWarning(realtimeEx, "即時行情查詢失敗: {Code} {Exchange}", code, ex);
            }
        }
        return [];
    }

    private static StockInfo? ParseRealtimeStock(JsonElement item)
    {
        var code = GetStringProp(item, "c");
        var name = GetStringProp(item, "n");
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(name))
            return null;

        var currentPriceStr = GetStringProp(item, "z");   // 最新成交價
        var openPriceStr = GetStringProp(item, "o");       // 開盤
        var highPriceStr = GetStringProp(item, "h");       // 最高
        var lowPriceStr = GetStringProp(item, "l");        // 最低
        var prevCloseStr = GetStringProp(item, "y");       // 昨日收盤
        var volumeStr = GetStringProp(item, "v");          // 成交量 (千股)
        var timeStr = GetStringProp(item, "t");            // 時間
        var dateStr = GetStringProp(item, "d");            // 日期

        decimal? currentPrice = ParseDecimal(currentPriceStr);
        decimal? prevClose = ParseDecimal(prevCloseStr);
        decimal? change = null;
        decimal? changePercent = null;

        if (currentPrice.HasValue && prevClose.HasValue && prevClose.Value != 0)
        {
            change = currentPrice.Value - prevClose.Value;
            changePercent = Math.Round(change.Value / prevClose.Value * 100, 2);
        }

        long? volume = null;
        if (long.TryParse(volumeStr, out var v))
            volume = v;

        return new StockInfo
        {
            Code = code,
            Name = name,
            CurrentPrice = currentPrice,
            OpenPrice = ParseDecimal(openPriceStr),
            HighPrice = ParseDecimal(highPriceStr),
            LowPrice = ParseDecimal(lowPriceStr),
            PreviousClose = prevClose,
            Change = change,
            ChangePercent = changePercent,
            Volume = volume,
            DataTime = !string.IsNullOrEmpty(dateStr) && !string.IsNullOrEmpty(timeStr)
                ? $"{dateStr} {timeStr}"
                : dateStr
        };
    }

    private async Task<List<StockInfo>> SearchTwseStocksAsync(string query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync(TwseAllStocksUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var stocks = JsonSerializer.Deserialize<List<TwseStockDayDto>>(json, JsonOptions);
            if (stocks is null) return [];

            var matched = stocks.Where(s =>
                s.Code.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                s.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return matched.Select(s => new StockInfo
            {
                Code = s.Code,
                Name = s.Name,
                CurrentPrice = ParseDecimal(s.ClosingPrice),
                OpenPrice = ParseDecimal(s.OpeningPrice),
                HighPrice = ParseDecimal(s.HighestPrice),
                LowPrice = ParseDecimal(s.LowestPrice),
                Change = ParseDecimal(s.Change),
                Volume = ParseLong(s.TradeVolume),
                DataTime = s.Date
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "查詢 TWSE 股票清單失敗: {Query}", query);
            return [];
        }
    }

    private async Task<List<StockInfo>> SearchTpexStocksAsync(string query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync(TpexAllStocksUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var stocks = JsonSerializer.Deserialize<List<TpexStockDto>>(json, JsonOptions);
            if (stocks is null) return [];

            var matched = stocks.Where(s =>
                s.SecuritiesCompanyCode.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                s.CompanyName.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return matched.Select(s => new StockInfo
            {
                Code = s.SecuritiesCompanyCode,
                Name = s.CompanyName,
                CurrentPrice = ParseDecimal(s.Close),
                OpenPrice = ParseDecimal(s.Open),
                HighPrice = ParseDecimal(s.High),
                LowPrice = ParseDecimal(s.Low),
                Change = ParseDecimal(s.Change),
                Volume = ParseLong(s.TradingShares),
                DataTime = s.Date
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "查詢 TPEX 股票清單失敗: {Query}", query);
            return [];
        }
    }

    private static string? GetStringProp(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var prop))
            return prop.GetString();
        return null;
    }

    private static decimal? ParseDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value == "--" || value == "-")
            return null;
        return decimal.TryParse(value, out var d) ? d : null;
    }

    private static long? ParseLong(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value == "--")
            return null;
        // Remove comma separators
        value = value.Replace(",", "");
        return long.TryParse(value, out var l) ? l : null;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // TWSE OpenAPI DTO
    private sealed class TwseStockDayDto
    {
        [JsonPropertyName("Code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("Name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("TradeVolume")]
        public string? TradeVolume { get; set; }

        [JsonPropertyName("OpeningPrice")]
        public string? OpeningPrice { get; set; }

        [JsonPropertyName("HighestPrice")]
        public string? HighestPrice { get; set; }

        [JsonPropertyName("LowestPrice")]
        public string? LowestPrice { get; set; }

        [JsonPropertyName("ClosingPrice")]
        public string? ClosingPrice { get; set; }

        [JsonPropertyName("Change")]
        public string? Change { get; set; }

        [JsonPropertyName("Date")]
        public string? Date { get; set; }
    }

    // TPEX OpenAPI DTO
    private sealed class TpexStockDto
    {
        [JsonPropertyName("SecuritiesCompanyCode")]
        public string SecuritiesCompanyCode { get; set; } = string.Empty;

        [JsonPropertyName("CompanyName")]
        public string CompanyName { get; set; } = string.Empty;

        [JsonPropertyName("TradingShares")]
        public string? TradingShares { get; set; }

        [JsonPropertyName("Open")]
        public string? Open { get; set; }

        [JsonPropertyName("High")]
        public string? High { get; set; }

        [JsonPropertyName("Low")]
        public string? Low { get; set; }

        [JsonPropertyName("Close")]
        public string? Close { get; set; }

        [JsonPropertyName("Change")]
        public string? Change { get; set; }

        [JsonPropertyName("Date")]
        public string? Date { get; set; }
    }
}
