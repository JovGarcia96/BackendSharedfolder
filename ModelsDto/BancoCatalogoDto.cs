namespace BackendSharedfolder.ModelsDto
{
    public class BancoCatalogoresponseDto
    {
        public int IdBancoCatalogo { get; set; }
        public string NombreBanco { get; set; } = string.Empty;
        public string CodigoBanco { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    public class BancoCatalogoDto
    {
        public string NombreBanco { get; set; } = string.Empty;
        public string CodigoBanco { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public bool Activo { get; set; } = true;
    }
    public class BancoCatalogoUpdateDto
    {
        public string? NombreBanco { get; set; }
        public string? CodigoBanco { get; set; }
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public bool? Activo { get; set; }
    }
}

