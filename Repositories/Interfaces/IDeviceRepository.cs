using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabControlApi.Models;

namespace LabControlApi.Repositories.Interfaces
{
    public interface IDeviceRepository
    {
        Task<Device?> GetByTokenAsync(string pushToken);
        Task<List<Device>> GetByUserIdAsync(Guid userId);
        Task<Device> AddAsync(Device device);
        Task UpdateAsync(Device device);
        Task RemoveAsync(Device device);
        /// <summary>Remove os tokens que o serviço de push disse não existirem mais.</summary>
        Task<int> RemoveByTokensAsync(IEnumerable<string> pushTokens);
    }
}
