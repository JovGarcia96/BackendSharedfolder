namespace BackendSharedfolder.ModelsDto
{
    public class CuentaBancariaResponseDto
    {
        public int IdCuentasBancarias { get; set; }
        public int BancoId { get; set; }
        public string NumeroCuenta { get; set; } = string.Empty;
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Direccion { get; set; }
        public string? Accionistas { get; set; }
        public string? Firmante { get; set; }
        public string Estado { get; set; } = "activa";
        public DateTime FechaCreacion { get; set; }

    }
    public class CuentaBancariaCreateDto
    {
        public int BancoId { get; set; }
        public string NumeroCuenta { get; set; } = string.Empty;
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Direccion { get; set; }
        public string? Accionistas { get; set; }
        public string? Firmante { get; set; }
        public string Estado { get; set; } = "activa";
    }

    public class CuentaBancariaUpdateDto
    {
        public int? BancoId { get; set; }
        public string? NumeroCuenta { get; set; }
        public string? Clabe { get; set; }
        public string? Sucursal { get; set; }
        public string? Cliente { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? Direccion { get; set; }
        public string? Accionistas { get; set; }
        public string? Firmante { get; set; }
        public string? Estado { get; set; }
    }
}
