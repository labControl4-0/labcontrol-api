namespace LabControlApi.Models;

// Not used since the push unification: devices live in UserDevices (see docs/api/push.md).
// The PushDevices table is kept, empty, because dropping tables needs a team decision.
public class PushDevice
{
    public string Token { get; set; } = "";
    public Guid UserId { get; set; }
    public Guid RegistrationId { get; set; }
    public string Platform { get; set; } = "";
}
