using EcoBite.Data;
using EcoBite.Models;
using EcoBite.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EcoBite.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles ="Receiver")] // Currently only Receivers rate Donors
        public IActionResult AddReview(AddReviewDto dto)
        {
            var reviewerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // 1. Validate the Claim
            var claim = _context.Claims
                .Include(c => c.Donation) // We need this to know who the Donor (Target) is
                .FirstOrDefault(c => c.Id == dto.ClaimId && c.ReceiverId == reviewerId);

            if (claim == null )
            {
                return NotFound("Claim not found.");

            }

            // 2. Security Check: Did this user actually make this claim?
            if (claim.ReceiverId != reviewerId)
            {
                return Unauthorized("You can only review claims you made.");
            }


            // 3. State Check: Has the food actually been picked up?
            if (claim.Status != ClaimStatus.PickedUp)
            {
                return BadRequest("You can only review after the pickup is verified.");
            }

            var existingReview = _context.Reviews
                .Any(r => r.ClaimId == dto.ClaimId && r.ReviewerId == reviewerId);

            if (existingReview)
            {
                return BadRequest("You have already reviewed this transaction.");
            }

            // 5. Save the Review
            var review = new Review
            {
                ClaimId = claim.Id,
                Claim = claim,
                ReviewerId = reviewerId,
                Reviewer = null!, // EF Handles this
                TargetUserId = claim.Donation.DonorId, // The Donor is the target
                TargetUser = null!, // EF Handles this
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            _context.SaveChanges();

            return Ok(new { message = "Review submitted successfully!" });

        }

        [HttpGet("user/{targetUserId}")]
        public IActionResult GetUserReviews(int targetUserId)
        {
            var reviews = _context.Reviews
                .Include(r => r.Reviewer)
                .Where(r => r.TargetUserId == targetUserId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewResponseDto
                {
                    ReviewerName = r.Reviewer.UserName,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToList();

            if (!reviews.Any())
            {
                return Ok(new { averageRating = 0, totalReviews = 0, reviews = new List<object>() });
            }

            // Calculate Average Rating
            var average = reviews.Average(r => r.Rating);

            return Ok(new
            {
                averageRating = Math.Round(average, 1),
                totalReviews = reviews.Count,
                reviews
            });
        }

    }
}
