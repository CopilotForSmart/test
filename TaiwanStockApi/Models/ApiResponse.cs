namespace TaiwanStockApi.Models;

/// <summary>
/// API 回應包裝
/// </summary>
/// <typeparam name="T">資料型別</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 訊息
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 資料
    /// </summary>
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "成功") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message) =>
        new() { Success = false, Message = message };
}
