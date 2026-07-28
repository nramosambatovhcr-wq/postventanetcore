using Npgsql;

namespace DotnetApiPostgres.Api.RealTime
{
    /// <summary>
    /// Servicio de fondo con UNA conexión Npgsql dedicada y permanente que
    /// escucha el canal 'conteo_channel' de PostgreSQL (LISTEN/NOTIFY).
    /// Cuando CreateConteo hace NOTIFY, este servicio recibe el aviso y se lo
    /// pasa al SseConteoHub para que lo empuje a los navegadores conectados.
    ///
    /// Reconexión automática: si la conexión de escucha se cae (reinicio de
    /// Postgres, corte de red), reintenta cada 5s sin tumbar la app.
    /// </summary>
    public class ConteoNotifyListener : BackgroundService
    {
        private readonly SseConteoHub _hub;
        private readonly ILogger<ConteoNotifyListener> _logger;
        private readonly string _connectionString;

        public const string CanalNotify = "conteo_channel";

        public ConteoNotifyListener(
            SseConteoHub hub,
            IConfiguration configuration,
            ILogger<ConteoNotifyListener> logger)
        {
            _hub = hub;
            _logger = logger;
            _connectionString = configuration.GetConnectionString("PostgresInventario")
                ?? throw new InvalidOperationException(
                    "Falta 'PostgresInventario' en ConnectionStrings.");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Conexión DEDICADA (no del pool): se queda abierta escuchando.
                    await using var conn = new NpgsqlConnection(_connectionString);
                    await conn.OpenAsync(stoppingToken);

                    // Handler que se dispara con cada NOTIFY entrante.
                    conn.Notification += (_, e) =>
                    {
                        try
                        {
                            // Payload esperado: "agencia:24:campana:3"
                            ProcesarPayload(e.Payload);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex,
                                "Payload NOTIFY inválido: {Payload}", e.Payload);
                        }
                    };

                    await using (var cmd = new NpgsqlCommand($"LISTEN {CanalNotify}", conn))
                        await cmd.ExecuteNonQueryAsync(stoppingToken);

                    _logger.LogInformation(
                        "ConteoNotifyListener escuchando canal '{Canal}'.", CanalNotify);

                    // Bucle: espera avisos. Wait() bloquea hasta que llega un NOTIFY
                    // o hasta el timeout, momento en que revisa cancelación y sigue.
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        await conn.WaitAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Apagado normal de la app.
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "ConteoNotifyListener perdió la conexión. Reintentando en 5s.");
                    try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        private void ProcesarPayload(string payload)
        {
            // Formato: "agencia:{id}:campana:{id}"
            // Ej: "agencia:24:campana:3"
            var partes = payload.Split(':');
            if (partes.Length != 4 || partes[0] != "agencia" || partes[2] != "campana")
                return;

            if (!int.TryParse(partes[1], out var agenciaId)) return;
            if (!int.TryParse(partes[3], out var campanaId)) return;

            // El mensaje que llega al navegador: simple, solo "refresca".
            // El cliente ya sabe qué agencia mira, así que basta con avisar.
            _hub.Difundir(agenciaId, campanaId, "refresh");
        }
    }
}