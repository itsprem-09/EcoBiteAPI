using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models
{
    public class SendMessageDto
    {
        [Required]
        public int ReceiverId { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty;
    }
}
