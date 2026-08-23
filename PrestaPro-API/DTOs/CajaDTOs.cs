using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PrestaPro.DTOs;

public class CajaMovimientoDTO
{
    public int IdMovimiento { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = "Ingreso"; // "Ingreso" o "Egreso"
    public string Concepto { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string? MedioPago { get; set; }
    public int? IdPrestamo { get; set; }
    public int? IdPago { get; set; }
    public string? Observaciones { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class NuevoMovimientoCajaDTO
{
    [Required(ErrorMessage = "El Tipo de Movimiento es obligatorio (Ingreso o Egreso)")]
    public string Tipo { get; set; } = "Ingreso";

    [Required(ErrorMessage = "El Concepto es obligatorio")]
    [StringLength(200, ErrorMessage = "El concepto no puede superar los 200 caracteres")]
    public string Concepto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El Monto es obligatorio")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El Monto debe ser mayor a 0")]
    public decimal Monto { get; set; }

    public string? MedioPago { get; set; } = "Efectivo";
    public string? Observaciones { get; set; }
}

public class ResumenCajaDTO
{
    public DateTime Fecha { get; set; }
    public decimal SaldoEfectivo { get; set; }
    public decimal SaldoBancos { get; set; }
    public decimal SaldoBilleteras { get; set; }
    public decimal SaldoTotal { get; set; }
    public decimal IngresosDelDia { get; set; }
    public decimal EgresosDelDia { get; set; }
    public decimal PrestamosOtorgadosMonto { get; set; }
    public decimal CobranzasMonto { get; set; }
    public List<CajaMovimientoDTO> MovimientosRecientes { get; set; } = new();
}

public class TransferenciaCajasDTO
{
    [Required(ErrorMessage = "La cuenta origen es requerida")]
    public string CuentaOrigen { get; set; } = "Efectivo";

    [Required(ErrorMessage = "La cuenta destino es requerida")]
    public string CuentaDestino { get; set; } = "Banco";

    [Required(ErrorMessage = "El monto es obligatorio")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0")]
    public decimal Monto { get; set; }

    public string? Observaciones { get; set; }
}

public class ArqueoCajaDTO
{
    public decimal SaldoSistema { get; set; }
    public decimal SaldoRealEfectivo { get; set; }
    public decimal Diferencia => SaldoRealEfectivo - SaldoSistema;
    public string? Observaciones { get; set; }
}

public class CierreCajaRequestDTO
{
    [Required(ErrorMessage = "El monto físico contado declarado es obligatorio")]
    [Range(0, double.MaxValue, ErrorMessage = "El monto no puede ser negativo")]
    public decimal SaldoFisicoDeclarado { get; set; }

    public string? Observaciones { get; set; }
    public DateTime? FechaCierre { get; set; }
}

public class CierreCajaResponseDTO
{
    public int IdCierre { get; set; }
    public DateTime FechaCierre { get; set; }
    public decimal SaldoInicial { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalEgresos { get; set; }
    public decimal SaldoTeoricoSistema { get; set; }
    public decimal SaldoFisicoDeclarado { get; set; }
    public decimal Diferencia { get; set; }
    public string Estado { get; set; } = "Cerrado";
    public string? Observaciones { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class RendicionCobradorDTO
{
    public int IdCobrador { get; set; }
    public string NombreCobrador { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string Sucursal { get; set; } = "Casa Central";
    public DateTime Fecha { get; set; }
    public int CantidadCobros { get; set; }
    public decimal TotalCobrado { get; set; }
    public decimal TotalEfectivo { get; set; }
    public decimal TotalDigital { get; set; }
    public List<PagoOutputDTO> CobrosDetalle { get; set; } = new();
}

public class RendicionCobradorResumenDTO
{
    public DateTime Fecha { get; set; }
    public decimal TotalRecaudadoEquipo { get; set; }
    public int TotalOperacionesEquipo { get; set; }
    public List<RendicionCobradorDTO> Rendiciones { get; set; } = new();
}

public class RecepcionBovedaRequestDTO
{
    [Required]
    public int IdCobrador { get; set; }

    [Required]
    public decimal MontoEfectivoRecibido { get; set; }

    public decimal MontoDigital { get; set; } = 0m;
    public string? Observaciones { get; set; }
}

public class EntregaBovedaDTO
{
    public int IdEntrega { get; set; }
    public string NumeroActa { get; set; } = string.Empty;
    public int IdCobrador { get; set; }
    public string NombreCobrador { get; set; } = string.Empty;
    public int IdSupervisor { get; set; }
    public string NombreSupervisor { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public decimal MontoEfectivo { get; set; }
    public decimal MontoDigital { get; set; }
    public decimal TotalRendido { get; set; }
    public int CantidadCobros { get; set; }
    public string Estado { get; set; } = "Aprobado";
    public string? Observaciones { get; set; }
    public string? HashComprobante { get; set; }
}


