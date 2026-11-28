namespace LabControlApi.DTOs.Device
{
    // Accepts both payloads used by the clients: { deviceToken, platform, deviceName } and { pushToken, platform }
    public class RegisterDeviceDto
    {
        public string? DeviceToken { get; set; }

        public string? PushToken { get; set; }

        public string? Platform { get; set; } // android, ios

        public string? DeviceName { get; set; }

        public string? Token => string.IsNullOrWhiteSpace(DeviceToken) ? PushToken : DeviceToken;
    }

    // Body accepted by DELETE /api/devices when the token is not sent in the query string
    public class UnregisterDeviceDto
    {
        public string? DeviceToken { get; set; }

        public string? PushToken { get; set; }

        public string? Token => string.IsNullOrWhiteSpace(DeviceToken) ? PushToken : DeviceToken;
    }
}
