using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models.Entities
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        [Required, MaxLength(100)]
        public required string Title { get; set; }

        [Required, MaxLength(255)]
        public required string Message { get; set; }

        public bool IsRead { get; set; }

        [MaxLength(50)]
        public string? Type { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
