using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces;

public interface ICajaService
{
    Task<ResumenCajaDTO> GetResumenCajaAsync(DateTime? fecha = null, CancellationToken cancellationToken = default);
    Task<List<CajaMovimientoDTO>> GetMovimientosAsync(DateTime? desde = null, DateTime? hasta = null, string? tipo = null, CancellationToken cancellationToken = default);
    Task<CajaMovimientoDTO> RegistrarMovimientoManualAsync(NuevoMovimientoCajaDTO dto, CancellationToken cancellationToken = default);
    Task<bool> RegistrarTransferenciaAsync(TransferenciaCajasDTO dto, CancellationToken cancellationToken = default);
    Task<bool> EliminarMovimientoManualAsync(int idMovimiento, CancellationToken cancellationToken = default);
}
