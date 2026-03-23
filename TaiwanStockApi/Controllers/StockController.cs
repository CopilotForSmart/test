using Microsoft.AspNetCore.Mvc;
using TaiwanStockApi.Models;
using TaiwanStockApi.Services;

namespace TaiwanStockApi.Controllers;

/// <summary>
/// 台灣股票行情 API
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class StockController : ControllerBase
{
    private readonly IStockService _stockService;
    private readonly ILogger<StockController> _logger;

    public StockController(IStockService stockService, ILogger<StockController> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    /// <summary>
    /// 依股票代號或名稱查詢股價
    /// </summary>
    /// <param name="query">股票代號 (如: 2330) 或股票名稱 (如: 台積電)</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>股票行情資訊</returns>
    /// <response code="200">查詢成功</response>
    /// <response code="400">查詢參數無效</response>
    /// <response code="404">找不到股票資料</response>
    [HttpGet("{query}")]
    [ProducesResponseType(typeof(ApiResponse<List<StockInfo>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStock(
        [FromRoute] string query,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest(ApiResponse<object>.Fail("請輸入股票代號或名稱"));

        _logger.LogInformation("查詢股票: {Query}", query);

        try
        {
            var stocks = await _stockService.GetStockAsync(query, cancellationToken);
            if (stocks.Count == 0)
                return NotFound(ApiResponse<object>.Fail($"找不到股票「{query}」的資料，請確認代號或名稱是否正確"));

            return Ok(ApiResponse<List<StockInfo>>.Ok(stocks));
        }
        catch (OperationCanceledException)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查詢股票時發生錯誤: {Query}", query);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.Fail("查詢時發生錯誤，請稍後再試"));
        }
    }

    /// <summary>
    /// 依股票代號或名稱查詢股價 (Query String 版本)
    /// </summary>
    /// <param name="query">股票代號 (如: 2330) 或股票名稱 (如: 台積電)</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>股票行情資訊</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<StockInfo>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SearchStock(
        [FromQuery] string query,
        CancellationToken cancellationToken)
    {
        return await GetStock(query, cancellationToken);
    }
}
