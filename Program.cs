using BackendSharedfolder.Data;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;
using Microsoft.AspNetCore.OpenApi;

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
            string cypherKey = builder.Configuration["CypherKey"];
            string encryptedConnectionString = builder.Configuration.GetSection("ConnectionStrings:CadenaSQL").Value;
            string decryptedConnectionString = EncryptionService.Decrypt(encryptedConnectionString, cypherKey);
            decryptedConnectionString = decryptedConnectionString.Replace(@"\\", @"\");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(decryptedConnectionString));

            // ═══════════════════════════════════════════════════════════════════════════════
            // 2. SERVICIOS, JWT Y CORS
            // ═══════════════════════════════════════════════════════════════════════════════
            builder.Services.AddScoped<JwtServices>();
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
                });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowOrigin", policy =>
                {
                    policy.WithOrigins("http://localhost:3000")
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .SetIsOriginAllowed(_ => true)
                          .AllowCredentials();
                });
            });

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

                    // Agrupación en la barra lateral de ReDoc (x-tagGroups)
                    // Asegúrate de que los nombres en 'tags' coincidan con los [Tags("...")] de tus controladores
          

                    return Task.CompletedTask;
                });
            });

            var app = builder.Build();

            // ═══════════════════════════════════════════════════════════════════════════════
            // 4. PIPELINE DE HTTP Y DOCUMENTACIÓN
            // ═══════════════════════════════════════════════════════════════════════════════
            app.MapOpenApi(); // Genera /openapi/v1.json
            app.MapScalarApiReference(); // Disponible en /scalar/v1

            // VISTA PROFESIONAL (Estilo Aurum Core)
            app.UseReDoc(options =>
            {
                options.SpecUrl = "/openapi/v1.json";
                options.RoutePrefix = "docs";
                options.DocumentTitle = "Findrive Summa - API Portal";

                // Solución al error de tipos: Usar la clase ConfigObject y sus propiedades directas
                options.ConfigObject = new CustomReDocConfig
                {
                    HideDownloadButton = true,
                    ExpandResponses = "200",
                    Theme = new
                    {
                        sidebar = new
                        {
                            backgroundColor = "#001529", // Azul oscuro Aurum
                            textColor = "#ffffff",       // Texto blanco
                            width = "280px"
                        },
                        colors = new
                        {
                            primary = new { main = "#1890ff" }, // Azul acento
                            success = new { main = "#52c41a" },
                            warning = new { main = "#faad14" },
                            error = new { main = "#f5222d" }
                        },
                        typography = new
                        {
                            fontSize = "15px",
                            fontFamily = "Segoe UI, Roboto, Helvetica, Arial, sans-serif",
                            headings = new { fontFamily = "Segoe UI, Semibold" }
                        },
                        rightPanel = new
                        {
                            backgroundColor = "#1e1e1e", // Fondo oscuro para ejemplos de código
                            textColor = "#ffffff"
                        }
                    }
                };
            });
            // ══════════════════════════════════════════════════════════════════════════════

            app.UseHttpsRedirection();
            app.UseCors("AllowOrigin");
            app.UseAuthentication();
            app.UseAuthorization();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.MapControllers();
            app.Run();
        }
    }
}

public class CustomReDocConfig : Swashbuckle.AspNetCore.ReDoc.ConfigObject
{
    // Agregamos la propiedad Theme que le falta a la clase original
    public object Theme { get; set; }
}