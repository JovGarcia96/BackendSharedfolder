using BackendSharedfolder.Data;
using BackendSharedfolder.Security;
using BackendSharedfolder.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace BackendSharedfolder
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ═══════════════════════════════════════════════════════════════════════════════
            // 1. DESENCRIPTACIÓN Y CONFIGURACIÓN DE BASE DE DATOS
            // ═══════════════════════════════════════════════════════════════════════════════
            // Proveedor de base de datos:
            // - "SqlServer" (por defecto): cadena cifrada de appsettings.json.
            // - "InMemory": solo para desarrollo/pruebas sin SQL Server; siembra datos mínimos.
            //   OJO: pierde usuarios y 2FA en cada reinicio.
            // - "Sqlite": desarrollo/pruebas con archivo local (Database:RutaSqlite). Conserva
            //   usuarios, contraseñas, doble factor y sesiones entre reinicios. NO usar en producción.
            string proveedor = builder.Configuration["Database:Proveedor"] ?? "SqlServer";
            bool usarInMemory = proveedor.Equals("InMemory", StringComparison.OrdinalIgnoreCase);
            bool usarSqlite = proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase);

            if (usarSqlite)
            {
                string rutaSqlite = builder.Configuration["Database:RutaSqlite"];
                if (string.IsNullOrWhiteSpace(rutaSqlite))
                    rutaSqlite = Path.Combine(AppContext.BaseDirectory, "findrive.db");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(rutaSqlite))!);
                builder.Services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlite($"Data Source={rutaSqlite}"));
            }
            else if (usarInMemory)
            {
                builder.Services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase("findrive-dev"));
            }
            else
            {
                string cypherKey = builder.Configuration["CypherKey"];
                string encryptedConnectionString = builder.Configuration.GetSection("ConnectionStrings:CadenaSQL").Value;

                // La cadena puede venir cifrada (producción) o en texto plano (desarrollo local).
                // Si no se puede descifrar, se usa tal cual para no obligar a cifrar en cada equipo.
                string decryptedConnectionString;
                try
                {
                    decryptedConnectionString = EncryptionService.Decrypt(encryptedConnectionString, cypherKey);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FinDrive] No se pudo descifrar ConnectionStrings:CadenaSQL ({ex.Message}). Se usará el valor tal cual.");
                    decryptedConnectionString = encryptedConnectionString;
                }

                decryptedConnectionString = decryptedConnectionString.Replace(@"\\", @"\");

                builder.Services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlServer(decryptedConnectionString));
            }

            // ═══════════════════════════════════════════════════════════════════════════════
            // 2. SERVICIOS, JWT Y CORS
            // ═══════════════════════════════════════════════════════════════════════════════
            builder.Services.AddScoped<JwtServices>();
            builder.Services.AddScoped<PasswordHasher>();
            builder.Services.AddSingleton<BackendSharedfolder.Services.FileStorageService>();
            builder.Services.AddScoped<BackendSharedfolder.Services.AnalisisDocumentoService>();
            builder.Services.AddScoped<BackendSharedfolder.Services.TramiteAnalisisService>();
            builder.Services.AddScoped<BackendSharedfolder.Services.NotificacionEventoService>();
            builder.Services.AddScoped<BackendSharedfolder.Services.EmailSmtpService>();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
                    };

                    // El token temporal del segundo paso del login (proposito = "2fa")
                    // solo sirve para enviar el código de Google Authenticator; no debe
                    // abrir ningún endpoint protegido aunque esté firmado y vigente.
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            var proposito = context.Principal?.FindFirst("proposito")?.Value;
                            if (string.Equals(proposito, "2fa", StringComparison.OrdinalIgnoreCase))
                                context.Fail("El token de doble factor solo sirve para completar el login.");

                            return Task.CompletedTask;
                        }
                    };
                });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowOrigin", policy =>
                {
                    // Orígenes explícitos desde configuración (por defecto el frontend local).
                    // No se usa SetIsOriginAllowed(_ => true): anula la lista y deja pasar
                    // cualquier sitio, lo que combinado con credenciales abre la API a CSRF.
                    var origenes = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>()
                                   ?? new[] { "http://localhost:3000", "http://localhost:5082" };

                    policy.WithOrigins(origenes)
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials();
                });
            });

            builder.Services.AddAuthorization();
            builder.Services.AddControllers();

            // ═══════════════════════════════════════════════════════════════════════════════
            // 3. CONFIGURACIÓN DE OPENAPI CON TRANSFORMADOR (Para Agrupación en ReDoc)
            // ═══════════════════════════════════════════════════════════════════════════════
            builder.Services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Info.Title = "Findrive Summa API";
                    document.Info.Version = "v1";
                    document.Info.Description = "Portal de servicios financieros y gestión de activos.";

                    // Logo de la barra lateral de ReDoc (estilo Aurum: solo las letras, sin
                    // recuadro de color). El PNG vive en wwwroot/img y se sirve como archivo
                    // estático; backgroundColor "transparent" evita que ReDoc pinte una caja.
                    document.Info.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                    document.Info.Extensions["x-logo"] = new JsonNodeExtension(JsonNode.Parse("""
                        {
                          "url": "/img/summa-logo-blanco.png",
                          "altText": "Summa Business Solutions",
                          "href": "/docs",
                          "backgroundColor": "transparent"
                        }
                        """));

                    // Agrupación en la barra lateral de ReDoc (x-tagGroups)
                    // Asegúrate de que los nombres en 'tags' coincidan con los [Tags("...")] de tus controladores


                    return Task.CompletedTask;
                });
            });

            var app = builder.Build();

            if (usarInMemory || usarSqlite)
            {
                using var scope = app.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();
                context.Database.EnsureCreated();
                DbSeeder.Sembrar(context, hasher);
            }

            // ═══════════════════════════════════════════════════════════════════════════════
            // 4. PIPELINE DE HTTP Y DOCUMENTACIÓN
            // ═══════════════════════════════════════════════════════════════════════════════
            // Necesario para servir el logo de la documentación desde wwwroot/img.
            app.UseStaticFiles();

            app.MapOpenApi(); // Genera /openapi/v1.json
            app.MapScalarApiReference(); // Disponible en /scalar/v1

            // VISTA PROFESIONAL (Estilo Aurum Core)
            app.UseReDoc(options =>
  {
      options.SpecUrl = "/openapi/v1.json";
      options.RoutePrefix = "docs";
      options.DocumentTitle = "Findrive Summa API";
   options.HeadContent = "Portal de servicios financieros y gestión de activos.";

      // ═══════════════════════════════════════════════════════════════════════════════
      // CSS DEFINITIVO: TODO AZUL AURUM CON HOVER CLARO
      // ═══════════════════════════════════════════════════════════════════════════════
      options.HeadContent = @"
    <style>
        /* 1. Fondo base de toda la barra lateral (Elimina el gris y blanco) */
        .menu-content, 
        [role='navigation'], 
        aside, 
        .sc-hMqMXs, 
        .sc-kgoBCf,
        .sc-EHOje { 
            background-color: #001529 !important; 
        }

        /* 2. Estilo para los Títulos de Grupos (BancoCatalogo, Dominio, etc.) */
        .menu-content label, 
        .menu-content div[role='button'],
        .sc-gzVnrw { 
            background-color: #001529 !important; 
            color: #ffffff !important;
            border-bottom: 1px solid #002140 !important;
        }

        /* 3. Texto de los Endpoints (GET, POST, etc.) */
        .menu-content a, 
        .menu-content span { 
            color: #ffffff !important; 
            opacity: 1 !important;
        }

        /* 4. EFECTO HOVER (Azul más claro al pasar el mouse) */
        .menu-item:hover, 
        .menu-content a:hover, 
        .menu-content div[role='button']:hover {
            background-color: #ffffff !important; /* Un azul un poco más claro que el fondo */
            cursor: pointer;
        }

        /* 5. ITEM ACTIVO (Azul brillante de Aurum) */
        .menu-item.active, 
        .menu-item.active a {
            background-color: #ffffff !important;
            color: white !important;
            font-weight: bold !important;
        }

        /* 6. Buscador estilo Aurum */
        .search-container { 
            background-color: #001529 !important; 
            margin: 5px 17px;
        }
        .search-input {
            background-color: #002140 !important;
            color: white !important;
            border: 1px solid #1890ff !important;
            margin: 3px 17px;
        }

        /* 7. Iconos de flecha en blanco */
        .menu-content svg {
            fill: #ffffff !important;
        }

        /* 8. Logo sin fondo azul: solo las letras blancas sobre la barra oscura */
        .menu-content img,
        .menu-content [class*='logo'] img,
        a[href='/docs'] img {
            background: transparent !important;
            background-color: transparent !important;
            box-shadow: none !important;
            border-radius: 0 !important;
        }
        .menu-content > a:first-child,
        .menu-content [class*='logo'] {
            background: transparent !important;
            background-color: transparent !important;
        }
        .menu-content img {
            width: 132px !important;
            height: auto !important;
            max-height: none !important;
            margin: 12px 17px 6px 17px;
        }

        /* 9. Pie de Redocly: mismo azul que la barra, texto e icono en blanco */
        .menu-content div:has(a[href*='redocly.com']),
        .menu-content div:has(> a[href*='redocly.com']) {
            background-color: #001529 !important;
        }
        .menu-content a[href*='redocly.com'],
        .menu-content a[href*='redocly.com']:hover,
        .menu-content a[href*='redocly.com']:visited {
            background-color: #001529 !important;
            color: #ffffff !important;
        }
        .menu-content a[href*='redocly.com'] span,
        .menu-content a[href*='redocly.com'] div {
            color: #ffffff !important;
            background-color: transparent !important;
        }
        .menu-content a[href*='redocly.com'] img {
            filter: brightness(0) invert(1) !important;
            content: url('/img/redocly-logo-blanco.svg') !important;
            width: 16px !important;
            height: 16px !important;
            max-width: 16px !important;
            max-height: 16px !important;
            margin: 0 4px 0 0 !important;
            display: inline-block !important;
            vertical-align: middle !important;
        }
        .menu-content a[href*='redocly.com'] svg,
        .menu-content a[href*='redocly.com'] svg path {
            fill: #ffffff !important;
            color: #ffffff !important;
        }
        .gfkSLd {

        margin: 3px 17px !important;
        }
    </style>";

      options.ConfigObject = new Swashbuckle.AspNetCore.ReDoc.ConfigObject
      {
          HideDownloadButton = true,
          ExpandResponses = "100"
      };
  });
            // ══════════════════════════════════════════════════════════════════════════════

            app.UseHttpsRedirection();
            app.UseCors("AllowOrigin");
            app.UseAuthentication();
            app.UseAuthorization();
            // Corta el acceso de las sesiones con más de 10 minutos sin actividad.
            app.UseMiddleware<SesionInactividadMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.MapControllers();
            app.Run();
        }
    }
}
