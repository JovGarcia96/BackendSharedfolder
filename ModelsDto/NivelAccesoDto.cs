namespace BackendSharedfolder.ModelsDto
{
    public class NivelAccesoDto
    {
        public int Id_Nivel { get; set; }
        public string Nombre { get; set; }
        public int NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }

    public class NivelAccesoUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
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
    }
}
