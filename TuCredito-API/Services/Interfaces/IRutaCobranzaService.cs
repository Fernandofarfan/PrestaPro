using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces
{
    public interface IRutaCobranzaService
    {
        Task<List<RutaCobroItemDTO>> GetHojaDeRuta(DateTime? fecha = null, int? frecuencia = null, CancellationToken cancellationToken = default);
        Task<CobroExpressResponseDTO> RegistrarCobroExpress(CobroExpressRequestDTO request, CancellationToken cancellationToken = default);
    }
}
