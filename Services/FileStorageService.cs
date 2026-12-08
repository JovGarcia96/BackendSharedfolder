using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using BackendSharedfolder.Models;
using Microsoft.AspNetCore.Http;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Metadatos del archivo ya validado y escrito en disco. No contiene rutas absolutas
    /// hacia el cliente: <see cref="NombreEnDisco"/> es lo único que se persiste en la base
    /// (columna ruta_archivo) y con eso se resuelve la descarga.
    /// </summary>
    public sealed class ResultadoAlmacenamiento
    {
        public required string NombreOriginal { get; init; }
        public required string NombreEnDisco { get; init; }
        public required string RutaFisica { get; init; }
        public required string Extension { get; init; }
        public required string TipoMime { get; init; }
        public required string TipoArchivo { get; init; }
        public required long Tamano { get; init; }
        public required string TamanoLegible { get; init; }
        public required string HashSha256 { get; init; }

        /// <summary>Contenedor de Azure donde quedó el blob; null si se guardó en disco local.</summary>
        public string? ContenedorAzure { get; init; }

        /// <summary>URL completa del blob en Azure; null si se guardó en disco local.</summary>
        public string? RutaAzure { get; init; }
    }

    /// <summary>
    /// Resultado de una operación de almacenamiento: o trae los datos del archivo guardado o
    /// trae el mensaje y el código HTTP con el que el controlador debe responder. Se evita
    /// lanzar excepciones para los errores esperables (extensión, tamaño, firma inválida).
    /// </summary>
    public sealed class ResultadoGuardado
    {
        public bool Exitoso { get; private init; }
        public int CodigoHttp { get; private init; }
        public string? Error { get; private init; }
        public ResultadoAlmacenamiento? Datos { get; private init; }

        public static ResultadoGuardado Correcto(ResultadoAlmacenamiento datos) => new()
        {
            Exitoso = true,
            CodigoHttp = StatusCodes.Status201Created,
            Datos = datos
        };

        public static ResultadoGuardado Fallo(string error, int codigo = StatusCodes.Status400BadRequest) => new()
        {
            Exitoso = false,
            CodigoHttp = codigo,
            Error = error
        };
    }

    /// <summary>
    /// Almacenamiento local de archivos con validación de seguridad.
    ///
    /// Decisiones:
    /// - El nombre en disco es siempre un GUID + la extensión validada: el nombre que envía el
    ///   cliente nunca toca el sistema de archivos, lo que elimina el path traversal
    ///   ("../../appsettings.json", rutas absolutas de Windows, etc.).
    /// - La extensión se contrasta contra una lista blanca configurable y el tipo MIME real se
    ///   deduce de la firma de bytes (magic numbers), no del header Content-Type, que el
    ///   cliente puede falsificar. Los .docx/.xlsx son ZIP: además de la firma se revisa el
    ///   contenido del paquete para confirmar que es un documento de Word o de Excel.
    /// - Se calcula SHA-256 de lo guardado para poder detectar alteraciones del archivo en disco.
    /// - Si algo falla después de escribir, el archivo parcial se borra para no dejar huérfanos.
    ///
    /// Almacenamiento: si existe "Archivos:Azure:ConnectionString" (o la variable de entorno
    /// AZURE_STORAGE_CONNECTION_STRING), el binario se sube a Azure Blob Storage en el contenedor
    /// "Archivos:Azure:Contenedor" (por defecto findrive-documentos) y se guardan en la tabla
    /// nombre_blob_azure, contenedor_azure y ruta_azure. Sin cadena de conexión se usa el disco
    /// local (wwwroot/uploads) para desarrollo. La descarga siempre pasa por la API (ACL), nunca
    /// se entrega la URL del blob al cliente.
    ///
    /// Configuración (appsettings):
    ///   Archivos:TamanoMaximoMB          (por defecto 25)
    ///   Archivos:ExtensionesPermitidas   (por defecto .pdf, .docx, .xlsx, .png, .jpg, .jpeg)
    ///   Archivos:RutaBase                (por defecto wwwroot/uploads)
    ///   Archivos:Azure:ConnectionString  (vacío = almacenamiento local)
    ///   Archivos:Azure:Contenedor        (por defecto findrive-documentos)
    ///
    /// Nota: la API no expone la carpeta de uploads como estáticos; las descargas pasan por
    /// ArchivosController para que la ACL se aplique también al binario.
    /// </summary>
    public sealed class FileStorageService
    {
        /// <summary>Tamaño máximo por defecto, en megabytes.</summary>
        public const int TamanoMaximoPorDefectoMb = 25;

        private const int BytesFirma = 512;

        // Tipo MIME que puede tener cada extensión permitida. Para OOXML se aceptan también
        // "application/zip" y "application/octet-stream" porque navegadores y clientes los
        // envían con frecuencia al subir .docx/.xlsx.
        private static readonly Dictionary<string, string[]> MimesAceptadosPorExtension = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = new[] { "application/pdf" },
            [".docx"] = new[]
            {
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "application/zip",
                "application/octet-stream"
            },
            [".xlsx"] = new[]
            {
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "application/zip",
                "application/octet-stream"
            },
            [".png"] = new[] { "image/png" },
            [".jpg"] = new[] { "image/jpeg" },
            [".jpeg"] = new[] { "image/jpeg" }
        };

        private static readonly HashSet<string> ExtensionesPorDefecto = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".docx", ".xlsx", ".png", ".jpg", ".jpeg"
        };

        private readonly string _rutaBase;
        private readonly BlobContainerClient? _contenedor;
        private readonly BlobServiceClient? _servicioAzure;
        private readonly string _contenedorNombre = "findrive-documentos";

        /// <summary>True cuando Azure Blob Storage está configurado y el contenedor es accesible.</summary>
        public bool UsaAzure => _contenedor is not null;

        /// <summary>Nombre del contenedor efectivo (Azure) o null en modo local.</summary>
        public string? ContenedorAzure => _contenedor is null ? null : _contenedorNombre;

        /// <summary>Motivo por el que Azure no se pudo inicializar (para diagnóstico); null si no aplica.</summary>
        public string? AdvertenciaAzure { get; }

        public FileStorageService(IConfiguration configuration, IWebHostEnvironment environment)
        {
            // La ruta puede ser relativa al contenido de la aplicación (por defecto) o absoluta.
            var configurada = configuration["Archivos:RutaBase"];
            var ruta = string.IsNullOrWhiteSpace(configurada) ? Path.Combine("wwwroot", "uploads") : configurada.Trim();

            _rutaBase = Path.GetFullPath(Path.IsPathRooted(ruta)
                ? ruta
                : Path.Combine(environment.ContentRootPath, ruta));

            var mb = int.TryParse(configuration["Archivos:TamanoMaximoMB"], out int valor) && valor > 0
                ? valor
                : TamanoMaximoPorDefectoMb;
            TamanoMaximoBytes = mb * 1024L * 1024L;
            TamanoMaximoMb = mb;

            var permitidas = configuration.GetSection("Archivos:ExtensionesPermitidas").Get<string[]>();
            var lista = permitidas is { Length: > 0 } ? permitidas : ExtensionesPorDefecto.ToArray();
            ExtensionesPermitidas = lista
                .Select(NormalizarExtension)
                .Where(e => e.Length > 1)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var cadenaAzure = configuration["Archivos:Azure:ConnectionString"];
            if (string.IsNullOrWhiteSpace(cadenaAzure))
                cadenaAzure = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

            if (!string.IsNullOrWhiteSpace(cadenaAzure))
            {
                var contenedorConfigurado = configuration["Archivos:Azure:Contenedor"];
                _contenedorNombre = string.IsNullOrWhiteSpace(contenedorConfigurado)
                    ? "findrive-documentos"
                    : contenedorConfigurado.Trim();

                try
                {
                    // Se conserva el cliente del servicio para poder abrir otros contenedores de la
                    // misma cuenta (archivos heredados guardados en un contenedor distinto).
                    var servicio = new BlobServiceClient(cadenaAzure.Trim());
                    var cliente = servicio.GetBlobContainerClient(_contenedorNombre);
                    cliente.CreateIfNotExists();
                    _servicioAzure = servicio;
                    _contenedor = cliente;
                }
                catch (Exception ex)
                {
                    // Si Azure no responde al arrancar, la API sigue operativa con disco local y
                    // deja constancia del motivo; nunca se pierde la subida del usuario.
                    AdvertenciaAzure = $"No fue posible inicializar Azure Blob Storage ({_contenedorNombre}): {ex.Message}. Se usará almacenamiento local.";
                }
            }
        }

        /// <summary>Límite efectivo de tamaño por archivo, en bytes.</summary>
        public long TamanoMaximoBytes { get; }

        /// <summary>Límite efectivo en MB (para los mensajes de error).</summary>
        public int TamanoMaximoMb { get; }

        /// <summary>Extensiones (con punto y en minúsculas) que acepta la carga.</summary>
        public IReadOnlySet<string> ExtensionesPermitidas { get; }

        /// <summary>
        /// Valida y guarda un archivo subido. Devuelve el resultado con los metadatos a persistir
        /// o el motivo del rechazo; en caso de error nunca deja el archivo en disco.
        /// </summary>
        public async Task<ResultadoGuardado> GuardarAsync(IFormFile archivo, CancellationToken ct = default)
        {
            if (archivo is null || archivo.Length == 0)
                return ResultadoGuardado.Fallo("El archivo está vacío o no se recibió.");

            if (archivo.Length > TamanoMaximoBytes)
                return ResultadoGuardado.Fallo($"El archivo supera el tamaño máximo permitido ({TamanoMaximoMb} MB).");

            var nombreOriginal = SanearNombre(archivo.FileName);
            var extension = NormalizarExtension(Path.GetExtension(nombreOriginal));

            if (extension.Length == 0 || !ExtensionesPermitidas.Contains(extension))
                return ResultadoGuardado.Fallo(
                    $"Extensión no permitida. Solo se aceptan: {string.Join(", ", ExtensionesPermitidas.OrderBy(e => e))}.");

            // Copia en memoria (acotada por el límite de tamaño): permite validar firma, revisar
            // el ZIP de OOXML y calcular el hash sin volver a leer el formulario.
            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria, ct);
            memoria.Position = 0;

            if (memoria.Length > TamanoMaximoBytes)
                return ResultadoGuardado.Fallo($"El archivo supera el tamaño máximo permitido ({TamanoMaximoMb} MB).");

            var tipoMimeDetectado = DetectarTipoMime(memoria);
            memoria.Position = 0;

            var mimesAceptados = MimesAceptadosPorExtension.TryGetValue(extension, out var mimes)
                ? mimes
                : new[] { TipoMimePorExtension(extension) };

            if (tipoMimeDetectado is null || !mimesAceptados.Contains(tipoMimeDetectado))
                return ResultadoGuardado.Fallo(
                    "El contenido del archivo no corresponde a su extensión (la firma de bytes no coincide).");

            // Defensa en profundidad: si el cliente declaró un tipo concreto y no es coherente
            // con la extensión, se rechaza aunque el contenido haya pasado la firma.
            var declarado = archivo.ContentType?.Split(';')[0].Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(declarado) && declarado != "application/octet-stream" && !mimesAceptados.Contains(declarado))
                return ResultadoGuardado.Fallo("El tipo MIME declarado no corresponde con la extensión del archivo.");

            var nombreEnDisco = $"{Guid.NewGuid():N}{extension}";

            memoria.Position = 0;
            var hash = Convert.ToHexString(SHA256.HashData(memoria)).ToLowerInvariant();

            if (_contenedor is not null)
            {
                // Azure Blob Storage: el nombre del blob es el GUID + extensión; la URL completa
                // se conserva en ruta_azure para auditoría, pero el cliente nunca la recibe.
                var blob = _contenedor.GetBlobClient(nombreEnDisco);

                memoria.Position = 0;
                await blob.UploadAsync(
                    memoria,
                    new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders { ContentType = TipoMimePorExtension(extension) }
                    },
                    ct);

                return ResultadoGuardado.Correcto(new ResultadoAlmacenamiento
                {
                    NombreOriginal = nombreOriginal,
                    NombreEnDisco = nombreEnDisco,
                    RutaFisica = blob.Uri.ToString(),
                    Extension = extension,
                    TipoMime = TipoMimePorExtension(extension),
                    TipoArchivo = TipoArchivoDesdeExtension(extension),
                    Tamano = memoria.Length,
                    TamanoLegible = FormatearTamano(memoria.Length),
                    HashSha256 = hash,
                    ContenedorAzure = _contenedorNombre,
                    RutaAzure = blob.Uri.ToString()
                });
            }

            var rutaFisica = ObtenerRutaFisica(nombreEnDisco);

            try
            {
                Directory.CreateDirectory(_rutaBase);

                await using (var salida = new FileStream(rutaFisica, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    memoria.Position = 0;
                    await memoria.CopyToAsync(salida, ct);
                }

                return ResultadoGuardado.Correcto(new ResultadoAlmacenamiento
                {
                    NombreOriginal = nombreOriginal,
                    NombreEnDisco = nombreEnDisco,
                    RutaFisica = rutaFisica,
                    Extension = extension,
                    TipoMime = TipoMimePorExtension(extension),
                    TipoArchivo = TipoArchivoDesdeExtension(extension),
                    Tamano = memoria.Length,
                    TamanoLegible = FormatearTamano(memoria.Length),
                    HashSha256 = hash
                });
            }
            catch
            {
                // Si la escritura falló a medias, el archivo parcial no debe quedarse en disco.
                EliminarSiExiste(nombreEnDisco);
                throw;
            }
        }

        /// <summary>
        /// Resuelve la ruta física de un nombre en disco y verifica que quede dentro de la base
        /// de almacenamiento. Aunque el nombre lo genera el servidor, la comprobación protege
        /// frente a valores antiguos o manipulados que llegaran a la columna ruta_archivo.
        /// </summary>
        public string ObtenerRutaFisica(string nombreEnDisco)
        {
            if (string.IsNullOrWhiteSpace(nombreEnDisco) ||
                nombreEnDisco != Path.GetFileName(nombreEnDisco) ||
                nombreEnDisco.Contains("..", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Nombre de archivo en disco no válido.");
            }

            var ruta = Path.GetFullPath(Path.Combine(_rutaBase, nombreEnDisco));
            var prefijo = _rutaBase.EndsWith(Path.DirectorySeparatorChar)
                ? _rutaBase
                : _rutaBase + Path.DirectorySeparatorChar;

            if (!ruta.StartsWith(prefijo, StringComparison.Ordinal))
                throw new InvalidOperationException("La ruta resultante queda fuera del almacenamiento permitido.");

            return ruta;
        }

        /// <summary>Indica si el archivo existe físicamente en el almacenamiento.</summary>
        public bool ExisteEnDisco(string? nombreEnDisco)
        {
            if (string.IsNullOrWhiteSpace(nombreEnDisco)) return false;

            try
            {
                return File.Exists(ObtenerRutaFisica(nombreEnDisco));
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Abre el contenido del archivo para la descarga, respetando el origen real: blob de
        /// Azure (nombre_blob_azure), disco local (ruta_archivo) o una URL de Azure heredada
        /// (ruta_azure). Devuelve null si el binario no está disponible en ninguno de ellos.
        /// </summary>
        public async Task<Stream?> AbrirLecturaAsync(Archivo archivo, CancellationToken ct = default)
        {
            var nombre = archivo.NombreBlobAzure ?? archivo.RutaArchivo;

            if (_contenedor is not null && !string.IsNullOrWhiteSpace(nombre))
            {
                try
                {
                    var contenedor = string.IsNullOrWhiteSpace(archivo.ContenedorAzure)
                        ? _contenedor
                        : ObtenerContenedor(archivo.ContenedorAzure.Trim());
                    var blob = contenedor.GetBlobClient(nombre);

                    if (await blob.ExistsAsync(ct))
                        return await blob.OpenReadAsync(cancellationToken: ct);
                }
                catch (Exception)
                {
                    // Se intenta el resto de orígenes antes de responder 404.
                }
            }

            if (!string.IsNullOrWhiteSpace(nombre))
            {
                try
                {
                    var ruta = ObtenerRutaFisica(nombre);
                    if (File.Exists(ruta))
                        return new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
                }
                catch (InvalidOperationException)
                {
                    // Nombre no válido para disco: se prueba la URL heredada.
                }
            }

            if (!string.IsNullOrWhiteSpace(archivo.RutaAzure) &&
                Uri.TryCreate(archivo.RutaAzure, UriKind.Absolute, out var url) &&
                (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp))
            {
                try
                {
                    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
                    var respuesta = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                    if (respuesta.IsSuccessStatusCode)
                        return await respuesta.Content.ReadAsStreamAsync(ct);
                }
                catch (HttpRequestException)
                {
                    // Sin conectividad o blob eliminado: se responde como no disponible.
                }
            }

            return null;
        }

        /// <summary>
        /// Abre un archivo por su nombre en disco (GUID + extensión), sin pasar por la tabla de
        /// archivos. Se usa para recursos del sistema como la foto de perfil, que no viven en una
        /// carpeta del usuario pero sí en el mismo almacenamiento (Azure o disco local).
        /// Devuelve null si el nombre no es válido o el binario no existe.
        /// </summary>
        public async Task<Stream?> AbrirPorNombreAsync(string? nombreEnDisco, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(nombreEnDisco)) return null;

            // Solo se aceptan nombres generados por el servidor: 32 hex + extensión simple.
            if (!Regex.IsMatch(nombreEnDisco, @"^[a-f0-9]{32}\.[a-z0-9]{1,9}$"))
                return null;

            if (_contenedor is not null)
            {
                try
                {
                    var blob = _contenedor.GetBlobClient(nombreEnDisco);
                    if (await blob.ExistsAsync(ct))
                        return await blob.OpenReadAsync(cancellationToken: ct);
                }
                catch (Exception)
                {
                    // Si Azure no responde se intenta el disco local.
                }
            }

            try
            {
                var ruta = ObtenerRutaFisica(nombreEnDisco);
                if (File.Exists(ruta))
                    return new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            }
            catch (InvalidOperationException)
            {
                // Nombre no válido para el almacenamiento local.
            }

            return null;
        }

        /// <summary>
        /// Devuelve el cliente del contenedor indicado en la misma cuenta de almacenamiento.
        /// Antes se construía con <c>new BlobContainerClient(_contenedor.Uri.ToString(), ...)</c>,
        /// que interpreta el primer argumento como cadena de conexión y lanzaba excepción: la
        /// descarga de esos archivos terminaba como "binario no disponible" (404).
        /// </summary>
        private BlobContainerClient ObtenerContenedor(string nombreContenedor)
        {
            if (_contenedor is null) throw new InvalidOperationException("Azure Blob Storage no está configurado.");
            if (string.Equals(nombreContenedor, _contenedorNombre, StringComparison.OrdinalIgnoreCase))
                return _contenedor;

            return _servicioAzure?.GetBlobContainerClient(nombreContenedor) ?? _contenedor;
        }

        /// <summary>Borra el archivo del disco si existe; no falla si ya no está.</summary>
        public void EliminarSiExiste(string? nombreEnDisco)
        {
            if (string.IsNullOrWhiteSpace(nombreEnDisco)) return;

            if (_contenedor is not null)
            {
                try
                {
                    _contenedor.GetBlobClient(nombreEnDisco).DeleteIfExists();
                }
                catch (Exception)
                {
                    // El blob pudo borrarse antes o Azure no responde: no se oculta el error original.
                }
            }

            try
            {
                var ruta = ObtenerRutaFisica(nombreEnDisco);
                if (File.Exists(ruta)) File.Delete(ruta);
            }
            catch (IOException)
            {
                // El archivo está bloqueado por otro proceso: se deja para limpieza posterior.
            }
            catch (UnauthorizedAccessException)
            {
                // Sin permisos para borrar: se ignora para no ocultar el error original.
            }
            catch (InvalidOperationException)
            {
                // Nombre inválido: no hay nada que borrar.
            }
        }

        /// <summary>
        /// Deduce el tipo MIME real a partir de los primeros bytes del contenido. Devuelve null
        /// cuando la firma no corresponde a ninguno de los formatos soportados.
        /// </summary>
        public static string? DetectarTipoMime(Stream contenido)
        {
            if (!contenido.CanSeek)
                throw new ArgumentException("El contenido debe permitir posicionamiento para validar la firma.", nameof(contenido));

            var firma = new byte[BytesFirma];
            var posicionOriginal = contenido.Position;
            contenido.Position = 0;

            int leidos = 0;
            int leido;
            while (leidos < firma.Length && (leido = contenido.Read(firma, leidos, firma.Length - leidos)) > 0)
                leidos += leido;

            contenido.Position = posicionOriginal;

            // %PDF-
            if (leidos >= 5 && firma[0] == 0x25 && firma[1] == 0x50 && firma[2] == 0x44 && firma[3] == 0x46)
                return "application/pdf";

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (leidos >= 8 && firma[0] == 0x89 && firma[1] == 0x50 && firma[2] == 0x4E && firma[3] == 0x47 &&
                firma[4] == 0x0D && firma[5] == 0x0A && firma[6] == 0x1A && firma[7] == 0x0A)
                return "image/png";

            // JPEG: FF D8 FF
            if (leidos >= 3 && firma[0] == 0xFF && firma[1] == 0xD8 && firma[2] == 0xFF)
                return "image/jpeg";

            // ZIP (PK\x03\x04): contenedor de .docx / .xlsx, hay que revisar el paquete.
            if (leidos >= 4 && firma[0] == 0x50 && firma[1] == 0x4B && firma[2] == 0x03 && firma[3] == 0x04)
                return DetectarTipoOoxml(contenido);

            return null;
        }

        /// <summary>
        /// Distingue un .docx de un .xlsx revisando el contenido del paquete ZIP: ambos son OOXML,
        /// pero solo los documentos de Word llevan la carpeta word/ y los de Excel la carpeta xl/.
        /// Un ZIP cualquiera (por ejemplo un .zip renombrado) no tiene [Content_Types].xml y se rechaza.
        /// </summary>
        private static string? DetectarTipoOoxml(Stream contenido)
        {
            var posicionOriginal = contenido.Position;
            try
            {
                contenido.Position = 0;
                using var zip = new ZipArchive(contenido, ZipArchiveMode.Read, leaveOpen: true);

                bool tieneTipos = false;
                bool esWord = false;
                bool esExcel = false;

                foreach (var entrada in zip.Entries)
                {
                    var nombre = entrada.FullName;

                    if (nombre.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase)) tieneTipos = true;
                    else if (nombre.StartsWith("word/", StringComparison.OrdinalIgnoreCase)) esWord = true;
                    else if (nombre.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)) esExcel = true;
                }

                if (!tieneTipos) return null;
                if (esWord) return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                if (esExcel) return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                return null;
            }
            catch (InvalidDataException)
            {
                return null;
            }
            finally
            {
                contenido.Position = posicionOriginal;
            }
        }

        /// <summary>
        /// Limpia el nombre enviado por el cliente: quita cualquier componente de ruta y los
        /// caracteres reservados o de control. Se usa para el nombre visible (columna nombre),
        /// no para el nombre en disco.
        /// </summary>
        public static string SanearNombre(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "archivo";

            // Se convierten las barras invertidas en "/" antes de GetFileName para que una ruta
            // estilo Windows ("C:\temp\x.pdf") se reduzca al nombre también cuando el servidor
            // corre en Linux (donde "\" no es separador y quedaría dentro del nombre).
            var candidato = nombre.Trim().Replace('\\', '/');
            var limpio = Path.GetFileName(candidato);
            var constructor = new StringBuilder(limpio.Length);

            foreach (var caracter in limpio)
            {
                if (char.IsControl(caracter)) continue;
                if (caracter is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|') continue;
                constructor.Append(caracter);
            }

            limpio = constructor.ToString().Trim();

            if (limpio.Length == 0) limpio = "archivo";

            if (limpio.Length > 255)
            {
                var extension = Path.GetExtension(limpio);
                var maximo = Math.Max(1, 255 - extension.Length);
                limpio = string.Concat(limpio.AsSpan(0, maximo), extension);
            }

            return limpio;
        }

        /// <summary>
        /// Normaliza una extensión a ".ext" en minúsculas. Devuelve cadena vacía si el valor no
        /// es una extensión simple (bloquea "..", "a/b", ".tar.gz", etc.).
        /// </summary>
        public static string NormalizarExtension(string? extension)
        {
            if (string.IsNullOrWhiteSpace(extension)) return string.Empty;

            var valor = extension.Trim().ToLowerInvariant();
            if (!valor.StartsWith('.')) valor = "." + valor;

            return Regex.IsMatch(valor, @"^\.[a-z0-9]{1,9}$") ? valor : string.Empty;
        }

        /// <summary>Tipo MIME canónico para la extensión (el que se devuelve en la descarga).</summary>
        public static string TipoMimePorExtension(string? extension) => NormalizarExtension(extension) switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };

        /// <summary>Categoría corta que se guarda en la columna tipo_archivo.</summary>
        public static string TipoArchivoDesdeExtension(string? extension) => NormalizarExtension(extension) switch
        {
            ".pdf" => "pdf",
            ".docx" => "word",
            ".xlsx" => "excel",
            ".png" or ".jpg" or ".jpeg" => "imagen",
            _ => "otro"
        };

        /// <summary>Tamaño legible (por ejemplo "1.4 MB") para la columna tamano_legible.</summary>
        public static string FormatearTamano(long bytes)
        {
            string[] unidades = { "B", "KB", "MB", "GB", "TB" };
            double valor = bytes;
            int indice = 0;

            while (valor >= 1024 && indice < unidades.Length - 1)
            {
                valor /= 1024;
                indice++;
            }

            return indice == 0 ? $"{bytes} B" : $"{valor:0.#} {unidades[indice]}";
        }
    }
}
