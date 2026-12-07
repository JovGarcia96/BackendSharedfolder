namespace BackendSharedfolder.ModelsDto
{
    public class RolResponseDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int NivelAccesoId { get; set; }
        public string? NivelAccesoNombre { get; set; } // Opcional: muestra el nombre del nivel asociado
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

    public class RolCreateDto
    {
        public string Nombre { get; set; } = string.Empty;
        public int NivelAccesoId { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;


        // Permisos máximos sobre archivos que hereda el rol
        public bool? CanVer { get; set; }
        public bool? CanLeer { get; set; }
        public bool? CanDescargar { get; set; }
        public bool? CanImprimir { get; set; }
        public bool? CanModificar { get; set; }
        public bool? CanMover { get; set; }
        public bool? CanCopiar { get; set; }
        public bool? CanEliminar { get; set; }
        public bool? CanCompartir { get; set; }

        /// <summary>Claves de módulos del menú que heredarán los usuarios con este rol.</summary>
        public List<string>? Modulos { get; set; }
    }

    public class RolUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NivelAccesoId { get; set; }
        public string? Descripcion { get; set; }


        // Permisos máximos sobre archivos que hereda el rol
        public bool? CanVer { get; set; }
        public bool? CanLeer { get; set; }
        public bool? CanDescargar { get; set; }
        public bool? CanImprimir { get; set; }
        public bool? CanModificar { get; set; }
        public bool? CanMover { get; set; }
        public bool? CanCopiar { get; set; }
        public bool? CanEliminar { get; set; }
        public bool? CanCompartir { get; set; }

        /// <summary>Claves de módulos; null no cambia, lista vacía los quita todos.</summary>
        public List<string>? Modulos { get; set; }
    }

}
