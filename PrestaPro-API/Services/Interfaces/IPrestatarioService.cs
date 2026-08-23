using PrestaPro.DTOs;
using PrestaPro.Models;

namespace PrestaPro.Services.Interfaces;
    public interface IPrestatarioService
    {
        Task<int> CrearAsync(Prestatario prestatario, CancellationToken cancellationToken = default);
        Task<Prestatario?> ObtenerPorDniAsync(int dni, CancellationToken cancellationToken = default);
        Task<List<Prestatario>> ObtenerConFiltrosAsync(PrestatarioDTO filtro, CancellationToken cancellationToken = default);
        Task<bool> ActualizarAsync(int dni, PrestatarioUpdateDTO dto, CancellationToken cancellationToken = default);
        Task<bool> CambiarEstadoAsync(int dni, bool activo, CancellationToken cancellationToken = default);
    }
