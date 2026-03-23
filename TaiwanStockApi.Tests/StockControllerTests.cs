using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaiwanStockApi.Controllers;
using TaiwanStockApi.Models;
using TaiwanStockApi.Services;

namespace TaiwanStockApi.Tests;

public class StockControllerTests
{
    private readonly Mock<IStockService> _mockService;
    private readonly StockController _controller;

    public StockControllerTests()
    {
        _mockService = new Mock<IStockService>();
        _controller = new StockController(_mockService.Object, NullLogger<StockController>.Instance);
    }

    [Fact]
    public async Task GetStock_WithValidCode_ReturnsOk()
    {
        // Arrange
        var stocks = new List<StockInfo>
        {
            new()
            {
                Code = "2330",
                Name = "台積電",
                CurrentPrice = 950m,
                OpenPrice = 940m,
                HighPrice = 960m,
                LowPrice = 935m,
                PreviousClose = 945m,
                Change = 5m,
                ChangePercent = 0.53m,
                Volume = 25000,
                DataTime = "2024-01-15 09:30:00"
            }
        };
        _mockService.Setup(s => s.GetStockAsync("2330", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stocks);

        // Act
        var result = await _controller.GetStock("2330", CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<ApiResponse<List<StockInfo>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Single(response.Data!);
        Assert.Equal("2330", response.Data![0].Code);
        Assert.Equal("台積電", response.Data![0].Name);
        Assert.Equal(950m, response.Data![0].CurrentPrice);
    }

    [Fact]
    public async Task GetStock_WithStockName_ReturnsOk()
    {
        // Arrange
        var stocks = new List<StockInfo>
        {
            new() { Code = "2330", Name = "台積電", CurrentPrice = 950m }
        };
        _mockService.Setup(s => s.GetStockAsync("台積電", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stocks);

        // Act
        var result = await _controller.GetStock("台積電", CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<ApiResponse<List<StockInfo>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("台積電", response.Data![0].Name);
    }

    [Fact]
    public async Task GetStock_WhenNotFound_Returns404()
    {
        // Arrange
        _mockService.Setup(s => s.GetStockAsync("9999", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var result = await _controller.GetStock("9999", CancellationToken.None);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        var response = Assert.IsType<ApiResponse<object>>(notFoundResult.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task GetStock_WithEmptyQuery_Returns400()
    {
        // Act
        var result = await _controller.GetStock("   ", CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var response = Assert.IsType<ApiResponse<object>>(badRequest.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task SearchStock_WithQueryString_ReturnsOk()
    {
        // Arrange
        var stocks = new List<StockInfo>
        {
            new() { Code = "2454", Name = "聯發科", CurrentPrice = 1200m }
        };
        _mockService.Setup(s => s.GetStockAsync("2454", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stocks);

        // Act
        var result = await _controller.SearchStock("2454", CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<ApiResponse<List<StockInfo>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("聯發科", response.Data![0].Name);
    }

    [Fact]
    public async Task GetStock_WhenServiceThrows_Returns500()
    {
        // Arrange
        _mockService.Setup(s => s.GetStockAsync("2330", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection failed"));

        // Act
        var result = await _controller.GetStock("2330", CancellationToken.None);

        // Assert
        var statusResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, statusResult.StatusCode);
    }
}
