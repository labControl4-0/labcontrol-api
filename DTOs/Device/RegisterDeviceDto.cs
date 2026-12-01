using System.ComponentModel.DataAnnotations;

namespace LabControlApi.DTOs.Device
{
    /// <summary>Corpo de POST /api/devices, enviado pelo app mobile.</summary>
    public class RegisterDeviceDto
    {
        [Required]
        [MaxLength(255)]
        [RegularExpression(@"^Expo(nent)?PushToken\[[^\]\s]+\]$",
            ErrorMessage = "pushToken deve ser um ExpoPushToken (ExponentPushToken[...]).")]
        public string PushToken { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(android|ios)$", ErrorMessage = "platform deve ser 'android' ou 'ios'.")]
        public string Platform { get; set; } = string.Empty;
    }
}
