using PrestaPro.DTOs;
using PrestaPro.Models;

namespace PrestaPro.Core;

/// <summary>
/// Mapeos entidad ↔ DTO. Reemplazan a AutoMapper (dependencia comercial desde v15)
/// para mantener el producto libre de licencias y vulnerabilidades conocidas.
/// </summary>
public static class MappingExtensions
{
    public static PrestamoDTO ToDto(this Prestamo p) => new()
    {
        IdPrestamo = p.IdPrestamo,
        DniPrestatario = p.DniPrestatario,
        NombrePrestatario = p.DniPrestatarioNavigation != null
            ? $"{p.DniPrestatarioNavigation.Nombre} {p.DniPrestatarioNavigation.Apellido}".Trim()
            : string.Empty,
        MontoOtorgado = p.MontoOtorgado,
        SaldoRestante = p.SaldoRestante,
        CantidadCtas = p.CantidadCtas,
        IdEstado = p.IdEstado,
        TasaInteres = p.TasaInteres,
        FechaOtorgamiento = p.FechaOtorgamiento,
        Fec1erVto = p.Fec1erVto,
        IdSistAmortizacion = p.IdSistAmortizacion,
        FrecuenciaPago = p.FrecuenciaPago,
        Moneda = p.Moneda,
        ExcluirDomingos = p.ExcluirDomingos,
        ExcluirFeriados = p.ExcluirFeriados,
        GastosAdministrativos = p.GastosAdministrativos,
        SeguroVida = p.SeguroVida,
        HashContrato = p.HashContrato
    };

    public static List<PrestamoDTO> ToDtos(this IEnumerable<Prestamo> prestamos)
        => prestamos.Select(p => p.ToDto()).ToList();

    public static Prestamo ToEntity(this PrestamoDTO dto) => new()
    {
        DniPrestatario = dto.DniPrestatario,
        MontoOtorgado = dto.MontoOtorgado,
        CantidadCtas = dto.CantidadCtas,
        IdEstado = dto.IdEstado,
        TasaInteres = dto.TasaInteres,
        FechaOtorgamiento = dto.FechaOtorgamiento,
        Fec1erVto = dto.Fec1erVto,
        IdSistAmortizacion = dto.IdSistAmortizacion,
        FrecuenciaPago = dto.FrecuenciaPago,
        Moneda = dto.Moneda,
        ExcluirDomingos = dto.ExcluirDomingos,
        ExcluirFeriados = dto.ExcluirFeriados,
        GastosAdministrativos = dto.GastosAdministrativos,
        SeguroVida = dto.SeguroVida,
        HashContrato = dto.HashContrato
    };

    public static PrestatarioDTO ToDto(this Prestatario p)
    {
        var g = p.IdGaranteNavigation;
        return new PrestatarioDTO
        {
            Dni = p.Dni,
            Nombre = p.Nombre,
            Apellido = p.Apellido,
            Telefono = p.Telefono,
            Domicilio = p.Domicilio,
            Correo = p.Correo,
            Cuil = p.Cuil,
            EsActivo = p.EsActivo,
            SaldoAFavor = p.SaldoAFavor,
            GaranteNombre = g?.Nombre,
            GaranteApellido = g?.Apellido,
            GaranteTelefono = g?.Telefono,
            GaranteDomicilio = g?.Domicilio,
            GaranteCorreo = g?.Correo,
            GaranteDni = g?.Dni
        };
    }

    public static List<PrestatarioDTO> ToDtos(this IEnumerable<Prestatario> prestatarios)
        => prestatarios.Select(p => p.ToDto()).ToList();

    public static Prestatario ToEntity(this PrestatarioDTO dto) => new()
    {
        Dni = dto.Dni ?? 0,
        Nombre = dto.Nombre ?? string.Empty,
        Apellido = dto.Apellido ?? string.Empty,
        Telefono = dto.Telefono ?? string.Empty,
        Domicilio = dto.Domicilio ?? string.Empty,
        Correo = dto.Correo ?? string.Empty,
        Cuil = dto.Cuil,
        EsActivo = dto.EsActivo ?? false,
        SaldoAFavor = dto.SaldoAFavor,
        IdGaranteNavigation = new Garante
        {
            Nombre = dto.GaranteNombre,
            Apellido = dto.GaranteApellido,
            Telefono = dto.GaranteTelefono,
            Domicilio = dto.GaranteDomicilio,
            Correo = dto.GaranteCorreo,
            Dni = dto.GaranteDni
        }
    };

    public static Prestamista ToEntity(this PrestamistaRegisterDto dto) => new()
    {
        Nombre = dto.Nombre,
        Apellido = dto.Apellido,
        Correo = dto.Correo,
        Usuario = dto.Usuario,
        EsActivo = true
    };

    public static CajaMovimientoDTO ToDto(this CajaMovimiento m) => new()
    {
        IdMovimiento = m.IdMovimiento,
        Fecha = m.Fecha,
        Tipo = m.Tipo,
        Concepto = m.Concepto,
        Monto = m.Monto,
        MedioPago = m.MedioPago,
        IdPrestamo = m.IdPrestamo,
        IdPago = m.IdPago,
        Observaciones = m.Observaciones,
        FechaCreacion = m.FechaCreacion
    };

    public static List<CajaMovimientoDTO> ToDtos(this IEnumerable<CajaMovimiento> movimientos)
        => movimientos.Select(m => m.ToDto()).ToList();

    public static PagoOutputDTO ToDto(this Pago p)
    {
        var cuota = p.IdCuotaNavigation;
        var prestamo = cuota?.IdPrestamoNavigation;
        var cliente = prestamo?.DniPrestatarioNavigation;
        return new PagoOutputDTO
        {
            IdPago = p.IdPago,
            NroCuota = cuota?.NroCuota ?? 0,
            CantidadTotalCuotas = prestamo?.CantidadCtas ?? 0,
            Monto = p.Monto,
            FecPago = p.FecPago,
            MedioPago = p.IdMedioPago,
            Estado = p.Estado,
            MontoMora = p.MontoMora,
            MontoInteres = p.MontoInteres,
            MontoCapital = p.MontoCapital,
            SaldoAFavorGenerado = p.SaldoAFavorGenerado,
            Observaciones = p.Observaciones,
            NombreCliente = cliente?.Nombre ?? string.Empty,
            ApellidoCliente = cliente?.Apellido ?? string.Empty,
            DniCliente = cliente?.Dni ?? 0
        };
    }

    public static List<PagoOutputDTO> ToDtos(this IEnumerable<Pago> pagos)
        => pagos.Select(p => p.ToDto()).ToList();

    public static Pago ToEntity(this PagoInputDTO dto) => new()
    {
        IdCuota = dto.IdCuota,
        Monto = dto.Monto,
        Descuento = dto.Descuento,
        Recargo = dto.Recargo,
        Cotizacion = dto.Cotizacion,
        IdMedioPago = dto.IdMedioPago,
        Observaciones = dto.Observaciones,
        FecPago = dto.FechaPago
    };
}
