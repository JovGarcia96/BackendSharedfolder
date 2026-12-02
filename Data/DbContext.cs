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
        public DbSet<UsuarioPermisoModulo> UsuariosPermisosModulos { get; set; }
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
        public DbSet<NotificacionCanal> NotificacionesCanales { get; set; }
        public DbSet<SuscripcionPush> SuscripcionesPush { get; set; }

        // ============================================================
        // 12. PANEL DE CONTROL
        // ============================================================
        public DbSet<ConfiguracionSistema> ConfiguracionesSistema { get; set; }
        public DbSet<EstadoSistema> EstadosSistema { get; set; }
        public DbSet<RecursoSistema> RecursosSistema { get; set; }
        public DbSet<Respaldo> Respaldos { get; set; }
        public DbSet<AuditoriaConfiguracion> AuditoriaConfiguraciones { get; set; }
        public IEnumerable<object> Dominio { get; internal set; }
        public IEnumerable<object> BancoCatalogo { get; internal set; }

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

            // ============================================================
            // 10. DOMINIOS
            // ============================================================
            modelBuilder.Entity<Dominio>(entity =>
            {
                entity.ToTable("dominios");
                entity.HasKey(e => e.IdDominios);
                entity.Property(e => e.IdDominios).HasColumnName("id_dominios").ValueGeneratedOnAdd();
                entity.Property(e => e.NombreDominio).HasColumnName("nombre_dominio").IsRequired().HasMaxLength(200);
                entity.HasIndex(e => e.NombreDominio).IsUnique();
                entity.Property(e => e.Descripcion).HasColumnName("descripcion");
                entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);
                entity.Property(e => e.Categoria).HasColumnName("categoria").HasMaxLength(100);
                entity.Property(e => e.GiroComercialId).HasColumnName("giro_comercial_id");
                entity.Property(e => e.Trafico).HasColumnName("trafico").IsRequired().HasMaxLength(10).HasDefaultValue("medio");
                entity.Property(e => e.Registrador).HasColumnName("registrador").HasMaxLength(200);
                entity.Property(e => e.Hosting).HasColumnName("hosting").HasMaxLength(200);
                entity.Property(e => e.ServidorDns).HasColumnName("servidor_dns").HasMaxLength(500);
                entity.Property(e => e.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
                entity.Property(e => e.SslHabilitado).HasColumnName("ssl_habilitado").HasDefaultValue(false);
                entity.Property(e => e.CertificadoSsl).HasColumnName("certificado_ssl").HasMaxLength(200);
                entity.Property(e => e.Administrador).HasColumnName("administrador").HasMaxLength(200);
                entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(200);
                entity.Property(e => e.Telefono).HasColumnName("telefono").HasMaxLength(20);
                entity.Property(e => e.FechaVencimiento).HasColumnName("fecha_vencimiento");
                entity.Property(e => e.FechaRenovacion).HasColumnName("fecha_renovacion");
                entity.Property(e => e.RequiereRenovacion).HasColumnName("requiere_renovacion").HasDefaultValue(false);
                entity.Property(e => e.ProximaRenovacion).HasColumnName("proxima_renovacion");
                entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion").HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.FechaModificacion).HasColumnName("fecha_modificacion").HasDefaultValueSql("GETDATE()");

                entity.HasOne(e => e.GiroComercial)
                      .WithMany(g => g.Dominios)
                      .HasForeignKey(e => e.GiroComercialId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // Configuración GiroDominio (tabla intermedia N:M)
            modelBuilder.Entity<GiroDominio>(entity =>
            {
                entity.ToTable("giros_dominios");
                entity.HasKey(e => e.IdGirosDominios);
                entity.Property(e => e.IdGirosDominios).HasColumnName("id_giros_dominios").ValueGeneratedOnAdd();
                entity.Property(e => e.GiroComercialId).HasColumnName("giro_comercial_id").IsRequired();
                entity.Property(e => e.DominioId).HasColumnName("dominio_id").IsRequired();
                entity.Property(e => e.FechaAsignacion).HasColumnName("fecha_asignacion").HasDefaultValueSql("GETDATE()");

                entity.HasIndex(e => new { e.GiroComercialId, e.DominioId }).IsUnique();

                entity.HasOne(e => e.GiroComercial)
                      .WithMany(g => g.GirosDominios)
                      .HasForeignKey(e => e.GiroComercialId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Dominio)
                      .WithMany(d => d.GirosDominios)
                      .HasForeignKey(e => e.DominioId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

        }
    }
}
