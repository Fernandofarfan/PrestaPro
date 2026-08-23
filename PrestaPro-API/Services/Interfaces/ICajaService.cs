#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;

public interface ICajaService
{
    Task<ResumenCajaDTO> GetResumenCajaAsync(DateTime? fecha = null, CancellationToken cancellationToken = default);
    Task<List<CajaMovimientoDTO>> GetMovimientosAsync(DateTime? desde = null, DateTime? hasta = null, string? tipo = null, CancellationToken cancellationToken = default);
    Task<CajaMovimientoDTO> RegistrarMovimientoManualAsync(NuevoMovimientoCajaDTO dto, CancellationToken cancellationToken = default);
    Task<bool> RegistrarTransferenciaAsync(TransferenciaCajasDTO dto, CancellationToken cancellationToken = default);
    Task<bool> EliminarMovimientoManualAsync(int idMovimiento, CancellationToken cancellationToken = default);
    Task<CierreCajaResponseDTO> EjecutarCierreCajaAsync(CierreCajaRequestDTO dto, CancellationToken cancellationToken = default);
    Task<List<CierreCajaResponseDTO>> GetHistorialCierresAsync(CancellationToken cancellationToken = default);
    Task<bool> IsCajaCerradaAsync(DateTime fecha, CancellationToken cancellationToken = default);
    Task<RendicionCobradorResumenDTO> GetRendicionCobradoresAsync(DateTime? fecha = null, CancellationToken cancellationToken = default);
    Task<EntregaBovedaDTO> RecibirRendicionCobradorAsync(RecepcionBovedaRequestDTO dto, CancellationToken cancellationToken = default);
    Task<List<EntregaBovedaDTO>> GetEntregasBovedaAsync(DateTime? desde = null, DateTime? hasta = null, CancellationToken cancellationToken = default);
}

