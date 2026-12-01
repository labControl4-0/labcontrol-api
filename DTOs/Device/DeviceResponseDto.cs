using System;

namespace LabControlApi.DTOs.Device
{
    /// <summary>Resposta do registro. O token não volta: o app já o tem.</summary>
    public class DeviceResponseDto
    {
        public Guid Id { get; set; }
        public string Platform { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
