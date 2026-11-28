using LabControlApi.Data;
using LabControlApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LabControlApi.Services;

// Single entry point of the push pipeline: every machine event, from the API or from MQTT alerts,
// queues one delivery per active device of the plant owner, and ExpoPushWorker sends them.
internal static class PushOutbox
{
    public static async Task EnqueueAsync(AppDbContext db, MachineEvent machineEvent, CancellationToken cancellationToken = default)
    {
        if (PushCategories.FromEvent(machineEvent.EventType) == null) return;

        var owner = db.Machines.Where(machine => machine.Id == machineEvent.MachineId)
            .Select(machine => machine.Plant.UserId);
        var recipients = await db.UserDevices
            .Where(device => device.IsActive && owner.Contains(device.UserId))
            .Select(device => new { device.UserId, device.RegistrationId })
            .ToListAsync(cancellationToken);

        foreach (var device in recipients)
        {
            db.PushDeliveries.Add(new PushDelivery
            {
                Event = machineEvent,
                UserId = device.UserId,
                RegistrationId = device.RegistrationId
            });
        }
    }
}
