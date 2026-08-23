#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PrestaPro.Services.Interfaces
{
    public interface IExportService
    {
        Task<byte[]> ExportPrestamosCsvAsync(CancellationToken cancellationToken = default);
        Task<byte[]> ExportCajaCsvAsync(DateTime? desde = null, DateTime? hasta = null, CancellationToken cancellationToken = default);
        Task<byte[]> ExportPrestatariosCsvAsync(CancellationToken cancellationToken = default);
        Task<byte[]> ExportRendicionCobradoresCsvAsync(DateTime? fecha = null, CancellationToken cancellationToken = default);
        Task<byte[]> ExportCarteraAgingCsvAsync(CancellationToken cancellationToken = default);
        Task<byte[]> ExportarEstadoCuentaClienteAsync(int dni, CancellationToken cancellationToken = default);
    }
}
