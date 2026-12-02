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
    }

    public class RolCreateDto
    {
        public string Nombre { get; set; } = string.Empty;
        public int NivelAccesoId { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;

        /// <summary>Claves de módulos del menú que heredarán los usuarios con este rol.</summary>
        public List<string>? Modulos { get; set; }
    }

    public class RolUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NivelAccesoId { get; set; }
        public string? Descripcion { get; set; }

        /// <summary>Claves de módulos; null no cambia, lista vacía los quita todos.</summary>
        public List<string>? Modulos { get; set; }
    }

}
