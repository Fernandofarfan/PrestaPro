using PrestaPro.DTOs;
using PrestaPro.Models;

namespace PrestaPro.Services.Interfaces;
    public interface IPrestamoService
    {
        Task<bool> SoftDelete(int id, CancellationToken cancellationToken = default);
        Task<bool> Delete(int id, CancellationToken cancellationToken = default);
        Task<PrestamoDTO> PostPrestamo(PrestamoDTO NvoPrestamo, CancellationToken cancellationToken = default);
        Task<PrestamoDTO> GetPrestamoById(int id, CancellationToken cancellationToken = default);
        Task<Prestamo> GetPrestamoEntityById(int id, CancellationToken cancellationToken = default); 
        Task<List<PrestamoDTO>> GetAll(CancellationToken cancellationToken = default);
        Task<List<PrestamoDTO>> GetPrestamoConFiltro(string? nombre, int? estado, int? mesVto, int? anio, CancellationToken cancellationToken = default);
        Task<PagedResult<PrestamoDTO>> GetPrestamoPaginadoConFiltro(string? nombre, int? estado, int? mesVto, int? anio, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<List<PrestamoDTO>> GetPrestamosByDni(int dni, CancellationToken cancellationToken = default);
        Task<ResumenPrestamoDTO> GetResumenPrestamo(int prestamoId, CancellationToken cancellationToken = default);
        Task<RefinanciacionPreviewDTO> GetRefinanciacionPreview(int prestamoId, CancellationToken cancellationToken = default);
        Task<PrestamoDTO> RefinanciarPrestamo(RefinanciarPrestamoRequestDTO dto, CancellationToken cancellationToken = default);
        Task<PayoffPreviewDTO> GetPayoffPreview(int prestamoId, CancellationToken cancellationToken = default);
        Task<bool> EjecutarPayoff(int prestamoId, PayoffRequestDTO request, CancellationToken cancellationToken = default);
    }
