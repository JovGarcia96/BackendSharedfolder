using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.ModelsDto
{
    public class BancoPrimerPisoRespondeDto
    {
        public int IdBancaPrimerPiso { get; set; }
        public string NombreBanco { get; set; } = string.Empty;
        public string CodigoBanco { get; set; } = string.Empty;
    
        public string ?Descripcion  { get; set; }

        public string? Direccion { get; set; }  
        public string? Telefono { get; set; }   
        public string? Email { get; set; }  
        public string? SitioWeb { get; set; }   

        public string ?RFC { get; set; }

        public string ? IconoUrl { get; set; }

        public bool activo { get; set; } = true;

        public string RepresentanteLegal { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

    }

    /// <summary>
    /// DTO para la creación de un banco (POST)
    /// </summary>
    /// 
    public class BancoPrimerPisoCreateDto
    {
        public string NombreBanco { get; set; } = string.Empty;
        public string CodigoBanco { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? RFC { get; set; }
        public string? RepresentanteLegal { get; set; } 
        public string? IconoUrl { get; set; }
        public bool Activo { get; set; } = true;

    }
    /// <summary>
    /// DTO para la actualización de un banco (PUT)
    /// </summary>
    /// 
    public class BancoPrimerPisoUpdateDto
    {
        public string NombreBanco { get; set; } = string.Empty;
        public string CodigoBanco { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? SitioWeb { get; set; }
        public string? RFC { get; set; }
        public string? RepresentanteLegal { get; set; }
        public string? IconoUrl { get; set; }
        public bool? Activo { get; set; } = true;
    }
}
