using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LabControlApi.Services.Push
{
    /// <summary>Lê a fila e envia os pushes em segundo plano, um evento por vez.</summary>
    public class PushNotificationWorker : BackgroundService
    {
        private readonly IPushNotificationQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PushNotificationWorker> _logger;

        public PushNotificationWorker(
            IPushNotificationQueue queue,
            IServiceScopeFactory scopeFactory,
            ILogger<PushNotificationWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var item in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<IExpoPushSender>();
                    await sender.SendMachineEventAsync(item, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Falha no push nunca derruba o worker nem afeta o evento já salvo.
                    _logger.LogWarning(ex, "Falha ao enviar push do evento {EventId}.", item.EventId);
                }
            }
        }
    }
}
