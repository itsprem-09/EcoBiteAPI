using EcoBite.Data;
using EcoBite.Models;
using EcoBite.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NetTopologySuite.Geometries;
using System.Security.Claims;

namespace EcoBite.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DonationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DonationController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "Donor")] // Only Donors can post
        public IActionResult CreateDonation(CreateDonationDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // Create the Geometry Point (SRID 4326 is standard GPS coordinates)
            var location = new Point(dto.Longitude, dto.Latitude) { SRID = 4326 };

            var donation = new Donation
            {
                Title = dto.Title,
                Description = dto.Description,
                OriginalQuantity = dto.Quantity,
                RemainingQuantity = dto.Quantity,
                Price = Convert.ToDecimal(dto.Price),
                PickupLocation = location,
                AddressText = dto.AddressText,
                ExpiryDateTime = dto.ExpiryDateTime,
                Status = DonationStatus.Active,
                AvailableFrom = DateTime.UtcNow,
                DonorId = userId,
                // Manually setting properties for 'required' validation if needed, 
                // but usually EF handles the Donor relationship via DonorId
                Donor = null!
            };

            _context.Donations.Add(donation);
            _context.SaveChanges();

            return Ok(new { message = "Donation posted successfully", donationId = donation.Id });
        }

        [HttpGet("my-donations")]
        [Authorize(Roles = "Donor")]
        public IActionResult GetMyDonations()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var myDonations = _context.Donations
                .Where(d => d.DonorId == userId)
                .OrderByDescending(d => d.AvailableFrom) // Newest first
                .Select(d => new
                {
                    d.Id,
                    d.Title,
                    d.Description,
                    d.OriginalQuantity,
                    d.RemainingQuantity,
                    d.Price,
                    d.AddressText,
                    d.ExpiryDateTime,
                    d.Status,
                    // Convert Point to simple numbers for JSON
                    Latitude = d.PickupLocation.Y,
                    Longitude = d.PickupLocation.X
                })
                .ToList();

            return Ok(myDonations);
        }

        // GET: api/donations/nearby?lat=12.34&lng=56.78&radiusKm=5
        [HttpGet("nearby")]
        public IActionResult GetNearbyDonations(double lat, double lng, double radiusKm = 5)
        {
            var userLocation = new Point(lng, lat) { SRID = 4326 };

            // Convert radius to meters for spatial query
            double radiusMeters = radiusKm * 1000;

            var nearbyDonations = _context.Donations
                .Where(d => d.Status == DonationStatus.Active &&
                            d.RemainingQuantity > 0 &&
                            d.ExpiryDateTime > DateTime.UtcNow &&
                            d.PickupLocation.IsWithinDistance(userLocation, radiusMeters))
                .OrderBy(d => d.PickupLocation.Distance(userLocation)) 
                .Select(d => new
                {
                    d.Id,
                    d.Title,
                    d.Description,
                    d.OriginalQuantity,
                    d.RemainingQuantity,
                    Latitude = d.PickupLocation.Y,
                    Longitude = d.PickupLocation.X,
                    d.AddressText,
                    d.Price,
                    d.ExpiryDateTime,
                    DistanceMeters = d.PickupLocation.Distance(userLocation)
                })
                .ToList();
            return Ok(nearbyDonations);
        }
    }
}
