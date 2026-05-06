using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoBite.Models.Entities
{
    public enum ClaimStatus { Reserved, PickedUp, Cancelled, Expired }

    public class Claim
    {
        [Key]
        public int Id { get; set; }

        public int DonationId { get; set; }
        public required Donation Donation { get; set; }

        public int? ReceiverId { get; set; }
        public User? Receiver { get; set; }

        public int QuantityClaimed { get; set; }

        // Maps to SQL UNIQUEIDENTIFIER
        public Guid ClaimCode { get; set; }

        [Required, Column(TypeName = "nvarchar(20)")]
        public required ClaimStatus Status { get; set; }

        public DateTime ClaimedAt { get; set; }
        public DateTime? PickedUpAt { get; set; }
        public DateTime PickupDeadline { get; set; }

        public ICollection<PickupVerification> Verifications { get; set; } = new List<PickupVerification>();
    }
}
