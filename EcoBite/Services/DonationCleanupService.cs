using EcoBite.Data;
using EcoBite.Hubs;
using EcoBite.Models.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace EcoBite.Services
{
    public class DonationCleanupService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHubContext<DonationHub> _hubContext; // Inject Hub

        // We inject ScopeFactory because Hangfire runs in a background thread, 
        // so we need to create a NEW DbContext for every run.
        public DonationCleanupService(IServiceScopeFactory scopeFactory, IHubContext<DonationHub> hubContext)
        {
            _scopeFactory = scopeFactory;
            _hubContext = hubContext;
        }

        public void ReleaseUnclaimedDonations()
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // 1. Find Expired Claims
                // Logic: Status is Reserved AND Deadline has passed
                var expiredClaims = context.Claims
                    .Include(c => c.Donation) // Load the Donation data too
                    .Where(c => c.Status == ClaimStatus.Reserved &&
                                c.PickupDeadline < DateTime.UtcNow)
                    .ToList();

                if (!expiredClaims.Any()) return; // Nothing to do

                foreach (var claim in expiredClaims)
                {
                    // 2. Mark Claim as Expired
                    claim.Status = ClaimStatus.Expired;

                    // 3. Restore Stock IF Donation is still valid
                    var donation = claim.Donation;

                    // If the food itself hasn't gone bad (Donation Expiry > Now)
                    if (donation.ExpiryDateTime > DateTime.UtcNow)
                    {
                        donation.RemainingQuantity += claim.QuantityClaimed;

                        // If it was marked "Completed" (sold out), make it "Active" again
                        if (donation.Status == DonationStatus.Completed)
                        {
                            donation.Status = DonationStatus.Active;
                        }

                        // --- SIGNALR BROADCAST ---
                        // Notify everyone that stock is back!
                        _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", new
                        {
                            DonationId = donation.Id,
                            NewQuantity = donation.RemainingQuantity,
                            Status = donation.Status.ToString()
                        }).Wait();
                    }
                    else
                    {
                        // If the donation itself is expired, we don't restore stock.
                        // We might want to ensure the donation status is 'Expired'
                        donation.Status = DonationStatus.Expired;
                    }
                }

                // 4. Save Changes
                context.SaveChanges();

                Console.WriteLine($"[Hangfire] Released {expiredClaims.Count} expired claims and restored inventory.");
            }
        }
    }
}