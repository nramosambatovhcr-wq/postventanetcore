using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DotnetApiPostgres.Api.Services
{
    /* ═══════════════════════════════════════════════════════════════════════════
     * SERVICIO: PaqtanaBodegasSchedulerService
     *
     * Ejecuta automáticamente la sincronización del inventario maestro
     * de TODAS las bodegas (org: bodegas-vehicentro) en Paqtana.
     *
     * Horario (hora Ecuador, UTC-5):
     *   • 3:00 AM  — sincronización nocturna
     *   • 2:00 PM  — sincronización de mediodía
     *
     * Endpoint que invoca:
     *   POST api/paqtana-bodegas/master-inventory/send-by-bodega
     *   (sin parámetro bodegaCode → procesa TODAS las bodegas)
     * ═══════════════════════════════════════════════════════════════════════════ */
    public class PaqtanaBodegasSchedulerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaqtanaBodegasSchedulerService> _logger;
        private readonly TimeZoneInfo _ecuadorTz;

        public PaqtanaBodegasSchedulerService(
            IServiceProvider serviceProvider,
            ILogger<PaqtanaBodegasSchedulerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _ecuadorTz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "🚀 PaqtanaBodegasSchedulerService iniciado — " +
                "Programado: 3:00 AM y 2:00 PM (Ecuador)");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var nowEc = NowEcuador();
                    var nextRun = CalcularProximaEjecucion(nowEc);
                    var delay = nextRun - nowEc;

                    if (delay.TotalMilliseconds > 0)
                    {
                        _logger.LogInformation(
                            $"⏰ Próxima ejecución: {nextRun:dd/MM/yyyy HH:mm:ss} (Ecuador)");
                        _logger.LogInformation(
                            $"⏳ Esperando {(int)delay.TotalHours}h {delay.Minutes}m {delay.Seconds}s...");

                        await Task.Delay(delay, stoppingToken);
                    }

                    await EjecutarSincronizacion(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Apagado limpio solicitado
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error en el scheduler de bodegas");
                    // Esperar 1 minuto antes de reintentar
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }

            _logger.LogInformation("🛑 PaqtanaBodegasSchedulerService detenido.");
        }

        // ───────────────────────────────────────────────────────────────────────
        // Calcula el próximo momento de ejecución a partir de la hora actual (Ecuador)
        // ───────────────────────────────────────────────────────────────────────
        private static DateTime CalcularProximaEjecucion(DateTime nowEc)
        {
            var horarios = new[]
            {
                new TimeSpan(4,  0, 0),   // 3:00 AM
                new TimeSpan(13, 0, 0),   // 2:00 PM
            };

            var hoy = nowEc.Date;

            foreach (var hora in horarios)
            {
                var candidato = hoy.Add(hora);
                if (candidato > nowEc)
                    return candidato;
            }

            // Ya pasaron todos los horarios de hoy → primera hora de mañana
            return hoy.AddDays(1).Add(horarios[0]);
        }

        // ───────────────────────────────────────────────────────────────────────
        // Ejecuta la sincronización del inventario maestro de bodegas
        // ───────────────────────────────────────────────────────────────────────
        private async Task EjecutarSincronizacion(CancellationToken stoppingToken)
        {
            var inicio = DateTime.Now;
            var nowEc = NowEcuador();

            _logger.LogInformation("═══════════════════════════════════════════════════════");
            _logger.LogInformation("🔄 INICIO SINCRONIZACIÓN — INVENTARIO MAESTRO BODEGAS");
            _logger.LogInformation($"📅 {nowEc:dd/MM/yyyy HH:mm:ss} (Ecuador)");
            _logger.LogInformation("═══════════════════════════════════════════════════════");

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var httpFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

                var baseUrl = config["ApiBaseUrl"] ?? "http://localhost:5000";

                using var client = httpFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(30);

                // ── Enviar inventario maestro de TODAS las bodegas ─────────────
                _logger.LogInformation(
                    "📦 Enviando inventario maestro — todas las bodegas (bodegas-vehicentro)...");

                var url = $"{baseUrl}/api/paqtana-bodegas/master-inventory/send-by-bodega";

                var response = await client.PostAsync(url, null, stoppingToken);
                var body = await response.Content.ReadAsStringAsync();
                var duracion = DateTime.Now - inicio;

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        $"✅ Inventario enviado correctamente en {duracion.TotalSeconds:F2}s");
                    _logger.LogInformation($"📊 Respuesta: {body}");
                }
                else
                {
                    _logger.LogError(
                        $"❌ Error al enviar inventario [{response.StatusCode}]");
                    _logger.LogError($"📄 Detalle: {body}");
                }

                _logger.LogInformation("═══════════════════════════════════════════════════════");
                _logger.LogInformation("✅ SINCRONIZACIÓN COMPLETADA");
                _logger.LogInformation($"⏱️  Tiempo total: {duracion.TotalMinutes:F2} minutos");
                _logger.LogInformation("═══════════════════════════════════════════════════════");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error crítico durante la sincronización de bodegas");
                _logger.LogInformation("═══════════════════════════════════════════════════════");
            }
        }

        private DateTime NowEcuador()
            => TimeZoneInfo.ConvertTime(DateTime.Now, _ecuadorTz);
    }
}