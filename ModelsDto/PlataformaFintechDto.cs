namespace BackendSharedfolder.ModelsDto
{
    public class PlataformaFintecthResponseDto 
    {
        public int Id_PlataformaFintech { get; set; }
        public string NombrePlataforma { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public decimal Disponibilidad { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
       
    }

    public class PlataformaFitechCreateDto
    {
        public string NombrePlataforma { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public decimal Disponibilidad { get; set; } = 99.90m;
        public bool Activo { get; set; } = true;
    }

    public class PlataformaFintechUpdateDto
    {
        public string? NombrePlataforma { get; set; }
        public string? Codigo { get; set; }
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? Rfc { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public decimal? Disponibilidad { get; set; }
        public bool? Activo { get; set; }
    }
}
