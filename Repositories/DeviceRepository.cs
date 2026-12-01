using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabControlApi.Data;
using LabControlApi.Models;
using LabControlApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LabControlApi.Repositories
{
    public class DeviceRepository : IDeviceRepository
    {
        private readonly AppDbContext _context;

        public DeviceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Device?> GetByTokenAsync(string pushToken)
        {
            return await _context.Devices.FirstOrDefaultAsync(d => d.PushToken == pushToken);
        }

        public async Task<List<Device>> GetByUserIdAsync(Guid userId)
        {
            return await _context.Devices.Where(d => d.UserId == userId).ToListAsync();
        }

        public async Task<Device> AddAsync(Device device)
        {
            _context.Devices.Add(device);
            await _context.SaveChangesAsync();
            return device;
        }

        public async Task UpdateAsync(Device device)
        {
            _context.Devices.Update(device);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveAsync(Device device)
        {
            _context.Devices.Remove(device);
            await _context.SaveChangesAsync();
        }

        public async Task<int> RemoveByTokensAsync(IEnumerable<string> pushTokens)
        {
            var tokens = pushTokens.Distinct().ToList();
            if (tokens.Count == 0) return 0;

            var devices = await _context.Devices.Where(d => tokens.Contains(d.PushToken)).ToListAsync();
            _context.Devices.RemoveRange(devices);
            await _context.SaveChangesAsync();
            return devices.Count;
        }
    }
}
