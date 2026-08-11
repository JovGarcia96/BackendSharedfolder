using BackendSharedfolder.Models;
using Microsoft.EntityFrameworkCore;


namespace BackendSharedfolder.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        { }
        // ============================================================
        // 1. SEGURIDAD Y ACCESO
        // ============================================================
        public DbSet<NivelAcceso> NivelesAcceso { get; set; }
        public DbSet<PermisoModulo> PermisosModulos { get; set; }
        public DbSet<PermisoUsuarioCatalogo> PermisosUsuarioCatalogo { get; set; }
        public DbSet<Rol> Roles { get; set; }
        public DbSet<RolPermisoModulo> RolesPermisosModulos { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<UsuarioPermiso> UsuariosPermisos { get; set; }
        public DbSet<Token> Tokens { get; set; }
        public DbSet<SesionActiva> SesionesActivas { get; set; }
        public DbSet<IntentoLogin> IntentosLogin { get; set; }
        public DbSet<HistorialCambioPassword> HistorialCambiosPassword { get; set; }
        public DbSet<PreferenciaUsuario> PreferenciasUsuario { get; set; }

        // ============================================================
        // 2. ARCHIVOS Y CARPETAS
        // ============================================================
        public DbSet<Carpeta> Carpetas { get; set; }
        public DbSet<Archivo> Archivos { get; set; }
        public DbSet<HistorialArchivo> HistorialArchivos { get; set; }
        public DbSet<ArchivoDescarga> ArchivosDescargas { get; set; }

        // ============================================================
        // 3. COMPARTIR (GLOBAL)
        // ============================================================
        public DbSet<Comparticion> Comparticiones { get; set; }
        // ============================================================
        // 4. ACTIVIDAD RECIENTE (LOG GLOBAL)
        // ============================================================
        public DbSet<ActividadLog> ActividadLog { get; set; }

        // ============================================================
        // 5. BANCA PRIMER PISO
        // ============================================================
        public DbSet<BancoPrimerPiso> BancosPrimerPiso { get; set; }
        public DbSet<CuentaBancaria> CuentasBancarias { get; set; }

        // ============================================================
        // 6. BANCA SEGUNDO PISO
        // ============================================================
        public DbSet<PlataformaFintech> PlataformasFintech { get; set; }
        public DbSet<CuentaFintech> CuentasFintech { get; set; }

        // ============================================================
        // 7. TRÁMITES NOTARIALES
        // ============================================================
        public DbSet<DocumentoRequeridoCatalogo> DocumentosRequeridosCatalogo { get; set; }
        public DbSet<DocumentoTramite> DocumentosTramites { get; set; }

        // ============================================================
        // 8. BANCO (CATÁLOGO GENERAL)
        // ============================================================
        public DbSet<BancoCatalogo> BancosCatalogo { get; set; }

        // ============================================================
        // 9. GIROS COMERCIALES
        // ============================================================
        public DbSet<GiroComercial> GirosComerciales { get; set; }

        // ============================================================
        // 10. DOMINIOS
        // ============================================================
        public DbSet<Dominio> Dominios { get; set; }
        public DbSet<GiroDominio> GirosDominios { get; set; }

        // ============================================================
        // 11. NOTIFICACIONES
        // ============================================================
        public DbSet<Notificacion> Notificaciones { get; set; }
        public DbSet<NotificacionUsuario> NotificacionesUsuario { get; set; }
        public DbSet<SuscripcionPush> SuscripcionesPush { get; set; }

        // ============================================================
        // 12. PANEL DE CONTROL
        // ============================================================
        public DbSet<ConfiguracionSistema> ConfiguracionesSistema { get; set; }
        public DbSet<EstadoSistema> EstadosSistema { get; set; }
        public DbSet<RecursoSistema> RecursosSistema { get; set; }
        public DbSet<Respaldo> Respaldos { get; set; }
        public DbSet<AuditoriaConfiguracion> AuditoriaConfiguraciones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Configuración de relaciones y restricciones adicionales si es necesario
            //

            // ============================================================
            // 1. SEGURIDAD Y ACCESO
            // ============================================================
            modelBuilder.Entity<NivelAcceso>(entity =>
            {
                entity.ToTable("niveles_acceso");
                entity.HasKey(e => e.Id_Nivel);
                entity.Property(e => e.Id_Nivel)
                      .HasColumnName("id_nivel")
                      .ValueGeneratedOnAdd();
                entity.Property(e => e.Nombre)
                      .HasColumnName("nombre")
                      .IsRequired()
                      .HasMaxLength(50);
                entity.Property(e => e.NumeroNivel)
                      .HasColumnName("numero_nivel")
                      .IsRequired();
                entity.HasIndex(e => e.NumeroNivel).IsUnique();
                entity.Property(e => e.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
                entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);
                entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion").HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.FechaModificacion).HasColumnName("fecha_modificacion").HasDefaultValueSql("GETDATE()");
            });

            // Configuración Rol
            modelBuilder.Entity<Rol>(entity =>
            {
                entity.ToTable("roles");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
                entity.Property(e => e.Nombre).HasColumnName("nombre").IsRequired().HasMaxLength(100);
                entity.Property(e => e.NivelAccesoId).HasColumnName("nivel_acceso_id").IsRequired();
                entity.Property(e => e.Descripcion).HasColumnName("descripcion");
                entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);
                entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion").HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.FechaModificacion).HasColumnName("fecha_modificacion").HasDefaultValueSql("GETDATE()");

                entity.HasOne(e => e.NivelAcceso)
                      .WithMany(n => n.Roles)
                      .HasForeignKey(e => e.NivelAccesoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

