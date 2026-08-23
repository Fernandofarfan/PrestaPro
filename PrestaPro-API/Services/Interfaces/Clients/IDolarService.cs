using PrestaPro.Models.EntidadesApisTerceros;

namespace PrestaPro.Services.Interfaces.Clients;
    public interface IDolarService
    {
        Task<DolarOficialModel?> GetDolarOficialAsync(CancellationToken cancellationToken = default);
    }
