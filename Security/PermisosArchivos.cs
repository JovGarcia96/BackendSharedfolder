using BackendSharedfolder.Models;

namespace BackendSharedfolder.Security
{
    /// <summary>Acciones que un usuario puede realizar sobre un archivo o carpeta.</summary>
    public enum AccionArchivo
    {
        Ver = 0,
        Leer = 1,
        Descargar = 2,
        Imprimir = 3,
        Modificar = 4,
        Mover = 5,
        Copiar = 6,
        Eliminar = 7,
        Compartir = 8
    }

    /// <summary>
    /// Permisos granulares sobre un recurso. Se combinan tres fuentes y gana la más restrictiva:
    /// 1. la compartición concreta (tabla comparticiones);
    /// 2. el nivel de acceso del usuario (tabla niveles_acceso: Banca Primer Piso / Segundo Piso...);
    /// 3. el rol del usuario (tabla roles).
    /// El propietario del recurso y los administradores tienen todos los permisos.
    /// </summary>
    public sealed class PermisosArchivo
    {
        public bool Ver { get; init; }
        public bool Leer { get; init; }
        public bool Descargar { get; init; }
        public bool Imprimir { get; init; }
        public bool Modificar { get; init; }
        public bool Mover { get; init; }
        public bool Copiar { get; init; }
        public bool Eliminar { get; init; }
        public bool Compartir { get; init; }

        public static readonly PermisosArchivo Ninguno = new();

        public static readonly PermisosArchivo Todos = new()
        {
            Ver = true, Leer = true, Descargar = true, Imprimir = true,
            Modificar = true, Mover = true, Copiar = true, Eliminar = true, Compartir = true
        };

        /// <summary>Solo lectura: ver, abrir, imprimir y descargar.</summary>
        public static PermisosArchivo SoloLectura => new()
        {
            Ver = true, Leer = true, Descargar = true, Imprimir = true
        };

        public bool Puede(AccionArchivo accion) => accion switch
        {
            AccionArchivo.Ver => Ver,
            AccionArchivo.Leer => Leer,
            AccionArchivo.Descargar => Descargar,
            AccionArchivo.Imprimir => Imprimir,
            AccionArchivo.Modificar => Modificar,
            AccionArchivo.Mover => Mover,
            AccionArchivo.Copiar => Copiar,
            AccionArchivo.Eliminar => Eliminar,
            AccionArchivo.Compartir => Compartir,
            _ => false
        };

        /// <summary>Permisos que otorga una compartición concreta.</summary>
        public static PermisosArchivo DesdeComparticion(Comparticion c) => new()
        {
            Ver = c.CanVer,
            Leer = c.CanLeer,
            Descargar = c.CanDescargar || c.CanLeer,
            Imprimir = c.CanImprimir || c.CanLeer,
            Modificar = c.CanModificar || c.CanEscribir,
            Mover = c.CanMover || c.CanEscribir,
            Copiar = c.CanCopiar || c.CanLeer,
            Eliminar = c.CanEliminar,
            Compartir = c.CanCompartir
        };

        /// <summary>Permisos máximos que concede el nivel de acceso del usuario.</summary>
        public static PermisosArchivo DesdeNivel(NivelAcceso? nivel) => nivel is null
            ? Todos
            : new PermisosArchivo
            {
                Ver = nivel.CanVer,
                Leer = nivel.CanLeer,
                Descargar = nivel.CanDescargar,
                Imprimir = nivel.CanImprimir,
                Modificar = nivel.CanModificar,
                Mover = nivel.CanMover,
                Copiar = nivel.CanCopiar,
                Eliminar = nivel.CanEliminar,
                Compartir = nivel.CanCompartir
            };

        /// <summary>Permisos máximos que concede el rol del usuario.</summary>
        public static PermisosArchivo DesdeRol(Rol? rol) => rol is null
            ? Todos
            : new PermisosArchivo
            {
                Ver = rol.CanVer,
                Leer = rol.CanLeer,
                Descargar = rol.CanDescargar,
                Imprimir = rol.CanImprimir,
                Modificar = rol.CanModificar,
                Mover = rol.CanMover,
                Copiar = rol.CanCopiar,
                Eliminar = rol.CanEliminar,
                Compartir = rol.CanCompartir
            };

        /// <summary>Intersección: el usuario solo puede lo que ambas fuentes permiten.</summary>
        public static PermisosArchivo Intersecar(PermisosArchivo a, PermisosArchivo b) => new()
        {
            Ver = a.Ver && b.Ver,
            Leer = a.Leer && b.Leer,
            Descargar = a.Descargar && b.Descargar,
            Imprimir = a.Imprimir && b.Imprimir,
            Modificar = a.Modificar && b.Modificar,
            Mover = a.Mover && b.Mover,
            Copiar = a.Copiar && b.Copiar,
            Eliminar = a.Eliminar && b.Eliminar,
            Compartir = a.Compartir && b.Compartir
        };

        /// <summary>Unión: gana el permiso más amplio de ambas fuentes (varias comparticiones al mismo recurso).</summary>
        public static PermisosArchivo Unir(PermisosArchivo a, PermisosArchivo b) => new()
        {
            Ver = a.Ver || b.Ver,
            Leer = a.Leer || b.Leer,
            Descargar = a.Descargar || b.Descargar,
            Imprimir = a.Imprimir || b.Imprimir,
            Modificar = a.Modificar || b.Modificar,
            Mover = a.Mover || b.Mover,
            Copiar = a.Copiar || b.Copiar,
            Eliminar = a.Eliminar || b.Eliminar,
            Compartir = a.Compartir || b.Compartir
        };

        /// <summary>True cuando todos los permisos concedidos en <paramref name="solicitados"/> están permitidos aquí.</summary>
        public bool Contiene(PermisosArchivo solicitados) =>
            (!solicitados.Ver || Ver) &&
            (!solicitados.Leer || Leer) &&
            (!solicitados.Descargar || Descargar) &&
            (!solicitados.Imprimir || Imprimir) &&
            (!solicitados.Modificar || Modificar) &&
            (!solicitados.Mover || Mover) &&
            (!solicitados.Copiar || Copiar) &&
            (!solicitados.Eliminar || Eliminar) &&
            (!solicitados.Compartir || Compartir);

        /// <summary>Resumen ordenable equivalente al enum histórico <see cref="NivelPermiso"/>.</summary>
        public NivelPermiso Nivel
        {
            get
            {
                if (!Ver) return NivelPermiso.Ninguno;
                if (Modificar && Eliminar && Compartir) return NivelPermiso.Compartir;
                if (Modificar) return NivelPermiso.Editar;
                if (Leer) return NivelPermiso.Leer;
                return NivelPermiso.Ver;
            }
        }

        public List<string> Claves()
        {
            var claves = new List<string>();
            if (Ver) claves.Add("ver");
            if (Leer) claves.Add("leer");
            if (Descargar) claves.Add("descargar");
            if (Imprimir) claves.Add("imprimir");
            if (Modificar) claves.Add("modificar");
            if (Mover) claves.Add("mover");
            if (Copiar) claves.Add("copiar");
            if (Eliminar) claves.Add("eliminar");
            if (Compartir) claves.Add("compartir");
            return claves;
        }
    }
}
