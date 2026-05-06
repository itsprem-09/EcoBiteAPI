using NetTopologySuite.Geometries;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Claims;

namespace EcoBite.Models.Entities
{
    public enum UserRole { Donor, Receiver, Admin }

    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public required string UserName { get; set; }

        [Required, MaxLength(100)]
        public required string Email { get; set; } // Unique index added in DbContext

        [Required, MaxLength(255)]
        public required string PasswordHash { get; set; }

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        [Required, Column(TypeName = "nvarchar(20)")]
        public required UserRole Role { get; set; }

        // Maps to SQL GEOGRAPHY
        public Point? DefaultLocation { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation Properties
        public ICollection<Donation> Donations { get; set; } = new List<Donation>();
        public ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }
}
