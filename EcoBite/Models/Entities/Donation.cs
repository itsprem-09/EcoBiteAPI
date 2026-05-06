using NetTopologySuite.Geometries;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Claims;

namespace EcoBite.Models.Entities
{

    public enum DonationStatus { Active, Completed, Expired }

    public class Donation
    {
        [Key]
        public int Id { get; set; }
        public int DonorId { get; set; }
        public User Donor { get; set; }

        [Required, MaxLength(100)]
        public required string Title { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public int OriginalQuantity { get; set; }

        public int RemainingQuantity { get; set; }

        [Required]
        public required Point PickupLocation { get; set; } // SQL GEOGRAPHY

        [MaxLength(200)]
        public string? AddressText { get; set; }

        public DateTime AvailableFrom { get; set; }
        public DateTime ExpiryDateTime { get; set; }

        [Required, Column(TypeName = "nvarchar(20)")]
        public required DonationStatus Status { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        // CRITICAL: Concurrency Token (Maps to SQL TIMESTAMP/ROWVERSION)
        [Timestamp]
        public byte[] RowVersion { get; set; }

        public ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }
}
