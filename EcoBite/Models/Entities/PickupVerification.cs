using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models.Entities
{
    public class PickupVerification
    {
        [Key]
        public int Id { get; set; }

        public int? ClaimId { get; set; }
        public Claim? Claim { get; set; }

        // Change to Nullable
        public int? VerifiedByUserId { get; set; }
        public User? VerifiedByUser { get; set; }

        public DateTime ScannedAt { get; set; }
        public bool IsSuccessful { get; set; }

        [MaxLength(255)]
        public string? FailureReason { get; set; }
    }
}
