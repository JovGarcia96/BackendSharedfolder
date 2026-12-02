using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>Datos para dar de alta un giro comercial.</summary>
    public class GiroComercialCrearDto
    {
        [Required(ErrorMessage = "El nombre del giro es obligatorio.")]
        [MaxLength(200)]
        public required string NombreGiro { get; set; }

        [Required(ErrorMessage = "El código del giro es obligatorio.")]
        [MaxLength(10)]
        public required string Codigo { get; set; }

        public string? Descripcion { get; set; }

        public bool Activo { get; set; } = true;
    }

    /// <summary>
    /// Actualización parcial: solo se modifican los campos enviados (no nulos).
    /// </summary>
    public class GiroComercialActualizarDto
    {
        [MaxLength(200)]
        public string? NombreGiro { get; set; }

        [MaxLength(10)]
        public string? Codigo { get; set; }

        public string? Descripcion { get; set; }

        public bool? Activo { get; set; }
    }

    /// <summary>Giro comercial con conteo de dominios asociados.</summary>
    public class GiroComercialRespuestaDto
    {
        public int IdGiroComercial { get; set; }
        public string NombreGiro { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
        public int TotalDominios { get; set; }
        public int TotalDominiosActivos { get; set; }
    }

    /// <summary>Cuerpo para asociar un dominio existente a un giro comercial.</summary>
    public class AsignarDominioGiroDto
    {
        [Required(ErrorMessage = "El dominio es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El identificador del dominio no es válido.")]
        public int DominioId { get; set; }
    }

    /// <summary>Dominio asociado a un giro a través de la tabla giros_dominios.</summary>
    public class DominioAsociadoDto
    {
        public int IdGiroDominio { get; set; }
        public int DominioId { get; set; }
        public string NombreDominio { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string Trafico { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaAsignacion { get; set; }
    }
}
