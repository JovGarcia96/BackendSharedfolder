namespace BackendSharedfolder.ModelsDto
{

    public class DominioCreateDto
    {
        public string NombreDominio { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Categoria { get; set; }
        public int? GiroComercialId { get; set; }
        public string Trafico { get; set; } = "medio";
        public string? Registrador { get; set; }
        public string? Hosting { get; set; }
        public string? ServidorDns { get; set; }
        public string? IpAddress { get; set; }
        public bool SslHabilitado { get; set; }
        public string? CertificadoSsl { get; set; }
        public string? Administrador { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public DateOnly? FechaVencimiento { get; set; }
        public DateOnly? FechaRenovacion { get; set; }
        public bool RequiereRenovacion { get; set; }

    }
    public class DominioResponseDto : DominioCreateDto
    {
        public int IdDominios { get; set; }
        public string NombreDominio { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Categoria { get; set; }
        public int? GiroComercialId { get; set; }
        public string? GiroComercialNombre { get; set; }
        public string Trafico { get; set; } = "medio";
        public string? Registrador { get; set; }
        public string? Hosting { get; set; }
        public string? ServidorDns { get; set; }
        public string? IpAddress { get; set; }
        public bool SslHabilitado { get; set; }
        public string? CertificadoSsl { get; set; }
        public string? Administrador { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public DateOnly? FechaVencimiento { get; set; }
        public DateOnly? FechaRenovacion { get; set; }
        public bool RequiereRenovacion { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    public class DominioUpdateDto
    {
        public string? NombreDominio { get; set; }
        public string? Descripcion { get; set; }
        public string? Categoria { get; set; }
        public int? GiroComercialId { get; set; }
        public string? Trafico { get; set; }
        public string? Registrador { get; set; }
        public string? Hosting { get; set; }
        public string? ServidorDns { get; set; }
        public string? IpAddress { get; set; }
        public bool? SslHabilitado { get; set; }
        public string? CertificadoSsl { get; set; }
        public string? Administrador { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public DateOnly? FechaVencimiento { get; set; }
        public DateOnly? FechaRenovacion { get; set; }
        public bool? RequiereRenovacion { get; set; }
        public bool? Activo { get; set; }
    }
}


