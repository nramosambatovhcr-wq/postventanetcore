using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DotnetApiPostgres.Api.Services
{
    public class PaqtanaSchedulerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaqtanaSchedulerService> _logger;
        private readonly TimeZoneInfo _ecuadorTimeZone;

        public PaqtanaSchedulerService(
            IServiceProvider serviceProvider,
            ILogger<PaqtanaSchedulerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;

            // Zona horaria de Ecuador (ECT - Ecuador Time, UTC-5)
            _ecuadorTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 PaqtanaSchedulerService iniciado - Programado para 3:00 AM y 2:00 PM (Ecuador)");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var nowEcuador = TimeZoneInfo.ConvertTime(DateTime.Now, _ecuadorTimeZone);
                    var nextRun = CalculateNextRunTime(nowEcuador);
                    var delay = nextRun - nowEcuador;

                    if (delay.TotalMilliseconds > 0)
                    {
                        _logger.LogInformation($"⏰ Próxima ejecución programada: {nextRun:dd/MM/yyyy HH:mm:ss} (Ecuador)");
                        _logger.LogInformation($"⏳ Esperando {delay.Hours}h {delay.Minutes}m {delay.Seconds}s...");

                        await Task.Delay(delay, stoppingToken);
                    }

                    // Ejecutar la sincronización
                    await ExecuteSyncTask(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error en el scheduler");
                    // Esperar 1 minuto antes de reintentar en caso de error
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }

        private DateTime CalculateNextRunTime(DateTime nowEcuador)
        {
            var scheduledTimes = new[]
            {
                new TimeSpan(3, 0, 0),   // 3:00 AM
                new TimeSpan(14, 0, 0)   // 2:00 PM
            };

            var today = nowEcuador.Date;

            foreach (var time in scheduledTimes)
            {
                var scheduledDateTime = today.Add(time);

                // Si aún no ha pasado la hora de hoy, usar esa
                if (scheduledDateTime > nowEcuador)
                {
                    return scheduledDateTime;
                }
            }

            // Si ya pasaron todas las horas de hoy, usar la primera hora de mañana
            return today.AddDays(1).Add(scheduledTimes[0]);
        }

        private async Task ExecuteSyncTask(CancellationToken stoppingToken)
        {
            var nowEcuador = TimeZoneInfo.ConvertTime(DateTime.Now, _ecuadorTimeZone);
            _logger.LogInformation($"═══════════════════════════════════════════════════════");
            _logger.LogInformation($"🔄 INICIO SINCRONIZACIÓN AUTOMÁTICA PAQTANA");
            _logger.LogInformation($"📅 Fecha/Hora: {nowEcuador:dd/MM/yyyy HH:mm:ss} (Ecuador)");
            _logger.LogInformation($"═══════════════════════════════════════════════════════");

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
                var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

                var apiBaseUrl = configuration["ApiBaseUrl"] ?? "http://localhost:5000";
                using var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(30); // Timeout de 30 minutos

                // ============================================
                // 1️⃣ SINCRONIZAR INVENTARIO MAESTRO
                // ============================================
                _logger.LogInformation("📦 [1/2] Iniciando sincronización de INVENTARIO MAESTRO...");

                var inventoryStartTime = DateTime.Now;
                var inventoryResponse = await client.PostAsync(
                    $"{apiBaseUrl}/api/Paqtana/master-inventory/send-by-workspacenuevo?cleanNegatives=true",
                    null,
                    stoppingToken);

                var inventoryDuration = DateTime.Now - inventoryStartTime;
                var inventoryContent = await inventoryResponse.Content.ReadAsStringAsync();

                if (inventoryResponse.IsSuccessStatusCode)
                {
                    _logger.LogInformation($"✅ INVENTARIO enviado exitosamente en {inventoryDuration.TotalSeconds:F2}s");
                    _logger.LogInformation($"📊 Respuesta: {inventoryContent}");
                }
                else
                {
                    _logger.LogError($"❌ Error enviando INVENTARIO [{inventoryResponse.StatusCode}]");
                    _logger.LogError($"📄 Detalle: {inventoryContent}");
                }

                // Pausa de 10 segundos entre sincronizaciones
                _logger.LogInformation("⏸️  Esperando 10 segundos antes de continuar...");
                await Task.Delay(10000, stoppingToken);

                // ============================================
                // 2️⃣ SINCRONIZAR DEMANDA HISTÓRICA
                // ============================================
                _logger.LogInformation("📈 [2/2] Iniciando sincronización de DEMANDA HISTÓRICA...");

                var demandStartTime = DateTime.Now;
                var demandResponse = await client.PostAsync(
                    $"{apiBaseUrl}/api/Paqtana/historical-demand/oracle-pivot",
                    null,
                    stoppingToken);

                var demandDuration = DateTime.Now - demandStartTime;
                var demandContent = await demandResponse.Content.ReadAsStringAsync();

                if (demandResponse.IsSuccessStatusCode)
                {
                    _logger.LogInformation($"✅ DEMANDA enviada exitosamente en {demandDuration.TotalSeconds:F2}s");
                    _logger.LogInformation($"📊 Respuesta: {demandContent}");
                }
                else
                {
                    _logger.LogError($"❌ Error enviando DEMANDA [{demandResponse.StatusCode}]");
                    _logger.LogError($"📄 Detalle: {demandContent}");
                }

                var totalDuration = inventoryDuration + demandDuration + TimeSpan.FromSeconds(10);

                _logger.LogInformation($"═══════════════════════════════════════════════════════");
                _logger.LogInformation($"✅ SINCRONIZACIÓN COMPLETADA");
                _logger.LogInformation($"⏱️  Tiempo total: {totalDuration.TotalMinutes:F2} minutos");
                _logger.LogInformation($"═══════════════════════════════════════════════════════");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error crítico durante la sincronización automática");
                _logger.LogInformation($"═══════════════════════════════════════════════════════");
            }
        }
    }
}