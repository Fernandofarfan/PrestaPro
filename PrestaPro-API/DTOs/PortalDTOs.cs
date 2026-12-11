using System;
using System.Collections.Generic;

namespace PrestaPro.DTOs
{
    public class PortalLoginRequestDTO
    {
        public int Dni { get; set; }
        public string? Telefono { get; set; }
        public string? CodigoOtp { get; set; }
    }

    public class PortalRequestOtpDTO
    {
        public int Dni { get; set; }
        public string? Telefono { get; set; }
    }

    public class PortalVerifyOtpDTO
    {
        public int Dni { get; set; }
        public string CodigoOtp { get; set; } = string.Empty;
    }

    public class SolicitarRenovacionDTO
    {
        public int Dni { get; set; }
        public int? IdPrestamista { get; set; }
        public string? TokenSesion { get; set; }
        public decimal MontoSolicitado { get; set; }
        public int CantidadCuotasSugeridas { get; set; } = 12;
        public string? Motivo { get; set; }
        public string? TelefonoContacto { get; set; }
    }

    public class SolicitudRenovacionResponseDTO
    {
        public bool Success { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int NumeroTicket { get; set; }
        public DateTime FechaSolicitud { get; set; }
    }

    public class PortalBorrowerInfoDTO
    {
        public int Dni { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Domicilio { get; set; }
        public List<PortalLoanSummaryDTO> Prestamos { get; set; } = new();
        public List<PortalFinancieraDTO> Financieras { get; set; } = new();
        public string? TokenSesion { get; set; }
    }

    public class PortalFinancieraDTO
    {
        public int IdPrestamista { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class PortalLoanSummaryDTO
    {
        public int IdPrestamo { get; set; }
        public int IdPrestamista { get; set; }
        public string Financiera { get; set; } = string.Empty;
        public decimal MontoOtorgado { get; set; }
        public int CantidadCuotas { get; set; }
        public decimal SaldoPendiente { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string Moneda { get; set; } = "ARS";
        public DateTime FechaOtorgamiento { get; set; }
        public List<PortalCuotaDTO> Cuotas { get; set; } = new();
    }

    public class PortalCuotaDTO
    {
        public int IdCuota { get; set; }
        public int NroCuota { get; set; }
        public decimal Monto { get; set; }
        public decimal SaldoPendiente { get; set; }
        public DateTime FecVto { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; } = string.Empty;
        public bool Pagada { get; set; }
    }
}
