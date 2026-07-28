using System.Collections.Concurrent;
using System.Threading.Channels;

namespace DotnetApiPostgres.Api.RealTime
{
    /// <summary>
    /// Registro en memoria de los clientes conectados por SSE.
    /// Singleton: con 1 worker process (confirmado en el App Pool BodegaVehicentro)
    /// todos los clientes viven en el mismo proceso, así que un diccionario en
    /// memoria basta para difundir avisos sin coordinación entre procesos.
    /// </summary>
    public class SseConteoHub
    {
        // Cada cliente conectado tiene un canal por el que le empujamos avisos.
        // La clave es un Guid único por conexión (para poder quitarlo al desconectar).
        private class ClienteSse
        {
            public Guid Id { get; init; }
            public string ClaveAgenciaCampana { get; init; }   // "24:3"  o  "all:3"
            public Channel<string> Canal { get; init; }
        }

        private readonly ConcurrentDictionary<Guid, ClienteSse> _clientes = new();

        /// <summary>
        /// Registra un nuevo cliente SSE. Devuelve el Guid de la conexión y el
        /// lector del canal por el que el endpoint SSE irá recibiendo avisos.
        /// </summary>
        public (Guid id, ChannelReader<string> reader) Registrar(int? agenciaId, int campanaId)
        {
            var clave = $"{(agenciaId?.ToString() ?? "all")}:{campanaId}";

            // Canal ilimitado pero de un solo lector (el endpoint SSE de este cliente).
            var canal = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

            var cliente = new ClienteSse
            {
                Id = Guid.NewGuid(),
                ClaveAgenciaCampana = clave,
                Canal = canal
            };

            _clientes[cliente.Id] = cliente;
            return (cliente.Id, canal.Reader);
        }

        /// <summary>Quita un cliente al desconectarse (cierra su canal).</summary>
        public void Quitar(Guid id)
        {
            if (_clientes.TryRemove(id, out var cliente))
                cliente.Canal.Writer.TryComplete();
        }

        /// <summary>
        /// Difunde un aviso a todos los clientes que estén mirando esa
        /// agencia+campaña. Un cliente que mira "all" recibe todo de su campaña.
        /// </summary>
        public void Difundir(int agenciaId, int campanaId, string mensaje)
        {
            var claveExacta = $"{agenciaId}:{campanaId}";
            var claveGlobal = $"all:{campanaId}";

            foreach (var cliente in _clientes.Values)
            {
                if (cliente.ClaveAgenciaCampana == claveExacta ||
                    cliente.ClaveAgenciaCampana == claveGlobal)
                {
                    cliente.Canal.Writer.TryWrite(mensaje);
                }
            }
        }

        public int TotalClientes => _clientes.Count;
    }
}