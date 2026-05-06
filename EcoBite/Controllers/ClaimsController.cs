using EcoBite.Data;
using EcoBite.Models;
using EcoBite.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using EcoBite.Hubs;


namespace EcoBite.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClaimsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<DonationHub> _hubContext; // Inject Hub

        public ClaimsController(ApplicationDbContext context, IHubContext<DonationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        [HttpPost]
        [Authorize(Roles = "Receiver")] // Only Receivers can claim
        public IActionResult CreateClaim(CreateClaimDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // 1. Start a Database Transaction for safety
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                // 2. Load the Donation
                // We perform a standard load. EF Core tracks the 'RowVersion' automatically.
                var donation = _context.Donations.Find(dto.DonationId);

                if (donation == null)
                    return NotFound("Donation not found.");

                if (donation.Status != DonationStatus.Active)
                    return BadRequest("This donation is no longer active.");

                if (donation.ExpiryDateTime < DateTime.UtcNow)
                    return BadRequest("This donation has expired.");

                if (donation.RemainingQuantity < dto.Quantity)
                    return BadRequest($"Not enough stock. Only {donation.RemainingQuantity} left.");

                // 3. Update Inventory
                donation.RemainingQuantity -= dto.Quantity;

                // Auto-close if stock reaches 0
                if (donation.RemainingQuantity == 0)
                {
                    donation.Status = DonationStatus.Completed;
                }

                // 4. Create the Claim Record
                var claim = new Models.Entities.Claim
                {
                    DonationId = donation.Id,
                    Donation = donation,
                    ReceiverId = userId,
                    // We must load the Receiver entity or use a stub if we want to avoid a query, 
                    // but since we have the ID, setting the navigation property to null 
                    // and relying on ReceiverId is the synchronous way if relationships allow.
                    // Ideally:
                    Receiver = _context.Users.Find(userId)!,
                    QuantityClaimed = dto.Quantity,
                    Status = ClaimStatus.Reserved,
                    ClaimedAt = DateTime.UtcNow,
                    PickupDeadline = DateTime.UtcNow.AddMinutes(30), // 30 mins to pick up
                    ClaimCode = Guid.NewGuid()
                };

                _context.Claims.Add(claim);

                // 5. ATTEMPT TO SAVE (The Critical Step)
                _context.SaveChanges();

                // 6. Commit Transaction
                transaction.Commit();

                // --- SIGNALR BROADCAST ---
                // We send a message "ReceiveStockUpdate" to all clients.
                // Clients will listen for this and update their UI if they are looking at this donation.
                _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", new
                {
                    DonationId = donation.Id,
                    NewQuantity = donation.RemainingQuantity,
                    Status = donation.Status.ToString()
                }).Wait();

                return Ok(new
                {
                    message = "Claim successful! Pickup within 30 minutes.",
                    claimCode = claim.ClaimCode,
                    pickupDeadline = claim.PickupDeadline
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                // 7. HANDLE THE RACE CONDITION
                // This block runs if someone else updated the donation 
                // in the milliseconds between line 35 (Find) and line 80 (SaveChanges).

                transaction.Rollback();
                return Conflict(new { message = "Someone else just claimed this item. Please try again." });
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return StatusCode(500, $"Internal Server Error: {ex.Message}");
            }
        }

        [HttpGet("my-claims")]
        [Authorize] // Any authenticated user can view their claims
        public IActionResult GetMyClaims()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var claims = _context.Claims
                .Include(c => c.Donation) // Join with Donation table
                .Where(c => c.ReceiverId == userId)
                .OrderByDescending(c => c.ClaimedAt)
                .Select(c => new
                {
                    c.Id,
                    DonationTitle = c.Donation.Title,
                    c.QuantityClaimed,
                    c.Status,
                    c.ClaimCode,
                    c.PickupDeadline,
                    c.ClaimedAt
                })
                .ToList();

            return Ok(claims);
        }


        [HttpPost("verify")]
        [Authorize(Roles = "Donor")] // Only Donors can scan codes
        public IActionResult VerifyPickup(VerifyPickupDto dto)
        {
            var scannerUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // 1. Find the Claim
            // Include Donation to check ownership
            var claim = _context.Claims
                .Include(c => c.Donation)
                .FirstOrDefault(c => c.ClaimCode == dto.ClaimCode);

            if (claim == null)
            {
                return NotFound(new { message = "Invalid QR Code. Claim not found." });
            }

            // 2. Security: Does this donation belong to the scanner?
            if (claim.Donation.DonorId != scannerUserId)
            {
                return Unauthorized(new { message = "You cannot verify a claim for a donation that is not yours." });
            }

            // 3. Validation: Is it readable?
            if (claim.Status == ClaimStatus.PickedUp)
            {
                return BadRequest(new { message = "This item has already been picked up." });
            }
            if (claim.Status == ClaimStatus.Expired || claim.Status == ClaimStatus.Cancelled)
            {
                return BadRequest(new { message = "This claim has expired or was cancelled." });
            }

            // 4. Update Status
            claim.Status = ClaimStatus.PickedUp;
            claim.PickedUpAt = DateTime.UtcNow;

            // 5. Create Verification Record (Audit Log)
            var verification = new PickupVerification
            {
                ClaimId = claim.Id,
                VerifiedByUserId = scannerUserId,
                VerifiedByUser = null!, // EF handles ID
                ScannedAt = DateTime.UtcNow,
                IsSuccessful = true,
                FailureReason = null
            };

            _context.PickupVerifications.Add(verification);
            _context.SaveChanges();

            // --- REAL-TIME UPDATE ---
            // Notify the SPECIFIC Receiver that their claim is verified.
            // Note: ReceiverId is an int, convert to string for SignalR User ID
            _hubContext.Clients.User(claim.ReceiverId.ToString())
                .SendAsync("ClaimStatusUpdated", claim.Id, "PickedUp")
                .Wait();


            return Ok(new
            {
                message = "Pickup Verified Successfully!",
                receiverId = claim.ReceiverId,
                item = claim.Donation.Title
            });
        }

    }
}
