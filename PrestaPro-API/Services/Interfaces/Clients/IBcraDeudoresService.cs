using PrestaPro.Models.EntidadesApisTerceros;

namespace PrestaPro.Services.Interfaces.Clients;
    public interface IBcraDeudoresService
    {
        Task<DeudaResponse?> GetDeudasByCuitAsync(long cuit, CancellationToken cancellationToken = default);
    }
