using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces
{
    public interface IPortalService
    {
        Task<PortalBorrowerInfoDTO> LoginAsync(PortalLoginRequestDTO request, CancellationToken cancellationToken = default);
        Task<PortalBorrowerInfoDTO> GetBorrowerAccountSummary(int dni, string? telefono = null, CancellationToken cancellationToken = default);
        Task<ReceiptVerificationDTO> GetReceiptVerification(int idPago, CancellationToken cancellationToken = default);
        Task<string?> RequestOtpAsync(PortalRequestOtpDTO dto, bool modoDemo = false, CancellationToken cancellationToken = default);
        Task<bool> VerifyOtpAsync(PortalVerifyOtpDTO dto, CancellationToken cancellationToken = default);
        Task<SolicitudRenovacionResponseDTO> SolicitarRenovacionAsync(SolicitarRenovacionDTO dto, CancellationToken cancellationToken = default);
    }
}
