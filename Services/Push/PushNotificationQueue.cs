using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;

namespace LabControlApi.Services.Push
{
    /// <summary>Evento de máquina que deve virar notificação para o dono da planta.</summary>
    public record MachineEventPush(
        Guid EventId,
        Guid MachineId,
        Guid PlantId,
        Guid OwnerUserId,
        string MachineName,
        string EventType,
        string Message);

    public interface IPushNotificationQueue
    {
        /// <summary>Não bloqueia: a criação do evento nunca espera pelo push.</summary>
        bool Enqueue(MachineEventPush item);
        IAsyncEnumerable<MachineEventPush> ReadAllAsync(CancellationToken cancellationToken);
    }

    /// <summary>
    /// Fila em memória entre a API e o <see cref="PushNotificationWorker"/>.
    /// Se o servidor reiniciar, os pushes pendentes se perdem; o evento continua salvo.
    /// </summary>
    public class PushNotificationQueue : IPushNotificationQueue
    {
        private readonly Channel<MachineEventPush> _channel =
            Channel.CreateBounded<MachineEventPush>(new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
            });

        public bool Enqueue(MachineEventPush item) => _channel.Writer.TryWrite(item);

        public IAsyncEnumerable<MachineEventPush> ReadAllAsync(CancellationToken cancellationToken) =>
            _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
