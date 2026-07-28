using DotnetApiPostgres.Api;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Http.Features;
using OfficeOpenXml;
using System.Net;
using Microsoft.AspNetCore.Http.Timeouts;

var builder = WebApplication.CreateBuilder(args);

// Configurar CORS para permitir todas las solicitudes
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
      builder => builder
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader());
});

builder.Services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.MaxRequestBodySize = 30_000_000;
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(10);
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
    options.Limits.MinRequestBodyDataRate = new MinDataRate(
        bytesPerSecond: 100,
        gracePeriod: TimeSpan.FromMinutes(10)
    );
    options.Limits.MinResponseDataRate = new MinDataRate(
        bytesPerSecond: 100,
        gracePeriod: TimeSpan.FromMinutes(10)
    );
});

builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = 30_000_000;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = 30_000_000;
    options.MemoryBufferThreshold = int.MaxValue;
});

builder.Services.AddHttpClient("DefaultClient")
    .ConfigureHttpClient(client =>
    {
        client.Timeout = TimeSpan.FromMinutes(10);
    });

builder.Services.AddHttpClient();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddControllers()
  .AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
      options.JsonSerializerOptions.PropertyNamingPolicy = null;
      options.JsonSerializerOptions.WriteIndented = true;
  })
  .AddNewtonsoftJson(options =>
  {
      options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
      options.SerializerSettings.MaxDepth = 64;
  });

string connectionString = builder.Configuration.GetConnectionString("default");
builder.Services.AddDbContext<ApplicationDbContext>(op => op.UseNpgsql(connectionString));

builder.Services.AddDbContext<BitacoraDbContext>(options =>
{
    var connectionString1 = builder.Configuration.GetConnectionString("BitacoraConnection");
    options.UseNpgsql(connectionString1);
});

builder.Services.AddTransient<IPersonService, PersonService>();
builder.Services.AddTransient<ILineaCatService, LineaCatService>();
builder.Services.AddTransient<ICategoriaService, CategoriaService>();
builder.Services.AddTransient<IVehiculoService, VehiculoService>();
builder.Services.AddTransient<ILineaService, LineaService>();
builder.Services.AddTransient<IProductoService, ProductoService>();
builder.Services.AddTransient<IFamiliaService, FamiliaService>();
builder.Services.AddTransient<IFamiliaCatService, FamiliaCatService>();
builder.Services.AddTransient<ISubcateService, SubcateService>();
builder.Services.AddTransient<IDocumentService, DocumentService>();
// ── SSE tiempo real para conteos ──
builder.Services.AddSingleton<DotnetApiPostgres.Api.RealTime.SseConteoHub>();
builder.Services.AddHostedService<DotnetApiPostgres.Api.RealTime.ConteoNotifyListener>();
builder.Services.AddTransient<DotnetApiPostgres.Api.Services.TokenService>();

builder.Services.AddResponseCaching();
builder.Services.AddMemoryCache();

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
    serverOptions.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(10);
});

//builder.Services.AddHostedService<PaqtanaSchedulerService>();
//builder.Services.AddHostedService<PaqtanaBodegasSchedulerService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "API V1");
        c.ConfigObject.AdditionalItems["requestSnippetsEnabled"] = true;
    });
}

// ✅ CORS PRIMERO - antes de HttpsRedirection y cualquier otro middleware
app.UseCors("AllowAll");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.Use(async (context, next) =>
{
    var timeoutFeature = context.Features.Get<IHttpRequestTimeoutFeature>();
    if (timeoutFeature != null)
    {
        timeoutFeature.DisableTimeout();
    }
    await next();
});

app.UseResponseCaching();
app.UseAuthorization();
app.MapControllers();

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("=== Configuración de Timeouts ===");
logger.LogInformation("Request Headers Timeout: 10 minutos");
logger.LogInformation("Keep-Alive Timeout: 10 minutos");
logger.LogInformation("Max Request Body Size: 30MB");
logger.LogInformation("================================");
logger.LogInformation("=== Sincronización Automática Paqtana ===");
logger.LogInformation("✅ Servicio PaqtanaSchedulerService registrado");
logger.LogInformation("⏰ Horarios: 3:00 AM y 2:00 PM (Ecuador)");
logger.LogInformation("📦 Endpoints: master-inventory y historical-demand");
logger.LogInformation("==========================================");

app.Run();