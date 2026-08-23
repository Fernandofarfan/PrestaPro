using PrestaPro.Models;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;
    public interface IPagoService
    {
        Task<List<Pago>> GetAllPagos(CancellationToken cancellationToken = default);
        Task<Pago> GetPagoById(int id, CancellationToken cancellationToken = default);       
        Task<List<Pago>> GetPagoByIdPrestamo(int id, CancellationToken cancellationToken = default);
        Task<List<PagoOutputDTO>> GetPagoConFiltro(string? nombre, int? mes, CancellationToken cancellationToken = default);
        Task<PagedResult<PagoOutputDTO>> GetPagosPaginadosConFiltro(string? nombre, int? mes, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<bool> NewPago(Pago pago, CancellationToken cancellationToken = default, bool mustBeLastPending = false);
        Task<bool> UpdatePago(int id, string estado, CancellationToken cancellationToken = default);
        Task<bool> AnularPagoAsync(int id, string motivo = "Anulación de pago", CancellationToken cancellationToken = default);
        Task<bool> RegistrarPagoAnticipadoAsync(Pago pago, CancellationToken cancellationToken = default);
        Task<PagoCascadaResponseDTO> RegistrarPagoCascadaAsync(PagoCascadaRequestDTO dto, CancellationToken cancellationToken = default);
    }

