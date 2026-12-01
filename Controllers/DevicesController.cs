using System;
using System.Security.Claims;
using System.Threading.Tasks;
using LabControlApi.DTOs.Device;
using LabControlApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LabControlApi.Controllers
{
    /// <summary>
    /// Aparelhos que recebem push (BE-07). O app registra no login/ativação e
    /// remove no logout. Contrato usado pelo app mobile (services/pushRegistration.ts).
    /// </summary>
    [ApiController]
    [Route("api/devices")]
    [Authorize]
    public class DevicesController : ControllerBase
    {
        private readonly IDeviceService _deviceService;

        public DevicesController(IDeviceService deviceService)
        {
            _deviceService = deviceService;
        }

        private Guid GetUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedAccessException("User not authenticated.");
            return new Guid(userId);
        }

        /// <summary>201 quando o aparelho é novo; 200 quando já existia e foi atualizado.</summary>
        [HttpPost]
        public async Task<ActionResult<DeviceResponseDto>> Register(RegisterDeviceDto dto)
        {
            var (device, created) = await _deviceService.Register(dto, GetUserId());
            return created ? StatusCode(StatusCodes.Status201Created, device) : Ok(device);
        }

        /// <summary>204 ao remover; 404 se o token não existe ou é de outra conta.</summary>
        [HttpDelete("{pushToken}")]
        public async Task<IActionResult> Unregister(string pushToken)
        {
            var removed = await _deviceService.Unregister(pushToken, GetUserId());
            return removed ? NoContent() : NotFound();
        }
    }
}
