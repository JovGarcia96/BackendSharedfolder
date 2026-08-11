namespace BackendSharedfolder.ModelsDto
{
    public class NivelAccesoDto
    {
        public string Nombre { get; set; }
        public int NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;
    }

    public class NivelAccesoUpdateDto
    {
        public string? Nombre { get; set; }
        public int? NumeroNivel { get; set; }
        public string? Descripcion { get; set; }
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
