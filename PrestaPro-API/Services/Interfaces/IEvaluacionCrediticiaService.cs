using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces
{
    public interface IEvaluacionCrediticiaService
    {
        Task<EvaluacionCrediticiaResponseDTO> EvaluarRiesgoAsync(EvaluacionCrediticiaRequestDTO request, CancellationToken cancellationToken = default);
        Task<CreditScoringDTO> CalcularScoringAsync(int dni, CancellationToken cancellationToken = default);
    }
}
