using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Security
{
    /// <summary>
    /// Proyección mínima de una carpeta (id, padre y dueño) usada para resolver el árbol de
    /// acceso en memoria sin arrastrar la entidad completa.
    /// </summary>
    internal readonly record struct CarpetaBasica(int Id, int? CarpetaPadreId, int UsuarioPropietarioId);

    /// <summary>
    /// Nivel efectivo de un usuario sobre un archivo o carpeta.
    ///
    /// La tabla <c>comparticiones</c> no tiene una columna "permiso" textual, sino flags
    /// granulares (can_ver, can_leer, can_escribir, can_modificar, can_eliminar, can_imprimir);
    /// este enum resume esos flags en una escala ordenable para que el servidor compare con
    /// una sola condición en lugar de repetir combinaciones de booleanos.
    /// </summary>
    public enum NivelPermiso
    {
        /// <summary>Sin acceso (no hay compartición activa ni propiedad).</summary>
        Ninguno = 0,

        /// <summary>Solo metadatos: ve el recurso en listados pero no puede descargarlo.</summary>
        Ver = 1,

        /// <summary>Puede consultar y descargar (leer).</summary>
        Leer = 2,

        /// <summary>Puede renombrar, mover y subir contenido dentro de la carpeta.</summary>
        Editar = 3,

        /// <summary>Delegación total: además de editar, puede compartir y revocar accesos.</summary>
        Compartir = 4,

        /// <summary>Dueño del recurso (o de una carpeta contenedora). Siempre tiene acceso.</summary>
        Propietario = 5
    }

    /// <summary>
    /// Traducción entre el nivel textual que usa la API ("ver", "leer", "editar", "compartir")
    /// y los flags granulares del modelo. Al centralizarla se evita que un controlador acepte
    /// combinaciones incoherentes (por ejemplo can_escribir sin can_ver).
    /// </summary>
    public static class PermisosRecurso
    {
        public const string Ver = "ver";
        public const string Leer = "leer";
        public const string Editar = "editar";
        public const string Compartir = "compartir";

        /// <summary>Niveles aceptados por la API, de menor a mayor privilegio.</summary>
        public static readonly string[] Niveles = { Ver, Leer, Editar, Compartir };

        /// <summary>
        /// Normaliza el permiso recibido (minúsculas, sin espacios) y devuelve null si no es
        /// un nivel conocido: así el controlador responde 400 en lugar de guardar basura.
        /// </summary>
        public static string? Normalizar(string? permiso)
        {
            if (string.IsNullOrWhiteSpace(permiso)) return null;
            var valor = permiso.Trim().ToLowerInvariant();
            return Niveles.Contains(valor) ? valor : null;
        }

        /// <summary>
        /// Aplica un nivel textual sobre los flags de la compartición. Cada nivel es un
        /// superconjunto del anterior, de modo que un "compartir" siempre incluye lectura.
        /// </summary>
        public static void Aplicar(Comparticion comparticion, string permiso)
        {
            comparticion.CanVer = true;
            comparticion.CanLeer = permiso is Leer or Editar or Compartir;
            comparticion.CanImprimir = comparticion.CanLeer;
            comparticion.CanDescargar = comparticion.CanLeer;
            comparticion.CanCopiar = comparticion.CanLeer;
            comparticion.CanEscribir = permiso is Editar or Compartir;
            comparticion.CanModificar = comparticion.CanEscribir;
            comparticion.CanMover = comparticion.CanEscribir;

            // can_eliminar es el flag de mayor privilegio y funciona como marca del nivel
            // "compartir": solo ese nivel permite administrar la compartición y borrar.
            comparticion.CanEliminar = permiso == Compartir;
            comparticion.CanCompartir = permiso == Compartir;
        }

        /// <summary>Aplica sobre la fila los flags granulares elegidos en la interfaz.</summary>
        public static void AplicarFlags(Comparticion comparticion, PermisosArchivo permisos)
        {
            comparticion.CanVer = permisos.Ver;
            comparticion.CanLeer = permisos.Leer;
            comparticion.CanDescargar = permisos.Descargar;
            comparticion.CanImprimir = permisos.Imprimir;
            comparticion.CanEscribir = permisos.Modificar || permisos.Mover;
            comparticion.CanModificar = permisos.Modificar;
            comparticion.CanMover = permisos.Mover;
            comparticion.CanCopiar = permisos.Copiar;
            comparticion.CanEliminar = permisos.Eliminar;
            comparticion.CanCompartir = permisos.Compartir;
        }

        /// <summary>
        /// Resume los flags de una fila existente en un nivel ordenable. Si la fila trae una
        /// combinación atípica (datos heredados) se toma el mayor nivel que sus flags permitan,
        /// pero nunca se asciende a "compartir" sin can_eliminar.
        /// </summary>
        public static NivelPermiso Nivel(Comparticion comparticion)
        {
            if (!comparticion.CanVer) return NivelPermiso.Ninguno;

            var nivel = NivelPermiso.Ver;
            if (comparticion.CanLeer) nivel = NivelPermiso.Leer;
            if (comparticion.CanLeer && comparticion.CanEscribir && comparticion.CanModificar) nivel = NivelPermiso.Editar;
            if (nivel == NivelPermiso.Editar && comparticion.CanEliminar) nivel = NivelPermiso.Compartir;
            return nivel;
        }

        /// <summary>Nombre del nivel tal como se devuelve en los DTO.</summary>
        public static string Nombre(NivelPermiso nivel) => nivel switch
        {
            NivelPermiso.Propietario => "propietario",
            NivelPermiso.Compartir => Compartir,
            NivelPermiso.Editar => Editar,
            NivelPermiso.Leer => Leer,
            NivelPermiso.Ver => Ver,
            _ => "ninguno"
        };
    }

    /// <summary>Resultado de evaluar el acceso de un usuario a un archivo.</summary>
    public sealed class AccesoArchivo
    {
        public required Archivo Archivo { get; init; }
        public required NivelPermiso Nivel { get; init; }

        /// <summary>Cadena de carpetas desde la que contiene al archivo hasta la raíz.</summary>
        public IReadOnlyList<Carpeta> RutaCarpetas { get; init; } = Array.Empty<Carpeta>();

        /// <summary>Permisos efectivos (compartición ∩ nivel ∩ rol) sobre el archivo.</summary>
        public PermisosArchivo Permisos { get; init; } = PermisosArchivo.Ninguno;

        public bool EsPropietario => Nivel == NivelPermiso.Propietario;
        public bool PuedeVer => Permisos.Ver;
        public bool PuedeDescargar => Permisos.Descargar;
        public bool PuedeImprimir => Permisos.Imprimir;
        public bool PuedeEditar => Permisos.Modificar;
        public bool PuedeMover => Permisos.Mover;
        public bool PuedeCopiar => Permisos.Copiar;
        public bool PuedeEliminar => Permisos.Eliminar;
        public bool PuedeCompartir => Permisos.Compartir;
    }

    /// <summary>Resultado de evaluar el acceso de un usuario a una carpeta.</summary>
    public sealed class AccesoCarpeta
    {
        public required Carpeta Carpeta { get; init; }
        public required NivelPermiso Nivel { get; init; }
        public IReadOnlyList<Carpeta> RutaCarpetas { get; init; } = Array.Empty<Carpeta>();

        /// <summary>Permisos efectivos (compartición ∩ nivel ∩ rol) sobre la carpeta.</summary>
        public PermisosArchivo Permisos { get; init; } = PermisosArchivo.Ninguno;

        public bool EsPropietario => Nivel == NivelPermiso.Propietario;
        public bool PuedeVer => Permisos.Ver;
        public bool PuedeDescargar => Permisos.Descargar;
        public bool PuedeImprimir => Permisos.Imprimir;
        public bool PuedeEditar => Permisos.Modificar;
        public bool PuedeMover => Permisos.Mover;
        public bool PuedeCopiar => Permisos.Copiar;
        public bool PuedeEliminar => Permisos.Eliminar;
        public bool PuedeCompartir => Permisos.Compartir;
    }

    /// <summary>
    /// Servicio de control de acceso por recurso (ACL) para archivos y carpetas.
    ///
    /// Reglas (se evalúan en cada petición contra la base, sin caché):
    /// 1. El propietario del recurso ve siempre.
    /// 2. El propietario de cualquier carpeta contenedora también es dueño de lo que hay dentro,
    ///    para que una carpeta compartida conserve la administración de su árbol.
    /// 3. Un tercero solo accede con una fila de <c>comparticiones</c> activa (activo = 1) sobre
    ///    el recurso o sobre una carpeta de la que cuelga: los permisos de carpeta se heredan
    ///    hacia abajo. Como no hay caché, revocar una compartición corta el acceso de inmediato.
    /// 4. Si el recurso está marcado como eliminado (eliminada/activo = 0) se considera inexistente.
    ///
    /// Se instancia manualmente desde los controladores (new AccesoRecurso(context)) porque
    /// registrar el servicio en el contenedor exigiría tocar Program.cs, fuera del alcance
    /// de este módulo. Cada instancia es ligera: solo envuelve el DbContext de la petición.
    /// </summary>
    public sealed class AccesoRecurso
    {
        // Tope de profundidad al subir por la jerarquía: si un registro corrupto tuviera un
        // ciclo de carpetas, la consulta termina en lugar de colgar la petición.
        private const int ProfundidadMaxima = 50;

        private readonly ApplicationDbContext _context;
        private readonly Dictionary<int, PermisosArchivo> _permisosUsuario = new();

        public AccesoRecurso(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Permisos máximos del usuario según su nivel de acceso (Banca Primer Piso, Segundo
        /// Piso, etc.) y su rol. El administrador (rol "Administrador" o nivel 1) siempre
        /// conserva todos los permisos para no quedar bloqueado por una configuración nueva.
        /// El resultado se memoriza por petición: se consulta una sola vez por usuario.
        /// </summary>
        public async Task<PermisosArchivo> PermisosUsuarioAsync(int usuarioId)
        {
            if (_permisosUsuario.TryGetValue(usuarioId, out var memorizado))
                return memorizado;

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.IdUsuario == usuarioId)
                .Select(u => new { u.RolId, u.NivelAccesoId })
                .FirstOrDefaultAsync();

            if (usuario is null) return Guardar(usuarioId, PermisosArchivo.Ninguno);

            var rol = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == usuario.RolId);
            var nivel = await _context.NivelesAcceso.AsNoTracking().FirstOrDefaultAsync(n => n.Id_Nivel == usuario.NivelAccesoId);

            bool esAdministrador =
                (rol is not null && string.Equals(rol.Nombre, "Administrador", StringComparison.OrdinalIgnoreCase)) ||
                (nivel is not null && nivel.NumeroNivel == 1);

            if (esAdministrador) return Guardar(usuarioId, PermisosArchivo.Todos);

            var efectivos = PermisosArchivo.Intersecar(
                PermisosArchivo.DesdeRol(rol),
                PermisosArchivo.DesdeNivel(nivel));

            return Guardar(usuarioId, efectivos);
        }

        private PermisosArchivo Guardar(int usuarioId, PermisosArchivo permisos)
        {
            _permisosUsuario[usuarioId] = permisos;
            return permisos;
        }

        /// <summary>
        /// Devuelve el archivo con el nivel del usuario, o null si no existe o está eliminado.
        /// El nivel puede ser <see cref="NivelPermiso.Ninguno"/> cuando existe pero no hay acceso:
        /// el controlador decide si responde 403 o 404.
        /// </summary>
        public async Task<AccesoArchivo?> ObtenerArchivoAsync(int archivoId, int usuarioId)
        {
            var archivo = await _context.Archivos
                .AsNoTracking()
                .Include(a => a.UsuarioPropietario)
                .Include(a => a.Carpeta)
                .FirstOrDefaultAsync(a => a.Id == archivoId && !a.Eliminada);

            if (archivo is null) return null;

            var ruta = archivo.CarpetaId is int carpetaId
                ? await ObtenerRutaCarpetasAsync(carpetaId)
                : new List<Carpeta>();

            if (archivo.UsuarioPropietarioId == usuarioId || ruta.Any(c => c.UsuarioPropietarioId == usuarioId))
                return new AccesoArchivo
                {
                    Archivo = archivo,
                    Nivel = NivelPermiso.Propietario,
                    Permisos = PermisosArchivo.Todos,
                    RutaCarpetas = ruta
                };

            var idsCarpetas = ruta.Select(c => c.Id).ToList();
            var compartidas = await _context.Comparticiones
                .AsNoTracking()
                .Where(c => c.Activo && c.UsuarioDestinoId == usuarioId &&
                            (c.FechaExpiracion == null || c.FechaExpiracion > DateTime.Now) &&
                            ((c.TipoRecurso == "archivo" && c.RecursoArchivoId == archivoId) ||
                             (c.TipoRecurso == "carpeta" && c.RecursoCarpetaId != null && idsCarpetas.Contains(c.RecursoCarpetaId.Value))))
                .ToListAsync();

            var otorgados = Combinar(compartidas);
            var efectivos = PermisosArchivo.Intersecar(otorgados, await PermisosUsuarioAsync(usuarioId));

            return new AccesoArchivo
            {
                Archivo = archivo,
                Nivel = efectivos.Nivel,
                Permisos = efectivos,
                RutaCarpetas = ruta
            };
        }

        /// <summary>
        /// Devuelve la carpeta con el nivel del usuario, o null si no existe o está eliminada.
        /// </summary>
        public async Task<AccesoCarpeta?> ObtenerCarpetaAsync(int carpetaId, int usuarioId)
        {
            var carpeta = await _context.Carpetas
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == carpetaId && !c.Eliminada && c.Activo);

            if (carpeta is null) return null;

            var ruta = await ObtenerRutaCarpetasAsync(carpetaId);

            if (carpeta.UsuarioPropietarioId == usuarioId || ruta.Any(c => c.UsuarioPropietarioId == usuarioId))
                return new AccesoCarpeta
                {
                    Carpeta = carpeta,
                    Nivel = NivelPermiso.Propietario,
                    Permisos = PermisosArchivo.Todos,
                    RutaCarpetas = ruta
                };

            var ids = ruta.Select(c => c.Id).ToList();
            var compartidas = await _context.Comparticiones
                .AsNoTracking()
                .Where(c => c.Activo && c.UsuarioDestinoId == usuarioId && c.TipoRecurso == "carpeta" &&
                            (c.FechaExpiracion == null || c.FechaExpiracion > DateTime.Now) &&
                            c.RecursoCarpetaId != null && ids.Contains(c.RecursoCarpetaId.Value))
                .ToListAsync();

            var otorgados = Combinar(compartidas);
            var efectivos = PermisosArchivo.Intersecar(otorgados, await PermisosUsuarioAsync(usuarioId));

            return new AccesoCarpeta
            {
                Carpeta = carpeta,
                Nivel = efectivos.Nivel,
                Permisos = efectivos,
                RutaCarpetas = ruta
            };
        }

        /// <summary>
        /// Construye en una sola carga el mapa de acceso del usuario para listados: evita una
        /// consulta por elemento (N+1) al recorrer el árbol de carpetas en memoria.
        /// </summary>
        public async Task<ContextoAcceso> ConstruirContextoAsync(int usuarioId)
        {
            // Se proyecta a un tipo anónimo (traducido por EF) y luego a CarpetaBasica en memoria,
            // para no depender de que EF sepa traducir el constructor del record.
            var filasCarpeta = await _context.Carpetas
                .AsNoTracking()
                .Where(c => !c.Eliminada && c.Activo)
                .Select(c => new { c.Id, c.CarpetaPadreId, c.UsuarioPropietarioId })
                .ToListAsync();

            var carpetas = filasCarpeta
                .Select(c => new CarpetaBasica(c.Id, c.CarpetaPadreId, c.UsuarioPropietarioId))
                .ToList();

            var compartidas = await _context.Comparticiones
                .AsNoTracking()
                .Where(c => c.Activo && c.UsuarioDestinoId == usuarioId &&
                            (c.FechaExpiracion == null || c.FechaExpiracion > DateTime.Now) &&
                            ((c.TipoRecurso == "carpeta" && c.RecursoCarpetaId != null) ||
                             (c.TipoRecurso == "archivo" && c.RecursoArchivoId != null)))
                .ToListAsync();

            var nivelesCarpeta = new Dictionary<int, NivelPermiso>();
            var nivelesArchivo = new Dictionary<int, NivelPermiso>();

            foreach (var comparticion in compartidas)
            {
                var nivel = PermisosRecurso.Nivel(comparticion);

                if (comparticion.TipoRecurso == "carpeta" && comparticion.RecursoCarpetaId is int carpetaId)
                {
                    if (!nivelesCarpeta.TryGetValue(carpetaId, out var actual) || nivel > actual)
                        nivelesCarpeta[carpetaId] = nivel;
                }
                else if (comparticion.TipoRecurso == "archivo" && comparticion.RecursoArchivoId is int archivoId)
                {
                    if (!nivelesArchivo.TryGetValue(archivoId, out var actual) || nivel > actual)
                        nivelesArchivo[archivoId] = nivel;
                }
            }

            // Permisos granulares: se combinan todas las comparticiones del mismo recurso y se
            // limitan después con el rol y el nivel de acceso del usuario.
            var permisosCarpeta = compartidas
                .Where(c => c.TipoRecurso == "carpeta" && c.RecursoCarpetaId != null)
                .GroupBy(c => c.RecursoCarpetaId!.Value)
                .ToDictionary(g => g.Key, g => Combinar(g));

            var permisosArchivo = compartidas
                .Where(c => c.TipoRecurso == "archivo" && c.RecursoArchivoId != null)
                .GroupBy(c => c.RecursoArchivoId!.Value)
                .ToDictionary(g => g.Key, g => Combinar(g));

            var permisosUsuario = await PermisosUsuarioAsync(usuarioId);

            return new ContextoAcceso(usuarioId, carpetas, nivelesCarpeta, nivelesArchivo,
                permisosCarpeta, permisosArchivo, permisosUsuario);
        }

        /// <summary>
        /// Sube por la jerarquía desde la carpeta indicada hasta la raíz (o hasta el tope).
        /// </summary>
        private async Task<List<Carpeta>> ObtenerRutaCarpetasAsync(int carpetaId)
        {
            var ruta = new List<Carpeta>();
            int? actual = carpetaId;
            int guarda = 0;

            while (actual is int id && guarda++ < ProfundidadMaxima)
            {
                var carpeta = await _context.Carpetas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (carpeta is null) break;

                ruta.Add(carpeta);
                actual = carpeta.CarpetaPadreId;
            }

            return ruta;
        }

        /// <summary>
        /// Une los permisos de varias comparticiones sobre el mismo recurso (por ejemplo, una
        /// directa al archivo y otra heredada de la carpeta): gana el permiso más amplio.
        /// </summary>
        private static PermisosArchivo Combinar(IEnumerable<Comparticion> comparticiones)
        {
            bool ver = false, leer = false, descargar = false, imprimir = false;
            bool modificar = false, mover = false, copiar = false, eliminar = false, compartir = false;

            foreach (var comparticion in comparticiones)
            {
                var p = PermisosArchivo.DesdeComparticion(comparticion);
                ver |= p.Ver; leer |= p.Leer; descargar |= p.Descargar; imprimir |= p.Imprimir;
                modificar |= p.Modificar; mover |= p.Mover; copiar |= p.Copiar;
                eliminar |= p.Eliminar; compartir |= p.Compartir;
            }

            return new PermisosArchivo
            {
                Ver = ver, Leer = leer, Descargar = descargar, Imprimir = imprimir,
                Modificar = modificar, Mover = mover, Copiar = copiar,
                Eliminar = eliminar, Compartir = compartir
            };
        }

    }

    /// <summary>
    /// Instantánea del acceso de un usuario a todo el árbol de carpetas. Se calcula una vez por
    /// petición de listado y permite resolver el nivel de cada carpeta y archivo sin más consultas.
    /// </summary>
    public sealed class ContextoAcceso
    {
        private const int ProfundidadMaxima = 50;

        private readonly int _usuarioId;
        private readonly Dictionary<int, CarpetaBasica> _carpetas;
        private readonly Dictionary<int, NivelPermiso> _nivelesCarpeta;
        private readonly Dictionary<int, NivelPermiso> _nivelesArchivo;
        private readonly Dictionary<int, PermisosArchivo> _permisosCarpeta;
        private readonly Dictionary<int, PermisosArchivo> _permisosArchivo;
        private readonly PermisosArchivo _permisosUsuario;

        internal ContextoAcceso(
            int usuarioId,
            IEnumerable<CarpetaBasica> carpetas,
            Dictionary<int, NivelPermiso> nivelesCarpeta,
            Dictionary<int, NivelPermiso> nivelesArchivo,
            Dictionary<int, PermisosArchivo>? permisosCarpeta = null,
            Dictionary<int, PermisosArchivo>? permisosArchivo = null,
            PermisosArchivo? permisosUsuario = null)
        {
            _usuarioId = usuarioId;
            _carpetas = carpetas.ToDictionary(c => c.Id);
            _nivelesCarpeta = nivelesCarpeta;
            _nivelesArchivo = nivelesArchivo;
            _permisosCarpeta = permisosCarpeta ?? new();
            _permisosArchivo = permisosArchivo ?? new();
            _permisosUsuario = permisosUsuario ?? PermisosArchivo.Todos;

            CarpetasVisibles = _carpetas.Keys
                .Where(id => NivelCarpeta(id) >= NivelPermiso.Ver)
                .ToHashSet();
        }

        /// <summary>Carpetas que el usuario puede ver (propias o heredadas por compartición).</summary>
        public HashSet<int> CarpetasVisibles { get; }

        /// <summary>Nivel del usuario sobre una carpeta; null o inexistente = ninguno.</summary>
        public NivelPermiso NivelCarpeta(int? carpetaId)
        {
            if (carpetaId is not int id) return NivelPermiso.Ninguno;

            var nivel = NivelPermiso.Ninguno;
            int? actual = id;
            int guarda = 0;

            while (actual is int actualId && guarda++ < ProfundidadMaxima)
            {
                if (_nivelesCarpeta.TryGetValue(actualId, out var compartido) && compartido > nivel)
                    nivel = compartido;

                if (!_carpetas.TryGetValue(actualId, out var basica)) break;

                // Ser dueño de cualquier carpeta de la cadena convierte al usuario en propietario.
                if (basica.UsuarioPropietarioId == _usuarioId) return NivelPermiso.Propietario;

                actual = basica.CarpetaPadreId;
            }

            return nivel;
        }

        /// <summary>Nivel del usuario sobre un archivo, combinando propiedad, compartición directa y herencia de carpeta.</summary>
        public NivelPermiso NivelArchivo(int archivoId, int? carpetaId, int usuarioPropietarioId)
        {
            if (usuarioPropietarioId == _usuarioId) return NivelPermiso.Propietario;

            var nivel = NivelCarpeta(carpetaId);
            if (_nivelesArchivo.TryGetValue(archivoId, out var directo) && directo > nivel)
                nivel = directo;

            return nivel;
        }

        /// <summary>
        /// Permisos granulares efectivos sobre una carpeta: unión de las comparticiones de la
        /// carpeta y sus ancestros, limitada por el rol y el nivel de acceso del usuario.
        /// </summary>
        public PermisosArchivo PermisosCarpeta(int? carpetaId)
        {
            if (carpetaId is not int id) return PermisosArchivo.Ninguno;
            if (NivelCarpeta(id) == NivelPermiso.Propietario) return PermisosArchivo.Todos;

            var otorgados = PermisosArchivo.Ninguno;
            int? actual = id;
            int guarda = 0;

            while (actual is int actualId && guarda++ < ProfundidadMaxima)
            {
                if (_permisosCarpeta.TryGetValue(actualId, out var deCarpeta))
                    otorgados = PermisosArchivo.Unir(otorgados, deCarpeta);

                if (!_carpetas.TryGetValue(actualId, out var basica)) break;
                actual = basica.CarpetaPadreId;
            }

            return PermisosArchivo.Intersecar(otorgados, _permisosUsuario);
        }

        /// <summary>Permisos granulares efectivos sobre un archivo (compartición directa o de su carpeta).</summary>
        public PermisosArchivo PermisosArchivoEfectivos(int archivoId, int? carpetaId, int usuarioPropietarioId)
        {
            if (usuarioPropietarioId == _usuarioId) return PermisosArchivo.Todos;

            var permisos = PermisosCarpeta(carpetaId);
            if (_permisosArchivo.TryGetValue(archivoId, out var directo))
                permisos = PermisosArchivo.Intersecar(PermisosArchivo.Unir(permisos, directo), _permisosUsuario);

            return permisos;
        }

        /// <summary>Archivos con compartición directa (se usan para el filtro del listado).</summary>
        public IReadOnlyCollection<int> ArchivosConComparticionDirecta =>
            _nivelesArchivo.Where(kv => kv.Value >= NivelPermiso.Ver).Select(kv => kv.Key).ToList();

    }
}
