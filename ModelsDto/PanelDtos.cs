using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    // ── Estado del sistema ────────────────────────────────────────────────
    public class EstadoSistemaResponseDto
    {
        public int IdEstadoSistema { get; set; }
        public string NombreServicio { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public DateTime FechaVerificacion { get; set; }
    }

    public class EstadoSistemaDto
    {
        [Required(ErrorMessage = "El nombre del servicio es obligatorio")]
        [MaxLength(100)]
        public required string NombreServicio { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio")]
        [MaxLength(20)]
        public required string Estado { get; set; }

        [MaxLength(255)]
        public string? Descripcion { get; set; }
    }

    public class EstadoSistemaUpdateDto : EstadoSistemaDto { }

    // ── Recursos del servidor ─────────────────────────────────────────────
    public class RecursosSistemaDto
    {
        public int IdRecursosSistema { get; set; }
        public decimal PorcentajeCpu { get; set; }
        public decimal PorcentajeMemoria { get; set; }
        public decimal PorcentajeAlmacenamiento { get; set; }
        public decimal AlmacenamientoTotalGb { get; set; }
        public decimal AlmacenamientoUsadoGb { get; set; }
        public decimal AlmacenamientoDisponibleGb { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    // ── Configuraciones con interruptor ───────────────────────────────────
    public class ConfiguracionSistemaDto
    {
        public int IdConfiguracionesSistema { get; set; }
        public string Clave { get; set; } = string.Empty;
        public string? Valor { get; set; }
        public string Tipo { get; set; } = "string";
        public string? Descripcion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    public class ConfiguracionSistemaUpdateDto
    {
        [Required(ErrorMessage = "El valor es obligatorio")]
        public required string Valor { get; set; }
    }

    public class ConfiguracionSistemaCreateDto
    {
        [Required, MaxLength(100)]
        public required string Clave { get; set; }
        public string? Valor { get; set; }
        [MaxLength(20)]
        public string Tipo { get; set; } = "string";
        [MaxLength(255)]
        public string? Descripcion { get; set; }
    }

    // ── Respuesta agregada del panel ──────────────────────────────────────
    public class PanelControlDto
    {
        public List<EstadoSistemaResponseDto> Estados { get; set; } = new();
        public RecursosSistemaDto? Recursos { get; set; }
        public List<ConfiguracionSistemaDto> Configuraciones { get; set; } = new();
        public DateTime GeneradoEn { get; set; } = DateTime.Now;
    }

    // ── Contadores del dashboard (todos calculados en el servidor) ────────
    public class DashboardResumenDto
    {
        public int UsuariosActivos { get; set; }
        public int TotalUsuarios { get; set; }
        public int RolesConfigurados { get; set; }
        public int PermisosAsignados { get; set; }
        public int SesionesActivas { get; set; }
        public int IntentosFallidos { get; set; }
        public int ArchivosTotales { get; set; }
        public int CarpetasTotales { get; set; }
        public int TramitesRegistrados { get; set; }
        public int BancosCatalogo { get; set; }
        public int BancosPrimerPiso { get; set; }
        public int PlataformasFintech { get; set; }
        public int DominiosRegistrados { get; set; }
        public int GirosComerciales { get; set; }
        public int NotificacionesEnviadas { get; set; }
        public int CuentasBancarias { get; set; }
        public int CuentasFintech { get; set; }
        public int TramitesPendientes { get; set; }
        public int TramitesCompletados { get; set; }
        public int ActividadHoy { get; set; }
        public long AlmacenamientoBytes { get; set; }
        public string AlmacenamientoLegible { get; set; } = "0 B";
        public List<EstadoSistemaResponseDto> EstadosSistema { get; set; } = new();
        public DateTime GeneradoEn { get; set; } = DateTime.Now;
    }

    /// <summary>Entrada de la actividad reciente del dashboard (bitácora global).</summary>
    public class DashboardActividadDto
    {
        public int Id { get; set; }

        /// <summary>Tipo para elegir el icono: archivo, carpeta, compartido, permiso, tramite, usuario, sistema.</summary>
        public string Tipo { get; set; } = "sistema";
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? Usuario { get; set; }
        public DateTime Fecha { get; set; }
    }

    /// <summary>Consumo de almacenamiento agrupado por módulo o por tipo de archivo.</summary>
    public class AlmacenamientoGrupoDto
    {
        public string Clave { get; set; } = string.Empty;
        public int Archivos { get; set; }
        public long Tamano { get; set; }
        public string TamanoLegible { get; set; } = "0 B";
    }

    /// <summary>Resumen de almacenamiento para las tarjetas de "Mis archivos".</summary>
    public class DashboardAlmacenamientoDto
    {
        public int ArchivosTotales { get; set; }
        public int CarpetasTotales { get; set; }
        public long TamanoTotal { get; set; }
        public string TamanoLegible { get; set; } = "0 B";
        public List<AlmacenamientoGrupoDto> PorModulo { get; set; } = new();
        public List<AlmacenamientoGrupoDto> PorTipo { get; set; } = new();
        public DateTime GeneradoEn { get; set; } = DateTime.Now;
    }
}
