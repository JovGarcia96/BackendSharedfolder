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
    }

    public class RolUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NivelAccesoId { get; set; }
        public string? Descripcion { get; set; }
    }

}
