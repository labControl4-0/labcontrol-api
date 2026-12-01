using System;

namespace LabControlApi.Models
{
    /// <summary>
    /// Aparelho que recebe notificações push (ExpoPushToken) de um usuário.
    /// Um token identifica um aparelho; se outra conta entrar nele, o token passa
    /// a ser dessa conta.
    /// </summary>
    public class Device
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string PushToken { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}
