using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models
{
    public class CreateClaimDto
    {
        [Required]
        public int DonationId { get; set; }

        [Required]
        [Range(1, 20, ErrorMessage = "You can only claim between 1 and 20 items.")]
        public int Quantity { get; set; }
    }
}
