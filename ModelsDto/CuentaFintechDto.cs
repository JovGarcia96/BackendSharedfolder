using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{

    public class CuentaFintechResponseDto
    {
        public int IdCuentasFintech { get; set; }
        public int PlataformaId { get; set; }
        public string? NombrePlataforma { get; set; }
        public string NumeroCuenta { get; set; } = string.Empty;
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Domicilio { get; set; }
        public string? Firmante { get; set; }
        public string Estado { get; set; } = "activa";
        public DateTime FechaCreacion { get; set; }
    }

    public class CuentaFintechCreateDto
    {
        public int PlataformaId { get; set; }
        public string NumeroCuenta { get; set; } = string.Empty;
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Domicilio { get; set; }
        public string? Firmante { get; set; }
        public string Estado { get; set; } = "activa";
    }

    public class CuentaFintechUpdateDto
    {
        public int? PlataformaId { get; set; }
        public string? NumeroCuenta { get; set; }
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string? Cliente { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Domicilio { get; set; }
        public string? Firmante { get; set; }
        public string? Estado { get; set; }
    }
}
