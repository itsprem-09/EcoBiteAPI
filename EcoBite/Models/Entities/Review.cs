using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoBite.Models.Entities
{
    public class Review
    {
        [Key]
        public int Id { get; set; }

        public int ClaimId { get; set; }
        public required Claim Claim { get; set; }

        // Change to Nullable to prevent Cascade Loop
        public int? ReviewerId { get; set; }

        [ForeignKey("ReviewerId")]
        public User? Reviewer { get; set; }

        // Change to Nullable to prevent Cascade Loop
        public int? TargetUserId { get; set; }

        [ForeignKey("TargetUserId")]
        public User? TargetUser { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(500)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
