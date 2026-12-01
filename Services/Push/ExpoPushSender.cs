using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using LabControlApi.Repositories.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LabControlApi.Services.Push
{
    public interface IExpoPushSender
    {
        Task SendMachineEventAsync(MachineEventPush item, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Envia o push pelo serviço da Expo (que repassa ao FCM/APNs).
    ///
    /// Configuração (variáveis de ambiente, nunca no appsettings versionado):
    ///   Push__Enabled=false      desliga o envio (padrão: ligado)
    ///   Expo__AccessToken=...    só se "Enhanced security for push" estiver ativo no projeto Expo
    ///   Expo__PushUrl=...        outro endereço (testes); padrão exp.host
    ///
    /// O conteúdo sai do servidor: vai só o tipo, o nome da máquina e a descrição.
    /// Localização, setor e identificadores do app ficam de fora.
    /// </summary>
    public class ExpoPushSender : IExpoPushSender
    {
        public const string DefaultPushUrl = "https://exp.host/--/api/v2/push/send";
        public const string AndroidChannelId = "machine-alerts";
        private const int MaxPerRequest = 100;
        private const int MaxBodyLength = 178;

        private readonly HttpClient _httpClient;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ExpoPushSender> _logger;

        public ExpoPushSender(
            IHttpClientFactory httpClientFactory,
            IDeviceRepository deviceRepository,
            IConfiguration configuration,
            ILogger<ExpoPushSender> logger)
        {
            _httpClient = httpClientFactory.CreateClient("expo");
            _deviceRepository = deviceRepository;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendMachineEventAsync(MachineEventPush item, CancellationToken cancellationToken)
        {
            if (!_configuration.GetValue("Push:Enabled", true)) return;

            var devices = await _deviceRepository.GetByUserIdAsync(item.OwnerUserId);
            if (devices.Count == 0) return;

            var title = $"{EventTypeLabel(item.EventType)} em {item.MachineName}";
            var body = PushBody(item.Message);
            var invalidTokens = new List<string>();

            foreach (var chunk in devices.Select(d => d.PushToken).Chunk(MaxPerRequest))
            {
                var messages = chunk.Select(token => new
                {
                    to = token,
                    title,
                    body,
                    sound = "default",
                    priority = "high",
                    channelId = AndroidChannelId,
                    data = new
                    {
                        eventId = item.EventId,
                        machineId = item.MachineId,
                        plantId = item.PlantId,
                        eventType = item.EventType,
                    },
                }).ToArray();

                using var request = new HttpRequestMessage(HttpMethod.Post, _configuration["Expo:PushUrl"] ?? DefaultPushUrl)
                {
                    Content = JsonContent.Create(messages),
                };
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var accessToken = _configuration["Expo:AccessToken"];
                if (!string.IsNullOrWhiteSpace(accessToken))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Expo push respondeu {Status} para o evento {EventId}.",
                        (int)response.StatusCode, item.EventId);
                    continue;
                }

                invalidTokens.AddRange(FindUnregisteredTokens(responseBody, chunk));
            }

            if (invalidTokens.Count > 0)
            {
                var removed = await _deviceRepository.RemoveByTokensAsync(invalidTokens);
                _logger.LogInformation("{Count} aparelho(s) sem registro na Expo foram removidos.", removed);
            }
        }

        /// <summary>
        /// Os "tickets" voltam na mesma ordem das mensagens. DeviceNotRegistered
        /// significa que o app foi desinstalado ou o token não vale mais.
        /// </summary>
        public static IEnumerable<string> FindUnregisteredTokens(string responseBody, IReadOnlyList<string> tokens)
        {
            using var doc = JsonDocument.Parse(responseBody);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return Array.Empty<string>();

            var result = new List<string>();
            var i = 0;
            foreach (var ticket in data.EnumerateArray())
            {
                if (i >= tokens.Count) break;
                if (ticket.TryGetProperty("status", out var status) && status.GetString() == "error" &&
                    ticket.TryGetProperty("details", out var details) &&
                    details.TryGetProperty("error", out var error) &&
                    error.GetString() == "DeviceNotRegistered")
                {
                    result.Add(tokens[i]);
                }
                i++;
            }
            return result;
        }

        public static string EventTypeLabel(string eventType) => eventType.Trim().ToLowerInvariant() switch
        {
            "failure" or "error" or "erro" or "falha" => "Falha",
            "warning" or "alert" or "alerta" => "Alerta",
            "maintenance" or "manutencao" or "manutenção" => "Manutenção",
            "note" or "info" or "observacao" or "observação" => "Observação",
            _ => string.IsNullOrWhiteSpace(eventType) ? "Evento" : eventType.Trim(),
        };

        private static readonly Regex LocationSegment =
            new(@"\s*\|?\s*Local:\s*-?\d+(\.\d+)?,\s*-?\d+(\.\d+)?(\s*\(±\d+\s*m\))?", RegexOptions.Compiled);

        /// <summary>
        /// Só a descrição. O app grava "descrição\n\nTipo: ... | Setor: ... | Local: ... | Ref. app: ...";
        /// o que vem depois da descrição não vai para a notificação.
        /// </summary>
        public static string PushBody(string message)
        {
            var text = message ?? string.Empty;
            var details = text.IndexOf("\n\nTipo: ", StringComparison.Ordinal);
            if (details >= 0) text = text[..details];
            text = LocationSegment.Replace(text, string.Empty).Trim();
            if (text.Length > MaxBodyLength) text = text[..(MaxBodyLength - 1)].TrimEnd() + "…";
            return text.Length > 0 ? text : "Novo evento registrado.";
        }
    }
}
