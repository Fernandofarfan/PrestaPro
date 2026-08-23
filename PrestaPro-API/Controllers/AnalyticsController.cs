using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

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
        var result = await _analyticsService.GetCashflowForecastAsync(_currentUser.TenantId);
        return Ok(result);
    }

    [HttpGet("vintage-analysis")]
    public async Task<ActionResult<VintageAnalysisDto>> GetVintageAnalysis()
    {
        var result = await _analyticsService.GetVintageAnalysisAsync(_currentUser.TenantId);
        return Ok(result);
    }

    [HttpGet("portfolio-performance")]
    public async Task<ActionResult<PortfolioPerformanceDto>> GetPortfolioPerformance()
    {
        var result = await _analyticsService.GetPortfolioPerformanceAsync(_currentUser.TenantId);
        return Ok(result);
    }
}
