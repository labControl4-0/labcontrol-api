using System;
using System.Threading.Tasks;
using LabControlApi.DTOs.Device;

namespace LabControlApi.Services.Interfaces
{
    public interface IDeviceService
    {
        /// <summary>Registra ou atualiza o aparelho. Created = true quando o token é novo.</summary>
        Task<(DeviceResponseDto Device, bool Created)> Register(RegisterDeviceDto dto, Guid userId);

        /// <summary>Remove o aparelho do usuário. false se não existir ou for de outra conta.</summary>
        Task<bool> Unregister(string pushToken, Guid userId);
    }
}
