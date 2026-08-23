using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces
{
    public interface IPortalService
    {
        Task<PortalBorrowerInfoDTO> GetBorrowerAccountSummary(int dni, string? telefono = null, CancellationToken cancellationToken = default);
        Task<ReceiptVerificationDTO> GetReceiptVerification(int idPago, CancellationToken cancellationToken = default);
    }
}
