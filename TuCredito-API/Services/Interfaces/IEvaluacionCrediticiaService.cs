using System.Threading;
using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces
{
    public interface IEvaluacionCrediticiaService
    {
        Task<EvaluacionCrediticiaResponseDTO> EvaluarRiesgoAsync(EvaluacionCrediticiaRequestDTO request, CancellationToken cancellationToken = default);
        Task<CreditScoringDTO> CalcularScoringAsync(int dni, CancellationToken cancellationToken = default);
    }
}
