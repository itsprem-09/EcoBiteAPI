using System.ComponentModel.DataAnnotations;

namespace EcoBite.Models
{
    public class CreateDonationDto
    {
        [Required]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        public string? AddressText { get; set; }

        public decimal? Price { get; set; } = 0;

        [Required]
        public DateTime ExpiryDateTime { get; set; }
    }
}
