using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;

public interface IAnalyticsService
{
    Task<CashflowForecastDto> GetCashflowForecastAsync(int prestamistaId);
    Task<VintageAnalysisDto> GetVintageAnalysisAsync(int prestamistaId);
    Task<PortfolioPerformanceDto> GetPortfolioPerformanceAsync(int prestamistaId);
}
