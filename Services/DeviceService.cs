using System;
using System.Threading.Tasks;
using LabControlApi.DTOs.Device;
using LabControlApi.Models;
using LabControlApi.Repositories.Interfaces;
using LabControlApi.Services.Interfaces;

namespace LabControlApi.Services
{
    public class DeviceService : IDeviceService
    {
        private readonly IDeviceRepository _deviceRepository;

        public DeviceService(IDeviceRepository deviceRepository)
        {
            _deviceRepository = deviceRepository;
        }

        public async Task<(DeviceResponseDto Device, bool Created)> Register(RegisterDeviceDto dto, Guid userId)
        {
            var existing = await _deviceRepository.GetByTokenAsync(dto.PushToken);

            if (existing == null)
            {
                var device = await _deviceRepository.AddAsync(new Device
                {
                    UserId = userId,
                    PushToken = dto.PushToken,
                    Platform = dto.Platform,
                });
                return (ToDto(device), true);
            }

            // Mesmo aparelho: se outra conta entrou nele, ele passa a ser dessa
            // conta (quem saiu sem logout deixa de receber os alertas dela).
            existing.UserId = userId;
            existing.Platform = dto.Platform;
            existing.UpdatedAt = DateTime.UtcNow;
            await _deviceRepository.UpdateAsync(existing);
            return (ToDto(existing), false);
        }

        public async Task<bool> Unregister(string pushToken, Guid userId)
        {
            var device = await _deviceRepository.GetByTokenAsync(pushToken);
            if (device == null || device.UserId != userId) return false;

            await _deviceRepository.RemoveAsync(device);
            return true;
        }

        private static DeviceResponseDto ToDto(Device device) => new()
        {
            Id = device.Id,
            Platform = device.Platform,
            CreatedAt = device.CreatedAt,
            UpdatedAt = device.UpdatedAt,
        };
    }
}
