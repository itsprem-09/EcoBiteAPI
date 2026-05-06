using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models
{
    public class AddReviewDto
    {
        [Required]
        public int ClaimId { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        public int Rating { get; set; }

        [MaxLength(500)]
        public string? Comment { get; set; }
    }
}
