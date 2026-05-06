using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoBite.Models.Entities
{
    public class Message
    {
         [Key]
        public int Id { get; set; }

        // Change 'int' to 'int?' (Nullable) because of migration error
        public int? SenderId { get; set; }
        
        [ForeignKey("SenderId")]
        public User? Sender { get; set; } // Remove 'required', allow null because of migration error

        // Change 'int' to 'int?' (Nullable) because of migration error
        public int? ReceiverId { get; set; }

        [ForeignKey("ReceiverId")]
        public User? Receiver { get; set; } // Remove 'required', allow null because of migration error

        [Required]
        public required string Content { get; set; }

        public DateTime SentAt { get; set; }
        public bool IsRead { get; set; }
    }
}
