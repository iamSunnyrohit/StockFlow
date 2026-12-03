using Microsoft.AspNetCore.Mvc;
using StockFlow.Application.Interfaces.Services;

namespace StockFlow.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
    {
        return Ok(await _reportService.GetSummaryAsync(
            fromUtc, toUtc, cancellationToken));
    }

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock(
        [FromQuery] Guid? warehouseId,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _reportService.GetLowStockAsync(
            warehouseId, take, cancellationToken));
    }

    [HttpGet("stock-value")]
    public async Task<IActionResult> GetStockValue(
        CancellationToken cancellationToken)
    {
        return Ok(await _reportService.GetStockValueAsync(cancellationToken));
    }
}
