namespace BackendSharedfolder.ModelsDto
{
    public class NivelAccesoDto
    {
        public int Id_Nivel { get; set; }
        public string Nombre { get; set; }
        public int NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;

        // Permisos máximos sobre archivos que otorga el nivel
        public bool? CanVer { get; set; }
        public bool? CanLeer { get; set; }
        public bool? CanDescargar { get; set; }
        public bool? CanImprimir { get; set; }
        public bool? CanModificar { get; set; }
        public bool? CanMover { get; set; }
        public bool? CanCopiar { get; set; }
        public bool? CanEliminar { get; set; }
        public bool? CanCompartir { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }

    public class NivelAccesoUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NumeroNivel { get; set; }
        public string? Descripcion { get; set; }

        // Permisos máximos sobre archivos que otorga el nivel
        public bool? CanVer { get; set; }
        public bool? CanLeer { get; set; }
        public bool? CanDescargar { get; set; }
        public bool? CanImprimir { get; set; }
        public bool? CanModificar { get; set; }
        public bool? CanMover { get; set; }
        public bool? CanCopiar { get; set; }
        public bool? CanEliminar { get; set; }
        public bool? CanCompartir { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime FechaModificacion { get; set; } = DateTime.Now;
    }



    public class NivelAccesoResponseDto
    {
        public int Id_Nivel { get; set; }
        public string Nombre { get; set; }
        public int NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
        public bool CanVer { get; set; }
        public bool CanLeer { get; set; }
        public bool CanDescargar { get; set; }
        public bool CanImprimir { get; set; }
        public bool CanModificar { get; set; }
        public bool CanMover { get; set; }
        public bool CanCopiar { get; set; }
        public bool CanEliminar { get; set; }
        public bool CanCompartir { get; set; }
    }
}
