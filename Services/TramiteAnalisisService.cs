using BackendSharedfolder.Data;
using BackendSharedfolder.ModelsDto;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Analiza un documento de trámite y deja el resultado en la fila: estado de
    /// validación, resumen legible, huella del archivo y fecha de vencimiento
    /// sugerida por la vigencia del catálogo (si el usuario no capturó una).
    ///
    /// Lo usan el controlador de documentos (al subir o reemplazar un archivo) y el
    /// de trámites (análisis manual de un documento o de todo el expediente).
    /// </summary>
    public sealed class TramiteAnalisisService
    {
        private readonly ApplicationDbContext _context;
        private readonly AnalisisDocumentoService _analisis;

        public TramiteAnalisisService(ApplicationDbContext context, AnalisisDocumentoService analisis)
        {
            _context = context;
            _analisis = analisis;
        }

        public async Task<AnalisisDocumentoRespuestaDto?> AnalizarAsync(int documentoId, int usuarioId, CancellationToken ct = default)
        {
            var documento = await _context.DocumentosTramites
                .Include(d => d.Carpeta)
                .Include(d => d.DocumentoRequerido)
                .Include(d => d.Archivo)
                .FirstOrDefaultAsync(d => d.IdDocumentoTramites == documentoId && !d.Eliminada, ct);

            if (documento is null) return null;

            var otros = await _context.DocumentosTramites
                .AsNoTracking()
                .Include(d => d.DocumentoRequerido)
                .Where(d => d.CarpetaId == documento.CarpetaId && !d.Eliminada)
                .ToListAsync(ct);

            var resultado = await _analisis.AnalizarAsync(documento, documento.Archivo, otros, ct);

            documento.EstadoValidacion = resultado.Estado;
            documento.ResultadoAnalisis = ConstruirResumen(resultado);
            documento.AnalizadoEn = DateTime.Now;
            documento.AnalizadoPorUsuarioId = usuarioId;
            documento.HashArchivo = resultado.Hash;

            // La fecha leída por OCR manda sobre la vigencia genérica del catálogo.
            if (documento.FechaVencimiento is null &&
                (resultado.VencimientoOcr ?? resultado.VencimientoSugerido) is DateTime sugerida)
                documento.FechaVencimiento = sugerida;

            documento.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync(ct);

            return new AnalisisDocumentoRespuestaDto
            {
                DocumentoId = documento.IdDocumentoTramites,
                Estado = resultado.Estado,
                Confianza = resultado.Confianza,
                Resumen = resultado.Resumen,
                Hallazgos = resultado.Hallazgos,
                Advertencias = resultado.Advertencias,
                TipoDetectado = resultado.TipoDetectado,
                Hash = resultado.Hash,
                Tamano = resultado.Tamano,
                VencimientoSugerido = resultado.VencimientoOcr ?? resultado.VencimientoSugerido,
                FechaVencimiento = documento.FechaVencimiento,
                Vencido = documento.FechaVencimiento is DateTime fv && fv.Date < DateTime.Today,
                PorVencer = documento.FechaVencimiento is DateTime fp &&
                            fp.Date >= DateTime.Today && fp.Date <= DateTime.Today.AddDays(30)
            };
        }

        /// <summary>Texto único que se guarda en resultado_analisis (máx. 2000).</summary>
        private static string ConstruirResumen(ResultadoAnalisisDocumento r)
        {
            var lineas = new List<string> { r.Resumen };
            if (r.Hallazgos.Count > 0)
                lineas.Add("Hallazgos: " + string.Join(" ", r.Hallazgos));
            if (r.Advertencias.Count > 0)
                lineas.Add("Advertencias: " + string.Join(" ", r.Advertencias));

            string texto = string.Join(" ", lineas);
            return texto.Length <= 2000 ? texto : texto[..2000];
        }
    }
}
