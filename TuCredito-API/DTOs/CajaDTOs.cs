using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TuCredito.DTOs;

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
