using BackendSharedfolder.Models;
using BackendSharedfolder.Security;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Data
{
    /// <summary>
    /// Datos mínimos para levantar la API en el proveedor InMemory (desarrollo y pruebas
    /// end-to-end sin SQL Server): niveles, permisos de módulo, roles, usuarios de prueba,
    /// catálogos y estados del sistema.
    ///
    /// Solo se ejecuta cuando Database:Proveedor = "InMemory" y la base está vacía; nunca
    /// toca una base SQL Server real.
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>Contraseña del administrador de pruebas: Admin#2026 (se muestra en el README).</summary>
        public const string CorreoAdmin = "admin@findrive.local";
        public const string ContrasenaAdmin = "Admin#2026";
        public const string CorreoUsuario = "usuario@findrive.local";
        public const string ContrasenaUsuario = "Usuario#2026";

        public static void Sembrar(ApplicationDbContext context, PasswordHasher hasher)
        {
            if (context.Usuarios.Any()) return;

            var nivelAdmin = new NivelAcceso { Nombre = "Administrador", NumeroNivel = 1, Descripcion = "Acceso total", Activo = true };
            var nivelUsuario = new NivelAcceso { Nombre = "Usuario", NumeroNivel = 2, Descripcion = "Acceso operativo", Activo = true };
            context.NivelesAcceso.AddRange(nivelAdmin, nivelUsuario);
            context.SaveChanges();

            var claves = new[]
            {
                ("Inicio", "inicio"),
                ("Trámites notariales", "tramites-notariales"),
                ("Catálogo de bancos", "banco"),
                ("Giros comerciales", "giros-comerciales"),
                ("Banca primer piso", "banca-primer-piso"),
                ("Banca segundo piso", "banca-segundo-piso"),
                ("Dominios", "dominios"),
                ("Panel de control", "panel-control"),
                ("Enviar notificaciones", "enviar-notificaciones"),
                ("Mis archivos", "mis-archivos"),
                ("Compartidos", "compartidos"),
                ("Recientes", "recientes"),
                ("Configuraciones", "configuraciones")
            };

            var permisos = claves.Select((p, i) => new PermisoModulo
            {
                Nombre = p.Item1,
                Clave = p.Item2,
                Orden = i,
                Activo = true
            }).ToList();

            context.PermisosModulos.AddRange(permisos);
            context.SaveChanges();

            var rolAdmin = new Rol { Nombre = "Administrador", NivelAccesoId = nivelAdmin.Id_Nivel, Descripcion = "Acceso total al sistema", Activo = true };
            var rolUsuario = new Rol { Nombre = "Usuario", NivelAccesoId = nivelUsuario.Id_Nivel, Descripcion = "Acceso a documentos y trámites", Activo = true };
            context.Roles.AddRange(rolAdmin, rolUsuario);
            context.SaveChanges();

            context.RolesPermisosModulos.AddRange(permisos.Select(p => new RolPermisoModulo { RolId = rolAdmin.Id, PermisoModuloId = p.Id_PermisoModulo }));
            context.RolesPermisosModulos.AddRange(permisos
                .Where(p => p.Clave is "inicio" or "mis-archivos" or "tramites-notariales")
                .Select(p => new RolPermisoModulo { RolId = rolUsuario.Id, PermisoModuloId = p.Id_PermisoModulo }));
            context.SaveChanges();

            context.Usuarios.AddRange(
                new Usuario
                {
                    NombreCompleto = "Administrador FinDrive",
                    CorreoElectronico = CorreoAdmin,
                    NombreUsuario = "admin",
                    ContrasenaHash = hasher.Hash(ContrasenaAdmin),
                    RolId = rolAdmin.Id,
                    NivelAccesoId = nivelAdmin.Id_Nivel,
                    Activo = true,
                    Bloqueado = false,
                    FechaUltimoCambioPassword = DateTime.Now,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                },
                new Usuario
                {
                    NombreCompleto = "Usuario de Pruebas",
                    CorreoElectronico = CorreoUsuario,
                    NombreUsuario = "usuario",
                    ContrasenaHash = hasher.Hash(ContrasenaUsuario),
                    RolId = rolUsuario.Id,
                    NivelAccesoId = nivelUsuario.Id_Nivel,
                    Activo = true,
                    Bloqueado = false,
                    FechaUltimoCambioPassword = DateTime.Now,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                },
                // Contraseña vencida (> Security:DiasCambioPassword) para probar
                // el flujo obligatorio de /cambiar-password en la vista emulada.
                new Usuario
                {
                    NombreCompleto = "Usuario Contraseña Vencida",
                    CorreoElectronico = "temporal@findrive.local",
                    NombreUsuario = "temporal",
                    ContrasenaHash = hasher.Hash("Temporal#2026"),
                    RolId = rolUsuario.Id,
                    NivelAccesoId = nivelUsuario.Id_Nivel,
                    Activo = true,
                    Bloqueado = false,
                    FechaUltimoCambioPassword = DateTime.Now.AddDays(-120),
                    FechaCreacion = DateTime.Now.AddDays(-200),
                    FechaModificacion = DateTime.Now.AddDays(-120)
                });
            context.SaveChanges();

            // Usuarios con módulos propios: el menú y las llamadas a la API quedan
            // limitados exactamente a estas claves (no heredan los del rol Usuario).
            var usuarioNotario = new Usuario
            {
                NombreCompleto = "Notario Responsable",
                CorreoElectronico = "notario@findrive.local",
                NombreUsuario = "notario",
                Telefono = "+525512340001",
                ContrasenaHash = hasher.Hash("Notario#2026"),
                RolId = rolUsuario.Id,
                NivelAccesoId = nivelUsuario.Id_Nivel,
                Activo = true,
                Bloqueado = false,
                FechaUltimoCambioPassword = DateTime.Now,
                FechaCreacion = DateTime.Now,
                FechaModificacion = DateTime.Now
            };
            var usuarioBancoPP = new Usuario
            {
                NombreCompleto = "Analista Banca Primer Piso",
                CorreoElectronico = "banca.pp@findrive.local",
                NombreUsuario = "bancopp",
                Telefono = "+525512340002",
                ContrasenaHash = hasher.Hash("BancoPP#2026"),
                RolId = rolUsuario.Id,
                NivelAccesoId = nivelUsuario.Id_Nivel,
                Activo = true,
                Bloqueado = false,
                FechaUltimoCambioPassword = DateTime.Now,
                FechaCreacion = DateTime.Now,
                FechaModificacion = DateTime.Now
            };
            var usuarioBancoSP = new Usuario
            {
                NombreCompleto = "Analista Banca Segundo Piso",
                CorreoElectronico = "banca.sp@findrive.local",
                NombreUsuario = "bancosp",
                Telefono = "+525512340003",
                ContrasenaHash = hasher.Hash("BancoSP#2026"),
                RolId = rolUsuario.Id,
                NivelAccesoId = nivelUsuario.Id_Nivel,
                Activo = true,
                Bloqueado = false,
                FechaUltimoCambioPassword = DateTime.Now,
                FechaCreacion = DateTime.Now,
                FechaModificacion = DateTime.Now
            };
            context.Usuarios.AddRange(usuarioNotario, usuarioBancoPP, usuarioBancoSP);
            context.SaveChanges();

            // Las cuentas demo ya están "onboardeadas": se les registra un acceso previo
            // para que no se les exija activar el doble factor en cada arranque. El flujo
            // obligatorio se prueba con usuarios nuevos creados desde el panel.
            foreach (var demo in context.Usuarios)
                demo.UltimoAcceso ??= DateTime.Now;
            context.SaveChanges();

            void AsignarModulos(Usuario usuario, params string[] clavesUsuario)
            {
                foreach (var clave in clavesUsuario)
                {
                    var permiso = permisos.FirstOrDefault(p => p.Clave == clave);
                    if (permiso is not null)
                        context.UsuariosPermisosModulos.Add(new UsuarioPermisoModulo
                        {
                            UsuarioId = usuario.IdUsuario,
                            PermisoModuloId = permiso.Id_PermisoModulo
                        });
                }
            }

            AsignarModulos(usuarioNotario, "inicio", "tramites-notariales", "mis-archivos", "enviar-notificaciones");
            AsignarModulos(usuarioBancoPP, "inicio", "banco", "banca-primer-piso");
            AsignarModulos(usuarioBancoSP, "inicio", "banca-segundo-piso");
            context.SaveChanges();

            context.BancosCatalogo.AddRange(
                new BancoCatalogo { NombreBanco = "BBVA México", CodigoBanco = "012", Descripcion = "Banco comercial", Activo = true },
                new BancoCatalogo { NombreBanco = "Banorte", CodigoBanco = "072", Descripcion = "Banco comercial", Activo = true });

            var bancoPrimerPiso = new BancoPrimerPiso { NombreBanco = "Banco Primer Piso Demo", CodigoBanco = "PP-001", Descripcion = "Institución de banca tradicional", Activo = true };
            context.BancosPrimerPiso.Add(bancoPrimerPiso);
            context.SaveChanges();

            context.CuentasBancarias.Add(new CuentaBancaria
            {
                BancoId = bancoPrimerPiso.IdBancaPrimerPiso,
                NumeroCuenta = "000123456789",
                Clabe = "012180000123456789",
                Cliente = "FinDrive Summa",
                Estado = "activa"
            });

            var plataforma = new PlataformaFintech { NombrePlataforma = "Plataforma Fintech Demo", Codigo = "PF-001", Descripcion = "Banca de inversión", Activo = true };
            context.PlataformasFintech.Add(plataforma);
            context.SaveChanges();

            context.CuentasFintech.Add(new CuentaFintech
            {
                PlataformaId = plataforma.Id_PlataformaFintech,
                NumeroCuenta = "9876543210",
                Clabe = "646180198765432109",
                Cliente = "FinDrive Summa",
                Estado = "activa"
            });

            context.GirosComerciales.Add(new GiroComercial { NombreGiro = "Servicios financieros", Codigo = "SF-001", Descripcion = "Asesoría y gestión financiera" });
            context.SaveChanges();

            context.Dominios.Add(new Dominio
            {
                NombreDominio = "findrive.local",
                Descripcion = "Dominio de demostración",
                Categoria = "corporativo",
                Trafico = "medio",
                SslHabilitado = true,
                Activo = true
            });

            context.EstadosSistema.AddRange(
                new EstadoSistema { NombreServicio = "API FinDrive", Estado = "operativo", Descripcion = "Servicio web principal" },
                new EstadoSistema { NombreServicio = "Base de datos", Estado = "operativo", Descripcion = "Almacenamiento de metadatos" },
                new EstadoSistema { NombreServicio = "Azure Blob Storage", Estado = "operativo", Descripcion = "Almacenamiento de documentos" });

            context.ConfiguracionesSistema.AddRange(
                new ConfiguracionSistema { Clave = "General.Empresa", Valor = "FinDrive Summa", Tipo = "string", Descripcion = "Nombre de la empresa" },
                new ConfiguracionSistema { Clave = "Archivos.TamanoMaximoMB", Valor = "25", Tipo = "number", Descripcion = "Tamaño máximo por archivo" },
                new ConfiguracionSistema { Clave = "Comparticiones.ExpiracionPorDefectoDias", Valor = "30", Tipo = "number", Descripcion = "Días de vigencia sugeridos al compartir" });

            // Checklist de trámites: define qué documentos pide cada tipo de persona.
            context.DocumentosRequeridosCatalogo.AddRange(
                // ── Persona moral ─────────────────────────────────────────────
                new DocumentoRequeridoCatalogo { Nombre = "Acta constitutiva", TipoPersona = "moral", TipoCampo = "archivo", Orden = 1 },
                new DocumentoRequeridoCatalogo { Nombre = "Constancia de situación fiscal de la empresa", TipoPersona = "moral", TipoCampo = "archivo", Orden = 2 },
                new DocumentoRequeridoCatalogo { Nombre = "Poder notarial del representante", TipoPersona = "moral", TipoCampo = "archivo", Orden = 3 },
                new DocumentoRequeridoCatalogo { Nombre = "Comprobante de domicilio fiscal", TipoPersona = "moral", TipoCampo = "archivo", Orden = 4, VigenciaDias = 90 },
                new DocumentoRequeridoCatalogo { Nombre = "INE del representante legal", TipoPersona = "moral", TipoCampo = "archivo", Orden = 5, VigenciaDias = 365 },
                new DocumentoRequeridoCatalogo { Nombre = "INE del socio", TipoPersona = "moral", TipoCampo = "archivo", Orden = 6, VigenciaDias = 365 },
                new DocumentoRequeridoCatalogo { Nombre = "Certificado fiel", TipoPersona = "moral", TipoCampo = "archivo", Orden = 7, VigenciaDias = 1095 },
                new DocumentoRequeridoCatalogo { Nombre = "Constancia de socios", TipoPersona = "moral", TipoCampo = "archivo", Orden = 8, VigenciaDias = 90 },
                new DocumentoRequeridoCatalogo { Nombre = "Teléfono de la empresa", TipoPersona = "moral", TipoCampo = "texto", Placeholder = "10 dígitos", Orden = 9 },
                // ── Persona física ────────────────────────────────────────────
                new DocumentoRequeridoCatalogo { Nombre = "Identificación oficial (INE)", TipoPersona = "fisica", TipoCampo = "archivo", Orden = 1, VigenciaDias = 365 },
                new DocumentoRequeridoCatalogo { Nombre = "Comprobante de domicilio", TipoPersona = "fisica", TipoCampo = "archivo", Orden = 2, VigenciaDias = 90 },
                new DocumentoRequeridoCatalogo { Nombre = "Certificado fiel", TipoPersona = "fisica", TipoCampo = "archivo", Orden = 3, VigenciaDias = 1095 },
                new DocumentoRequeridoCatalogo { Nombre = "Teléfono de contacto", TipoPersona = "fisica", TipoCampo = "texto", Placeholder = "10 dígitos", Orden = 4 },
                new DocumentoRequeridoCatalogo { Nombre = "Correo electrónico de contacto", TipoPersona = "fisica", TipoCampo = "texto", Placeholder = "nombre@correo.com", Orden = 5 });

            context.SaveChanges();

            // ── Expedientes demo con faltantes y un documento por vencer ──────────
            // Se generan PDFs mínimos en wwwroot/uploads para que el análisis tenga
            // un binario real que leer (firma %PDF, una página).
            var carpetaMoral = new Carpeta
            {
                Nombre = "Expediente Persona Moral — FinDrive Summa",
                UsuarioPropietarioId = 1,
                ModuloOrigen = "tramites_notariales",
                TipoPersona = "moral",
                FechaCreacion = DateTime.Now.AddDays(-40),
                FechaModificacion = DateTime.Now.AddDays(-2)
            };
            var carpetaFisica = new Carpeta
            {
                Nombre = "Expediente Persona Física — Jovani Castro",
                UsuarioPropietarioId = 1,
                ModuloOrigen = "tramites_notariales",
                TipoPersona = "fisica",
                FechaCreacion = DateTime.Now.AddDays(-15),
                FechaModificacion = DateTime.Now.AddDays(-1)
            };
            context.Carpetas.AddRange(carpetaMoral, carpetaFisica);
            context.SaveChanges();

            string carpetaSubidas = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(carpetaSubidas);

            (Archivo archivo, string hash) CrearPdf(string nombre, string contenido, int propietario)
            {
                string nombreDisco = Guid.NewGuid().ToString("N") + ".pdf";
                string ruta = Path.Combine(carpetaSubidas, nombreDisco);
                File.WriteAllText(ruta, contenido);
                var bytes = System.Text.Encoding.ASCII.GetBytes(contenido);
                var archivo = new Archivo
                {
                    Nombre = nombre,
                    CarpetaId = null,
                    UsuarioPropietarioId = propietario,
                    CreadoPorUsuarioId = propietario,
                    TipoArchivo = "document",
                    Extension = ".pdf",
                    Tamano = bytes.Length,
                    TamanoLegible = $"{bytes.Length} B",
                    RutaArchivo = nombreDisco,
                    ContenedorAzure = null,
                    Status = "disponible",
                    ModuloOrigen = "tramites_notariales",
                    FechaCreacion = DateTime.Now.AddDays(-2),
                    FechaModificacion = DateTime.Now.AddDays(-2)
                };
                context.Archivos.Add(archivo);
                context.SaveChanges();
                return (archivo, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant());
            }

            string pdf(string titulo) =>
                "%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n" +
                "2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n" +
                "3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 612 792]>>endobj\n" +
                "trailer<</Root 1 0 R/Size 4>>\n%%EOF\n";

            var requeridosMoral = context.DocumentosRequeridosCatalogo.Where(d => d.TipoPersona == "moral").OrderBy(d => d.Orden).ToList();
            var requeridosFisica = context.DocumentosRequeridosCatalogo.Where(d => d.TipoPersona == "fisica").OrderBy(d => d.Orden).ToList();

            // 1) Acta constitutiva: entregada y vigente.
            var (pdfActa, hashActa) = CrearPdf("Acta constitutiva.pdf", pdf("Acta"), 1);
            context.DocumentosTramites.Add(new DocumentoTramite
            {
                CarpetaId = carpetaMoral.Id,
                DocumentoRequeridoId = requeridosMoral[0].IdDocumentosRequeridos,
                ArchivoId = pdfActa.Id,
                Status = "present",
                NombreArchivoOriginal = pdfActa.Nombre,
                TamanoArchivo = pdfActa.Tamano,
                TipoMime = "application/pdf",
                ContenedorAzure = "findrive-documentos",
                RutaBlobAzure = pdfActa.RutaArchivo,
                EstadoValidacion = "valido",
                ResultadoAnalisis = "Documento válido: el archivo se pudo leer y corresponde al requisito.",
                HashArchivo = hashActa,
                FechaSubida = DateTime.Now.AddDays(-2),
                SubidoPorUsuarioId = 1,
                AnalizadoEn = DateTime.Now.AddDays(-2),
                AnalizadoPorUsuarioId = 1,
                FechaCreacion = DateTime.Now.AddDays(-2),
                FechaModificacion = DateTime.Now.AddDays(-2)
            });

            // 2) INE del representante legal: entregada y vence en 12 días.
            var (pdfIne, hashIne) = CrearPdf("INE del representante legal.pdf", pdf("INE"), 1);
            context.DocumentosTramites.Add(new DocumentoTramite
            {
                CarpetaId = carpetaMoral.Id,
                DocumentoRequeridoId = requeridosMoral.First(d => d.Nombre.Contains("INE del representante")).IdDocumentosRequeridos,
                ArchivoId = pdfIne.Id,
                Status = "present",
                NombreArchivoOriginal = pdfIne.Nombre,
                TamanoArchivo = pdfIne.Tamano,
                TipoMime = "application/pdf",
                ContenedorAzure = "findrive-documentos",
                RutaBlobAzure = pdfIne.RutaArchivo,
                EstadoValidacion = "valido",
                ResultadoAnalisis = "Documento válido: el archivo se pudo leer y corresponde al requisito.",
                HashArchivo = hashIne,
                FechaVencimiento = DateTime.Today.AddDays(12),
                FechaSubida = DateTime.Now.AddDays(-1),
                SubidoPorUsuarioId = 1,
                AnalizadoEn = DateTime.Now.AddDays(-1),
                AnalizadoPorUsuarioId = 1,
                FechaCreacion = DateTime.Now.AddDays(-1),
                FechaModificacion = DateTime.Now.AddDays(-1)
            });

            // 3) Constancia de situación fiscal: vencida hace 5 días y observada (nombre no coincide).
            var (pdfConstancia, hashConstancia) = CrearPdf("Escritura 2024.pdf", pdf("Constancia"), 1);
            context.DocumentosTramites.Add(new DocumentoTramite
            {
                CarpetaId = carpetaMoral.Id,
                DocumentoRequeridoId = requeridosMoral.First(d => d.Nombre.Contains("Constancia de situación fiscal")).IdDocumentosRequeridos,
                ArchivoId = pdfConstancia.Id,
                Status = "present",
                NombreArchivoOriginal = pdfConstancia.Nombre,
                TamanoArchivo = pdfConstancia.Tamano,
                TipoMime = "application/pdf",
                ContenedorAzure = "findrive-documentos",
                RutaBlobAzure = pdfConstancia.RutaArchivo,
                EstadoValidacion = "observado",
                ResultadoAnalisis = "Documento observado: el nombre del archivo no menciona la constancia de situación fiscal.",
                HashArchivo = hashConstancia,
                FechaVencimiento = DateTime.Today.AddDays(-5),
                FechaSubida = DateTime.Now.AddDays(-10),
                SubidoPorUsuarioId = 1,
                AnalizadoEn = DateTime.Now.AddDays(-10),
                AnalizadoPorUsuarioId = 1,
                FechaCreacion = DateTime.Now.AddDays(-10),
                FechaModificacion = DateTime.Now.AddDays(-10)
            });

            // Persona física: correo y teléfono capturados; el resto falta.
            context.DocumentosTramites.Add(new DocumentoTramite
            {
                CarpetaId = carpetaFisica.Id,
                DocumentoRequeridoId = requeridosFisica.First(d => d.Nombre.Contains("Correo")).IdDocumentosRequeridos,
                Status = "present",
                ValorTexto = "jovani@findrive.mx",
                EstadoValidacion = "valido",
                ResultadoAnalisis = "Texto válido.",
                FechaSubida = DateTime.Now.AddDays(-1),
                SubidoPorUsuarioId = 1,
                FechaCreacion = DateTime.Now.AddDays(-1),
                FechaModificacion = DateTime.Now.AddDays(-1)
            });

            context.DocumentosTramites.Add(new DocumentoTramite
            {
                CarpetaId = carpetaFisica.Id,
                DocumentoRequeridoId = requeridosFisica.First(d => d.Nombre.Contains("Teléfono")).IdDocumentosRequeridos,
                Status = "present",
                ValorTexto = "5512345678",
                EstadoValidacion = "valido",
                ResultadoAnalisis = "Texto válido: teléfono de 10 dígitos.",
                FechaSubida = DateTime.Now.AddDays(-1),
                SubidoPorUsuarioId = 1,
                FechaCreacion = DateTime.Now.AddDays(-1),
                FechaModificacion = DateTime.Now.AddDays(-1)
            });

            context.SaveChanges();
        }
    }
}
