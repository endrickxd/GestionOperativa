using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using GestionOperativa.Api.Middleware;
using GestionOperativa.Application;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Infrastructure;
using GestionOperativa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Mensajes por defecto de FluentValidation en español
ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

// ---------- Servicios ----------
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // Los enums viajan como texto ("Administrador", "Entrada"...) en lugar de números
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Manejo global de errores
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// CORS: solo el front autorizado puede llamar a la API desde el navegador
var origenes = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddPolicy("Web", p => p
    .WithOrigins(origenes)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Content-Disposition")));   // para descargar PDFs y CSV con su nombre

// Límite de intentos en el login (protección básica contra fuerza bruta)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.OnRejected = async (contexto, ct) =>
    {
        contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await contexto.HttpContext.Response.WriteAsJsonAsync(new
        {
            title = "Demasiados intentos",
            status = 429,
            detail = "Demasiados intentos. Espera un minuto e inténtalo de nuevo."
        }, ct);
    };
});

// Autenticación JWT
var jwt = builder.Configuration.GetSection("Jwt");
var clave = jwt["Key"];
if (string.IsNullOrWhiteSpace(clave) || clave.Length < 32)
    throw new InvalidOperationException(
        "Falta 'Jwt:Key' (mínimo 32 caracteres). En desarrollo se define en appsettings.Development.json; " +
        "en producción usa la variable de entorno Jwt__Key o User Secrets.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // conserva los nombres cortos: sub, role, name
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role"
        };

        // En cada petición se confirma que el usuario sigue activo y conserva el mismo rol:
        // desactivar a alguien o cambiarle el rol surte efecto de inmediato.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                var idTexto = contexto.Principal?.FindFirst("sub")?.Value;
                var rolToken = contexto.Principal?.FindFirst("role")?.Value;

                if (!int.TryParse(idTexto, out var id))
                {
                    contexto.Fail("Token inválido.");
                    return;
                }

                var db = contexto.HttpContext.RequestServices.GetRequiredService<IAppDbContext>();
                var usuario = await db.Usuarios.AsNoTracking()
                    .Where(u => u.Id == id)
                    .Select(u => new { u.Activo, u.Rol })
                    .FirstOrDefaultAsync(contexto.HttpContext.RequestAborted);

                if (usuario is null || !usuario.Activo || usuario.Rol.ToString() != rolToken)
                    contexto.Fail("La sesión ya no es válida.");
            }
        };
    });

builder.Services.AddAuthorization();

// Swagger con botón "Authorize" para pegar el token
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Gestión Operativa API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega solo el token JWT (sin la palabra Bearer)."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------- Base de datos: crea las tablas y carga los datos iniciales ----------
await DbInitializer.InicializarAsync(app.Services, app.Configuration);

// ---------- Pipeline (el orden importa) ----------
app.UseExceptionHandler();

app.Use(async (contexto, siguiente) =>
{
    contexto.Response.Headers["X-Content-Type-Options"] = "nosniff";
    contexto.Response.Headers["X-Frame-Options"] = "DENY";
    contexto.Response.Headers["Referrer-Policy"] = "no-referrer";
    await siguiente();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection(); // en desarrollo el front usa un proxy HTTP y no debe redirigirse
}

app.UseCors("Web");
app.UseRateLimiter();
app.UseAuthentication();   // primero: ¿quién eres?
app.UseAuthorization();    // después: ¿qué puedes hacer?

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
