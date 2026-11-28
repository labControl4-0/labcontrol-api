using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LabControlApi.DTOs.Device;
using LabControlApi.DTOs.Push;
using LabControlApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabControlApi.Controllers
{
    [ApiController]
    [Route("api/devices")]
    [Authorize]
    public class DevicesController : ControllerBase
    {
        // Expo push token format, the only kind the push services can deliver to
        private static readonly Regex ExpoToken = new(
            @"\A(?:Expo|Exponent)PushToken\[[A-Za-z0-9_-]{1,200}\]\z",
            RegexOptions.CultureInvariant);

        private readonly IDeviceService _deviceService;
        private readonly IPushNotificationService _pushService;

        public DevicesController(IDeviceService deviceService, IPushNotificationService pushService)
        {
            _deviceService = deviceService;
            _pushService = pushService;
        }

        private Guid GetUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("Usuário não autenticado.");
            }
            return new Guid(userId);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DeviceResponseDto>>> GetMyDevices()
        {
            var userId = GetUserId();
            var devices = await _deviceService.GetUserDevicesAsync(userId);
            return Ok(devices);
        }

        [HttpPost]
        public async Task<ActionResult<DeviceResponseDto>> RegisterDevice([FromBody] RegisterDeviceDto dto)
        {
            var token = dto.Token?.Trim();
            if (token == null || !ExpoToken.IsMatch(token))
            {
                return BadRequest(new { message = "Token Expo inválido." });
            }

            var platform = dto.Platform?.Trim().ToLowerInvariant();
            if (platform != null && platform is not ("android" or "ios"))
            {
                return BadRequest(new { message = "Plataforma inválida. Use android ou ios." });
            }

            var userId = GetUserId();
            var device = await _deviceService.RegisterDeviceAsync(userId, new RegisterDeviceDto
            {
                DeviceToken = token,
                Platform = platform,
                DeviceName = dto.DeviceName
            });
            return Ok(device);
        }

        // Token in the query string (?token=) or in the body ({ pushToken } or { deviceToken }).
        // Idempotent: removing a token that is not registered also answers 204.
        [HttpDelete]
        public async Task<IActionResult> UnregisterDevice([FromQuery] string? token, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] UnregisterDeviceDto? body)
        {
            var value = (string.IsNullOrWhiteSpace(token) ? body?.Token : token)?.Trim();
            if (value == null || !ExpoToken.IsMatch(value))
            {
                return BadRequest(new { message = "Token Expo inválido." });
            }

            var userId = GetUserId();
            await _deviceService.UnregisterDeviceAsync(userId, value);
            return NoContent();
        }

        [HttpPost("test-push")]
        public async Task<IActionResult> TestPush([FromBody] SendPushNotificationDto dto)
        {
            var userId = GetUserId();
            var success = await _pushService.SendPushToUserAsync(userId, dto);

            if (!success)
            {
                return BadRequest(new { message = "Não foi possível enviar o push. Verifique se o usuário possui dispositivos ativos." });
            }

            return Ok(new { message = "Notificação de teste enviada com sucesso para os dispositivos do usuário." });
        }
    }
}

