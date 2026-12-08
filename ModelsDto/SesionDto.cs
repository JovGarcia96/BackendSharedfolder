namespace BackendSharedfolder.ModelsDto
{
    /// <summary>Fila de la tabla de monitoreo de sesiones.</summary>
    public class SesionMonitoreoDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Usuario { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Rol { get; set; }
        public string? NivelAcceso { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? UltimaActividad { get; set; }
        public DateTime? FechaCierre { get; set; }
        public double DuracionMinutos { get; set; }
        public bool Activa { get; set; }

        /// <summary>true si la cuenta está bloqueada por un administrador.</summary>
        public bool Bloqueado { get; set; }
        public string? MotivoCierre { get; set; }
        public string? Ip { get; set; }
        public string? Ubicacion { get; set; }
        public string? Dispositivo { get; set; }
        public string? Navegador { get; set; }
        public string? SistemaOperativo { get; set; }
        public string? UserAgent { get; set; }
    }

    /// <summary>Indicadores que acompañan la tabla de sesiones.</summary>
    public class SesionesResumenDto
    {
        public int Conectados { get; set; }
        public int SesionesHoy { get; set; }
        public int UsuariosHoy { get; set; }
        public int CerradasPorInactividad { get; set; }
        public int MinutosInactividad { get; set; }
    }

    /// <summary>Respuesta paginada del monitoreo de sesiones.</summary>
    public class SesionesPaginaDto
    {
        public List<SesionMonitoreoDto> Datos { get; set; } = new();
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int Tamano { get; set; }
        public SesionesResumenDto Resumen { get; set; } = new();
    }
}
