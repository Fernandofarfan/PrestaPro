using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuCredito.DTOs;
using TuCredito.Security;
using TuCredito.Services.Interfaces;

namespace TuCredito.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ICurrentUserService _currentUser;

    public AnalyticsController(IAnalyticsService analyticsService, ICurrentUserService currentUser)
    {
        _analyticsService = analyticsService;
        _currentUser = currentUser;
    }

    [HttpGet("cashflow-forecast")]
    public async Task<ActionResult<CashflowForecastDto>> GetCashflowForecast()
    {
        var result = await _analyticsService.GetCashflowForecastAsync(_currentUser.PrestamistaId);
        return Ok(result);
    }

    [HttpGet("vintage-analysis")]
    public async Task<ActionResult<VintageAnalysisDto>> GetVintageAnalysis()
    {
        var result = await _analyticsService.GetVintageAnalysisAsync(_currentUser.PrestamistaId);
        return Ok(result);
    }

    [HttpGet("portfolio-performance")]
    public async Task<ActionResult<PortfolioPerformanceDto>> GetPortfolioPerformance()
    {
        var result = await _analyticsService.GetPortfolioPerformanceAsync(_currentUser.PrestamistaId);
        return Ok(result);
    }
}
