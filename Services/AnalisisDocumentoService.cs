using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BackendSharedfolder.Models;

namespace BackendSharedfolder.Services
{
    /// <summary>Resultado del análisis de un documento de trámite.</summary>
    public sealed class ResultadoAnalisisDocumento
    {
        public string Estado { get; init; } = "sin_analizar";
        public int Confianza { get; init; }
        public string Resumen { get; init; } = string.Empty;
        public List<string> Hallazgos { get; init; } = [];
        public List<string> Advertencias { get; init; } = [];
        public string? TipoDetectado { get; init; }
        public string? Hash { get; init; }
        public long Tamano { get; init; }
        public DateTime? VencimientoSugerido { get; init; }
        public DateTime? VencimientoOcr { get; init; }
        public bool Vencido { get; init; }
        public bool PorVencer { get; init; }
    }

    /// <summary>
    /// Analiza un documento de trámite sin depender de servicios externos.
    ///
    /// Qué revisa:
    /// - Documentos de texto: que tengan valor y, si el requisito es correo o teléfono,
    ///   que el formato sea válido.
    /// - Documentos de archivo: que el binario exista y se pueda leer, que la firma de
    ///   bytes coincida con la extensión declarada (un .pdf que en realidad es ZIP se
    ///   rechaza), que no esté vacío y que el nombre del archivo se relacione con el
    ///   requisito.
    /// - PDF: versión declarada y número de páginas aproximado (conteo de /Type /Page).
    /// - Duplicados: SHA-256 del contenido contra los demás documentos del expediente.
    /// - Vigencia: si el catálogo define vigencia_dias, sugiere fecha de vencimiento;
    ///   si el documento ya tiene fecha, reporta si está vencido o por vencer (30 días).
    ///
    /// El resultado nunca lanza: los errores de lectura se devuelven como 'rechazado'
    /// con el motivo, para que el expediente pueda señalar el problema.
    /// </summary>
    public sealed class AnalisisDocumentoService
    {
        private readonly FileStorageService _almacenamiento;
        private readonly ILogger<AnalisisDocumentoService> _logger;

        public AnalisisDocumentoService(FileStorageService almacenamiento, ILogger<AnalisisDocumentoService> logger)
        {
            _almacenamiento = almacenamiento;
            _logger = logger;
        }

        public async Task<ResultadoAnalisisDocumento> AnalizarAsync(
            DocumentoTramite documento,
            Archivo? archivo,
            IReadOnlyCollection<DocumentoTramite> otrosDelExpediente,
            CancellationToken ct = default)
        {
            string tipoCampo = (documento.DocumentoRequerido?.TipoCampo ?? "archivo").Trim().ToLowerInvariant();

            if (tipoCampo == "texto")
                return AnalizarTexto(documento);

            var hallazgos = new List<string>();
            var advertencias = new List<string>();
            DateTime? vencimientoSugerido = null;

            if (archivo is null)
            {
                return new ResultadoAnalisisDocumento
                {
                    Estado = "rechazado",
                    Confianza = 0,
                    Resumen = "El requisito no tiene un archivo vinculado; vuelva a subirlo para poder analizarlo.",
                    Hallazgos = ["Sin archivo asociado."]
                };
            }

            byte[] contenido;
            try
            {
                await using var stream = await _almacenamiento.AbrirLecturaAsync(archivo, ct);
                if (stream is null)
                {
                    return new ResultadoAnalisisDocumento
                    {
                        Estado = "rechazado",
                        Confianza = 0,
                        Resumen = "El archivo no está disponible en el almacenamiento (blob o disco).",
                        Hallazgos = ["No se pudo abrir el binario."]
                    };
                }

                using var memoria = new MemoryStream();
                await stream.CopyToAsync(memoria, ct);
                contenido = memoria.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No fue posible leer el archivo del documento {Id}", documento.IdDocumentoTramites);
                return new ResultadoAnalisisDocumento
                {
                    Estado = "rechazado",
                    Confianza = 0,
                    Resumen = "No fue posible leer el archivo para analizarlo.",
                    Hallazgos = [ex.Message]
                };
            }

            if (contenido.Length == 0)
            {
                return new ResultadoAnalisisDocumento
                {
                    Estado = "rechazado",
                    Confianza = 0,
                    Resumen = "El archivo está vacío.",
                    Hallazgos = ["Tamaño 0 bytes."]
                };
            }

            string extension = (Path.GetExtension(archivo.Nombre) ?? string.Empty).Trim().ToLowerInvariant();
            string? tipoDetectado = DetectarTipo(contenido);

            if (tipoDetectado is null)
            {
                hallazgos.Add("La firma de bytes no corresponde a PDF, imagen o documento de Office.");
            }
            else
            {
                hallazgos.Add($"Firma de bytes válida: {tipoDetectado}.");
                if (!ExtensionCoincide(extension, tipoDetectado))
                    hallazgos.Add($"La extensión declarada ({extension}) no coincide con el contenido ({tipoDetectado}).");
            }

            // PDF: versión y páginas.
            if (tipoDetectado == "PDF")
            {
                string cabecera = Encoding.ASCII.GetString(contenido, 0, Math.Min(8, contenido.Length));
                if (cabecera.StartsWith("%PDF-"))
                    hallazgos.Add($"Versión de PDF: {cabecera.Substring(5).Trim()}.");

                int paginas = ContarPaginasPdf(contenido);
                if (paginas > 0)
                    hallazgos.Add($"Páginas detectadas: {paginas}.");
                else
                    advertencias.Add("No se pudo determinar el número de páginas del PDF.");
            }

            if (contenido.Length > _almacenamiento.TamanoMaximoBytes)
                hallazgos.Add($"El archivo supera el límite de {_almacenamiento.TamanoMaximoMb} MB.");

            // Nombre del archivo contra el requisito.
            string requisito = documento.DocumentoRequerido?.Nombre ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(requisito))
            {
                var tokensRequisito = Tokens(requisito);
                var tokensArchivo = Tokens(Path.GetFileNameWithoutExtension(archivo.Nombre));
                if (tokensRequisito.Count > 0 && tokensArchivo.Count > 0 &&
                    !tokensRequisito.Intersect(tokensArchivo, StringComparer.OrdinalIgnoreCase).Any())
                {
                    advertencias.Add($"El nombre del archivo no menciona «{requisito}»; confirme que sea el documento correcto.");
                }
                else
                {
                    hallazgos.Add("El nombre del archivo es coherente con el requisito.");
                }
            }

            string hash = Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant();
            var duplicado = otrosDelExpediente.FirstOrDefault(d =>
                d.IdDocumentoTramites != documento.IdDocumentoTramites &&
                !d.Eliminada &&
                !string.IsNullOrEmpty(d.HashArchivo) &&
                string.Equals(d.HashArchivo, hash, StringComparison.OrdinalIgnoreCase));

            if (duplicado is not null)
            {
                advertencias.Add($"El archivo es idéntico al ya registrado para «{duplicado.DocumentoRequerido?.Nombre ?? "otro requisito"}».");
            }

            // Vigencia.
            int? vigencia = documento.DocumentoRequerido?.VigenciaDias;

            // OCR de vencimiento: en la INE y en la identificación oficial la fecha
            // impresa es la de vencimiento; en el comprobante de domicilio es la de
            // emisión, así que se le suman los 3 meses de vigencia.
            string nombreRequisito = documento.DocumentoRequerido?.Nombre ?? string.Empty;
            var fechaOcr = ExtraerFechaOcr(contenido, nombreRequisito, out string? tipoFechaOcr);
            DateTime? vencimientoOcr = null;
            if (fechaOcr is DateTime detectada)
            {
                vencimientoOcr = tipoFechaOcr == "emision" && vigencia is > 0
                    ? detectada.AddDays(vigencia.Value)
                    : detectada;

                hallazgos.Add(tipoFechaOcr == "emision"
                    ? $"OCR: fecha de emisión {detectada:dd/MM/yyyy}; con vigencia de {vigencia} días vence el {vencimientoOcr:dd/MM/yyyy}."
                    : $"OCR: fecha de vencimiento detectada {vencimientoOcr:dd/MM/yyyy}.");

                if (vencimientoOcr < DateTime.Today)
                    advertencias.Add($"OCR: el documento está vencido desde el {vencimientoOcr:dd/MM/yyyy}.");
            }

            if (documento.FechaVencimiento is null && vigencia is > 0)
            {
                vencimientoSugerido = vencimientoOcr ?? DateTime.Today.AddDays(vigencia.Value);
                hallazgos.Add($"Vigencia del catálogo: {vigencia} días (vence el {vencimientoSugerido:dd/MM/yyyy}).");
            }
            else if (documento.FechaVencimiento is null && vencimientoOcr is not null)
            {
                vencimientoSugerido = vencimientoOcr;
            }

            bool vencido = documento.FechaVencimiento is DateTime fecha && fecha.Date < DateTime.Today;
            bool porVencer = documento.FechaVencimiento is DateTime f2 &&
                             f2.Date >= DateTime.Today &&
                             f2.Date <= DateTime.Today.AddDays(30);

            if (vencido)
                hallazgos.Add($"El documento está vencido desde el {documento.FechaVencimiento:dd/MM/yyyy}.");
            else if (porVencer)
                advertencias.Add($"El documento vence el {documento.FechaVencimiento:dd/MM/yyyy} (menos de 30 días).");

            int confianza = 100 - (hallazgos.Count(h => !h.StartsWith("Firma") && !h.StartsWith("Versión") && !h.StartsWith("Páginas") && !h.StartsWith("El nombre") && !h.StartsWith("Vigencia")) * 30)
                            - advertencias.Count * 15;
            confianza = Math.Clamp(confianza, 0, 100);

            string estado = hallazgos.Any(h => h.Contains("no coincide") || h.Contains("no corresponde") || h.Contains("supera"))
                ? "rechazado"
                : advertencias.Count > 0 ? "observado" : "valido";

            string resumen = estado switch
            {
                "valido" => "Documento válido: el archivo se pudo leer y corresponde al requisito.",
                "observado" => "Documento observado: revise las advertencias antes de aprobarlo.",
                _ => "Documento rechazado: el contenido no cumple con las validaciones."
            };

            return new ResultadoAnalisisDocumento
            {
                Estado = estado,
                Confianza = confianza,
                Resumen = resumen,
                Hallazgos = hallazgos,
                Advertencias = advertencias,
                TipoDetectado = tipoDetectado,
                Hash = hash,
                Tamano = contenido.Length,
                VencimientoSugerido = vencimientoSugerido,
                VencimientoOcr = vencimientoOcr,
                Vencido = vencido,
                PorVencer = porVencer
            };
        }

        private static readonly Regex PatronFecha = new(
            @"\b(\d{1,2})[/\-.](\d{1,2})[/\-.](\d{2,4})\b", RegexOptions.Compiled);

        /// <summary>
        /// Busca la fecha impresa del documento (OCR simplificado sobre el texto del
        /// PDF). Para la INE devuelve la fecha de vencimiento (la más lejana); para el
        /// comprobante de domicilio devuelve la fecha de emisión (la más reciente).
        /// </summary>
        private static DateTime? ExtraerFechaOcr(byte[] contenido, string requisito, out string? tipo)
        {
            tipo = null;
            string texto = requisito.ToLowerInvariant();
            bool esIne = texto.Contains("ine") || texto.Contains("identificaci");
            bool esDomicilio = texto.Contains("comprobante de domicilio") || texto.Contains("domicilio fiscal");
            if (!esIne && !esDomicilio) return null;

            // El contenido del PDF se decodifica como Latin-1 para conservar dígitos
            // aunque el texto esté comprimido; si no hay texto legible no hay OCR.
            string plano = Encoding.Latin1.GetString(contenido);
            var fechas = new List<DateTime>();
            foreach (Match m in PatronFecha.Matches(plano))
            {
                if (!int.TryParse(m.Groups[1].Value, out int dia) ||
                    !int.TryParse(m.Groups[2].Value, out int mes) ||
                    !int.TryParse(m.Groups[3].Value, out int anio)) continue;
                if (anio < 100) anio += 2000;
                if (anio < 2000 || anio > 2100 || mes < 1 || mes > 12 || dia < 1 || dia > 31) continue;
                try { fechas.Add(new DateTime(anio, mes, dia)); } catch (ArgumentOutOfRangeException) { }
            }

            if (fechas.Count == 0) return null;
            var ordenadas = fechas.OrderBy(f => f).ToList();
            if (esDomicilio)
            {
                tipo = "emision";
                return ordenadas[^1];
            }
            tipo = "vencimiento";
            // La fecha de vencimiento de una INE es la más lejana y posterior a hoy.
            var futuras = ordenadas.Where(f => f >= DateTime.Today.AddMonths(-1)).ToList();
            return futuras.Count > 0 ? futuras[^1] : ordenadas[^1];
        }

        private static ResultadoAnalisisDocumento AnalizarTexto(DocumentoTramite documento)
        {
            string valor = documento.ValorTexto?.Trim() ?? string.Empty;
            string requisito = documento.DocumentoRequerido?.Nombre ?? string.Empty;
            var hallazgos = new List<string>();
            var advertencias = new List<string>();

            if (valor.Length == 0)
            {
                return new ResultadoAnalisisDocumento
                {
                    Estado = "rechazado",
                    Confianza = 0,
                    Resumen = "El requisito de texto está vacío.",
                    Hallazgos = ["Sin valor capturado."]
                };
            }

            hallazgos.Add("Valor capturado.");
            bool esCorreo = requisito.Contains("correo", StringComparison.OrdinalIgnoreCase) ||
                            requisito.Contains("email", StringComparison.OrdinalIgnoreCase);
            bool esTelefono = requisito.Contains("tel", StringComparison.OrdinalIgnoreCase) ||
                              requisito.Contains("celular", StringComparison.OrdinalIgnoreCase);

            if (esCorreo && !Regex.IsMatch(valor, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                advertencias.Add("El valor no tiene formato de correo electrónico.");
            else if (esCorreo)
                hallazgos.Add("Formato de correo válido.");

            if (esTelefono)
            {
                string digitos = new string(valor.Where(char.IsDigit).ToArray());
                if (digitos.Length != 10)
                    advertencias.Add("El teléfono debe tener exactamente 10 dígitos.");
                else
                    hallazgos.Add("Teléfono con 10 dígitos válido.");
            }

            return new ResultadoAnalisisDocumento
            {
                Estado = advertencias.Count > 0 ? "observado" : "valido",
                Confianza = advertencias.Count > 0 ? 70 : 100,
                Resumen = advertencias.Count > 0 ? "Texto observado: revise el formato." : "Texto válido.",
                Hallazgos = hallazgos,
                Advertencias = advertencias
            };
        }

        /// <summary>Firma de bytes → tipo real. Null cuando no reconoce el contenido.</summary>
        public static string? DetectarTipo(byte[] bytes)
        {
            if (bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D)
                return "PDF";
            if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                return "PNG";
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                return "JPEG";
            if (bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04)
            {
                string texto = Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 4096));
                if (texto.Contains("word/", StringComparison.OrdinalIgnoreCase)) return "DOCX";
                if (texto.Contains("xl/", StringComparison.OrdinalIgnoreCase)) return "XLSX";
                return "ZIP";
            }
            return null;
        }

        private static bool ExtensionCoincide(string extension, string tipo) => extension switch
        {
            ".pdf" => tipo == "PDF",
            ".png" => tipo == "PNG",
            ".jpg" or ".jpeg" => tipo == "JPEG",
            ".docx" => tipo == "DOCX" || tipo == "ZIP",
            ".xlsx" => tipo == "XLSX" || tipo == "ZIP",
            _ => true
        };

        private static int ContarPaginasPdf(byte[] bytes)
        {
            // Aproximación sin dependencias: cuenta objetos "/Type /Page" (no "/Pages").
            string texto = Encoding.Latin1.GetString(bytes);
            int paginas = 0;
            int indice = 0;
            while ((indice = texto.IndexOf("/Type", indice, StringComparison.Ordinal)) >= 0)
            {
                int fin = texto.IndexOf("endobj", indice, StringComparison.Ordinal);
                string bloque = texto.Substring(indice, Math.Min(fin < 0 ? 40 : fin - indice, 40));
                if (Regex.IsMatch(bloque, @"/Type\s*/Page\b")) paginas++;
                indice += 5;
            }
            return paginas;
        }

        private static List<string> Tokens(string texto)
        {
            string normalizado = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return Regex.Split(sb.ToString().ToLowerInvariant(), @"[^a-z0-9]+")
                .Where(t => t.Length > 2)
                .Distinct()
                .ToList();
        }
    }
}
