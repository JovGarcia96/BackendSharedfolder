using BackendSharedfolder.Data;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;

namespace BackendSharedfolder
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ═══════════════════════════════════════════════════════════════════════════════
            // 1. DESENCRIPTACIÓN DE LA CADENA DE CONEXIÓN
            // ═══════════════════════════════════════════════════════════════════════════════

            // Obtener la clave maestra del appsettings.json
            string cypherKey = builder.Configuration["CypherKey"];

            // Obtener la cadena de conexión encriptada
            string encryptedConnectionString = builder.Configuration.GetSection("ConnectionStrings:CadenaSQL").Value;

            // Desencriptar la cadena de conexión usando AES-256-CBC + HMAC-SHA256
            string decryptedConnectionString = EncryptionService.Decrypt(encryptedConnectionString, cypherKey);

            // Normalizar barras (compatibilidad con sistema anterior)
            decryptedConnectionString = decryptedConnectionString.Replace(@"\\", @"\");

            // ═══════════════════════════════════════════════════════════════════════════════
            // 2. CONFIGURACIÓN DE ENTITY FRAMEWORK CON SQL SERVER
            // ═══════════════════════════════════════════════════════════════════════════════

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(decryptedConnectionString));

            // ═══════════════════════════════════════════════════════════════════════════════
            // 3. CONFIGURACIÓN DE JWT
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

            // ═══════════════════════════════════════════════════════════════════════════════
            // 4. CONFIGURACIÓN DE CORS
            // ═══════════════════════════════════════════════════════════════════════════════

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

            // ═══════════════════════════════════════════════════════════════════════════════
            // 5. CONFIGURACIÓN DE CONTROLADORES Y OPENAPI
            // ═══════════════════════════════════════════════════════════════════════════════

            builder.Services.AddControllers();
            builder.Services.AddOpenApi(); // ← DEBE IR AQUÍ, ANTES de Build()

            // ═══════════════════════════════════════════════════════════════════════════════
            // 6. CONSTRUIR LA APLICACIÓN
            // ═══════════════════════════════════════════════════════════════════════════════

            var app = builder.Build();

            // ═══════════════════════════════════════════════════════════════════════════════
            // 7. CONFIGURAR EL PIPELINE DE HTTP
            // ═══════════════════════════════════════════════════════════════════════════════

            app.MapOpenApi();
            app.MapScalarApiReference(); // UI en /scalar/v1

            app.UseHttpsRedirection();
            app.UseCors("AllowOrigin");
            app.UseAuthentication();
            app.UseAuthorization();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.MapControllers();

            // ═══════════════════════════════════════════════════════════════════════════════
            // 8. EJECUTAR LA APLICACIÓN
            // ═══════════════════════════════════════════════════════════════════════════════

            app.Run();
        }
    }
}