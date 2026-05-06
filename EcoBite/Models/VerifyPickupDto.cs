using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models
{
    public class VerifyPickupDto
    {
        [Required]
        public Guid ClaimCode { get; set; }
    }
}
